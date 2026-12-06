using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Core.ViewModels;

/// <summary>State and commands of the main page.</summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly IDetectionService _detection;
    private readonly IWingetService _winget;
    private readonly INetworkCheck _network;
    private readonly TimeProvider _time;
    private Activity _activity;
    private CancellationTokenSource? _checkCancel;
    private DateTimeOffset? _versionsCheckedAt;
    private bool _isNpcapNeeded;
    private string _statusText = "";

    public MainViewModel(IReadOnlyList<Package> catalog, IDetectionService detection, IWingetService winget,
        INetworkCheck network, TimeProvider? time = null)
    {
        (_detection, _winget, _network, _time) = (detection, winget, network, time ?? TimeProvider.System);
        Rows = [.. catalog.Select(p => new PackageRowViewModel(p, _ => Task.CompletedTask, _ => Task.CompletedTask))];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => IsIdle);
        foreach (var row in Rows) row.PropertyChanged += (_, _) => OnPropertyChanged(nameof(AllMissingSelected));
    }

    public IReadOnlyList<PackageRowViewModel> Rows { get; }
    public AsyncRelayCommand RefreshCommand { get; }

    public string InstalledCountText => Strings.InstalledCount(Rows.Count(r => r.IsInstalled));
    public string MissingCountText => Strings.MissingCount(MissingRows.Count);
    public bool HasMissing => MissingRows.Count > 0;
    public bool IsNpcapNeeded { get => _isNpcapNeeded; private set => SetProperty(ref _isNpcapNeeded, value); }
    public bool IsIdle => _activity == Activity.Idle;
    public bool IsWorking => _activity == Activity.Installing;
    public bool HasStatusText => _statusText.Length > 0;

    public bool AreVersionsChecked => _versionsCheckedAt != null && _activity != Activity.CheckingVersions;
    public string VersionStatusText => _activity == Activity.CheckingVersions ? Strings.CheckingVersions
        : _versionsCheckedAt is { } at ? Strings.VersionsChecked(at) : Strings.VersionsUnavailable;
    public string? VersionStatusTip => AreVersionsChecked ? Strings.VersionsCheckedTip(_versionsCheckedAt!.Value) : null;

    public string StatusText
    {
        get => _statusText;
        private set { if (SetProperty(ref _statusText, value)) OnPropertyChanged(nameof(HasStatusText)); }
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

    /// <summary>Called when the window closes: a running version check is cancelled.</summary>
    public bool TryClose()
    {
        _checkCancel?.Cancel();
        return true;
    }

    private Task RefreshAsync() => InitializeAsync();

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

    private void SetActivity(Activity activity)
    {
        _activity = activity;
        foreach (var row in Rows)
        {
            row.SetIdle(IsIdle);
            row.SetChecking(activity == Activity.CheckingVersions);
        }
        RefreshCommand.RaiseCanExecuteChanged();
        OnPropertyChanged(string.Empty);
    }
}
