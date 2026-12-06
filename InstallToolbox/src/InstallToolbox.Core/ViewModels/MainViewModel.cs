using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Core.ViewModels;

/// <summary>State and commands of the main page.</summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly IDetectionService _detection;
    private readonly IWingetService _winget;
    private readonly INetworkCheck _network;
    private readonly IPackageInstaller _installer;
    private readonly IDialogService _dialogs;
    private readonly TimeProvider _time;
    private readonly AsyncRelayCommand[] _commands;
    private Activity _activity;
    private CancellationTokenSource? _checkCancel;
    private DateTimeOffset? _versionsCheckedAt;
    private bool _isNpcapNeeded;
    private string _statusText = "";
    private string _elapsedText = "";

    public MainViewModel(IReadOnlyList<Package> catalog, IDetectionService detection, IWingetService winget,
        INetworkCheck network, IPackageInstaller installer, IDialogService dialogs, TimeProvider? time = null)
    {
        (_detection, _winget, _network, _installer, _dialogs) = (detection, winget, network, installer, dialogs);
        _time = time ?? TimeProvider.System;
        Rows = [.. catalog.Select(p => new PackageRowViewModel(p, row => InstallRowsAsync([row]), RemoveAsync))];
        foreach (var row in Rows) row.PropertyChanged += (_, _) => OnPropertyChanged(nameof(AllMissingSelected));
        RefreshCommand = new AsyncRelayCommand(InitializeAsync, () => IsIdle);
        InstallAllCommand = new AsyncRelayCommand(() => InstallRowsAsync(MissingRows), () => IsIdle);
        InstallSelectedCommand = new AsyncRelayCommand(() => InstallRowsAsync([.. MissingRows.Where(r => r.IsChecked)]), () => IsIdle);
        InstallNpcapCommand = new AsyncRelayCommand(InstallNpcapAsync, () => IsIdle);
        _commands = [RefreshCommand, InstallAllCommand, InstallSelectedCommand, InstallNpcapCommand];
    }

    public IReadOnlyList<PackageRowViewModel> Rows { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand InstallAllCommand { get; }
    public AsyncRelayCommand InstallSelectedCommand { get; }
    public AsyncRelayCommand InstallNpcapCommand { get; }

    public string InstalledCountText => Strings.InstalledCount(Rows.Count(r => r.IsInstalled));
    public string MissingCountText => Strings.MissingCount(MissingRows.Count);
    public bool HasMissing => MissingRows.Count > 0;
    public bool IsNpcapNeeded { get => _isNpcapNeeded; private set => SetProperty(ref _isNpcapNeeded, value); }
    public bool IsIdle => _activity == Activity.Idle;
    public bool IsWorking => _activity == Activity.Installing;
    /// <summary>True when the panel shows the gray 「尚未開始安裝」 line.</summary>
    public bool IsStatusPlaceholder => _statusText.Length == 0;
    public string ElapsedText { get => _elapsedText; private set => SetProperty(ref _elapsedText, value); }

    public bool AreVersionsChecked => _versionsCheckedAt != null && _activity != Activity.CheckingVersions;
    public string VersionStatusText => _activity == Activity.CheckingVersions ? Strings.CheckingVersions
        : _versionsCheckedAt is { } at ? Strings.VersionsChecked(at) : Strings.VersionsUnavailable;
    public string? VersionStatusTip => AreVersionsChecked ? Strings.VersionsCheckedTip(_versionsCheckedAt!.Value) : null;

    /// <summary>Progress while working, otherwise the last result or problem, or 「尚未開始安裝」.</summary>
    public string StatusText
    {
        get => IsStatusPlaceholder ? Strings.NotStarted : _statusText;
        private set { if (SetProperty(ref _statusText, value)) OnPropertyChanged(nameof(IsStatusPlaceholder)); }
    }

    /// <summary>Header checkbox: checks or clears every row that is not installed.</summary>
    public bool AllMissingSelected
    {
        get => MissingRows.Count > 0 && MissingRows.All(r => r.IsChecked);
        set
        {
            foreach (var row in MissingRows) row.IsChecked = value;
            OnPropertyChanged();
        }
    }

    private List<PackageRowViewModel> MissingRows => [.. Rows.Where(r => r.IsMissing)];

    public async Task InitializeAsync()
    {
        await DetectAsync();
        await CheckVersionsAsync();
    }

    /// <summary>Closing is refused while installing; a running version check is cancelled.</summary>
    public bool TryClose()
    {
        if (_activity == Activity.Installing)
        {
            _dialogs.Inform(Strings.CloseBlocked);
            return false;
        }
        _checkCancel?.Cancel();
        return true;
    }

    private async Task DetectAsync()
    {
        var states = await _detection.DetectAsync();
        foreach (var row in Rows) row.SetState(states.GetValueOrDefault(row.Package.Id) ?? PackageState.Missing(row.Package.Id));
        IsNpcapNeeded = IsWiresharkInstalled() && !_detection.IsNpcapInstalled();
        OnPropertyChanged(nameof(InstalledCountText));
        OnPropertyChanged(nameof(MissingCountText));
        OnPropertyChanged(nameof(HasMissing));
    }

    private bool IsWiresharkInstalled() => Rows.Any(r => r.Package.Id == PackageCatalog.WiresharkId && r.IsInstalled);

    private async Task CheckVersionsAsync()
    {
        StatusText = "";
        if (!_winget.IsAvailable()) { StatusText = Strings.WingetMissing; return; }
        using var cancel = _checkCancel = new CancellationTokenSource();
        SetActivity(Activity.CheckingVersions);
        try { await QueryVersionsAsync(cancel.Token); }
        catch (OperationCanceledException) { }
        finally
        {
            _checkCancel = null;
            SetActivity(Activity.Idle);
        }
    }

    private async Task QueryVersionsAsync(CancellationToken cancel)
    {
        if (!await _network.IsOnlineAsync(cancel)) { StatusText = Strings.Offline; return; }
        var results = await _winget.GetLatestVersionsAsync([.. Rows.Select(r => r.Package.Id)], cancel);
        foreach (var row in Rows) row.SetLatest(results.GetValueOrDefault(row.Package.Id));
        _versionsCheckedAt = _time.GetLocalNow();
        if (results.Values.Any(r => r.Version == null)) StatusText = Strings.PartialVersionFailure;
    }

    private Task InstallRowsAsync(IReadOnlyList<PackageRowViewModel> rows)
    {
        if (rows.Count == 0) return IsNpcapNeeded ? InstallNpcapAsync() : ShowAsync(Strings.NothingToInstall);
        if (rows.FirstOrDefault(r => r.LatestVersion == null) is { } row) return ShowAsync(Strings.MissingVersion(row.Name));
        return RunOperationAsync(Strings.Installing(rows[0].Name, 1, rows.Count), needsNetwork: true, () => InstallBatchAsync(rows));
    }

    private async Task<List<string>> InstallBatchAsync(IReadOnlyList<PackageRowViewModel> rows)
    {
        var results = new List<(string Name, OperationResult Result)>();
        for (var i = 0; i < rows.Count; i++)
        {
            StatusText = Strings.Installing(rows[i].Name, i + 1, rows.Count);
            results.Add((rows[i].Name, await _installer.InstallAsync(rows[i].Package, rows[i].LatestVersion!)));
            await DetectAsync();
        }
        var lines = ResultMessages.Summarize(results);
        if (WiresharkSucceeded(rows, results)) AddLine(lines, await RunNpcapStepAsync());
        return lines;
    }

    // Wireshark's silent install has no Npcap, so the interactive Npcap step follows it.
    private static bool WiresharkSucceeded(IReadOnlyList<PackageRowViewModel> rows, List<(string Name, OperationResult Result)> results) =>
        rows.Zip(results).Any(p => p.First.Package.Id == PackageCatalog.WiresharkId && p.Second.Result.Ok);

    private async Task RemoveAsync(PackageRowViewModel row)
    {
        if (!_dialogs.Confirm(Strings.ConfirmRemove(row.Name))) return;
        await RunOperationAsync(Strings.Removing(row.Name), needsNetwork: false,
            async () => ResultMessages.Summarize([(row.Name, await _installer.UninstallAsync(row.Package))]));
    }

    private Task InstallNpcapAsync() =>
        RunOperationAsync(Strings.NpcapProgress, needsNetwork: true, async () => [await RunNpcapStepAsync() ?? Strings.AllDone]);

    private async Task<string?> RunNpcapStepAsync()
    {
        StatusText = Strings.NpcapProgress;
        return ResultMessages.Npcap(await _installer.InstallNpcapAsync());
    }

    private async Task RunOperationAsync(string progress, bool needsNetwork, Func<Task<List<string>>> work)
    {
        StatusText = progress;
        SetActivity(Activity.Installing);
        using var ticker = new CancellationTokenSource();
        _ = TickElapsedAsync(ticker.Token);
        try { StatusText = await PrecheckAsync(needsNetwork) ?? string.Join(Strings.Separator, await work()); }
        finally
        {
            ticker.Cancel();
            await DetectAsync();
            SetActivity(Activity.Idle);
        }
    }

    private async Task<string?> PrecheckAsync(bool needsNetwork)
    {
        if (!_winget.IsAvailable()) return Strings.WingetMissing;
        return needsNetwork && !await _network.IsOnlineAsync(CancellationToken.None) ? Strings.Offline : null;
    }

    private async Task TickElapsedAsync(CancellationToken cancel)
    {
        var start = _time.GetTimestamp();
        try
        {
            while (true)
            {
                ElapsedText = Strings.Elapsed((int)_time.GetElapsedTime(start).TotalSeconds);
                await Task.Delay(TimeSpan.FromSeconds(1), _time, cancel);
            }
        }
        catch (OperationCanceledException) { }
    }

    private Task ShowAsync(string message)
    {
        StatusText = message;
        return Task.CompletedTask;
    }

    private static void AddLine(List<string> lines, string? line)
    {
        if (line != null) lines.Add(line);
    }

    private void SetActivity(Activity activity)
    {
        _activity = activity;
        foreach (var row in Rows)
        {
            row.SetIdle(IsIdle);
            row.SetChecking(activity == Activity.CheckingVersions);
        }
        foreach (var command in _commands) command.RaiseCanExecuteChanged();
        OnPropertyChanged(string.Empty);
    }
}
