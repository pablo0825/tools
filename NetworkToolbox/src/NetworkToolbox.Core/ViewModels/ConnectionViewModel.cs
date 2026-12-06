using System.Collections.ObjectModel;
using System.Text;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Core.ViewModels;

public sealed class ConnectionViewModel : ObservableObject
{
    private const int ModePing = 0, ModeTcp = 1;
    private readonly INetworkProbe _probe;
    private readonly OutputFolderViewModel _folder;
    private readonly IDialogService _dialogs;
    private CancellationTokenSource? _stop;
    private DateTime _started;

    public ConnectionViewModel(INetworkProbe probe, OutputFolderViewModel folder, IDialogService dialogs)
    {
        (_probe, _folder, _dialogs) = (probe, folder, dialogs);
        StartCommand = new AsyncRelayCommand(RunAsync, () => !IsRunning);
        StopCommand = new RelayCommand(Stop, () => IsRunning);
        SaveCommand = new RelayCommand(Save, () => !IsRunning && Log.Count > 0);
    }

    public IReadOnlyList<string> Modes { get; } = [Strings.ModePing, Strings.ModeTcp, Strings.ModeTrace];
    public ObservableCollection<LogLine> Log { get; } = [];
    public BannerState Banner { get; } = new(BannerKind.Idle, Strings.NotStarted);
    public AsyncRelayCommand StartCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand SaveCommand { get; }
    public TimeSpan PingGap { get; init; } = TimeSpan.FromMilliseconds(500);

    public int ModeIndex
    {
        get;
        set { if (Set(ref field, value)) OnPropertyChanged(nameof(IsPortEnabled)); }
    }

    public string Target { get; set => Set(ref field, value); } = "";
    public string Port { get; set => Set(ref field, value); } = "502";
    public bool IsPortEnabled => ModeIndex == ModeTcp && !IsRunning;
    public bool CanEdit => !IsRunning;
    public PingStats Stats { get; private set => Set(ref field, value); } = PingStats.Empty;
    public bool ShowStats { get; private set => Set(ref field, value); }
    public string Elapsed { get; private set => Set(ref field, value); } = "";
    public string SaveState { get; private set => Set(ref field, value); } = "";
    public bool IsRunning { get; private set { if (Set(ref field, value)) OnRunningChanged(); } }

    public void Stop() => _stop?.Cancel();

    private async Task RunAsync()
    {
        if (!TryReadInputs(out var target, out var port)) return;
        if (SaveState == Strings.NotSaved && !_dialogs.Confirm(Strings.UnsavedTestConfirm)) return;
        var mode = ModeIndex;
        Begin(mode);
        try
        {
            await RunModeAsync(mode, target, port, _stop!.Token);
            Finish(Strings.TestDone);
        }
        catch (OperationCanceledException) { Finish(Strings.TestStopped); }
        catch (Exception ex) { Fail(ex.Message); }
    }

    private bool TryReadInputs(out string target, out int port)
    {
        target = Target.Trim();
        var portOk = int.TryParse(Port.Trim(), out port) && port is >= 1 and <= 65535;
        if (!IPv4.IsValid(target)) Banner.Error(Strings.InvalidTarget);
        else if (ModeIndex == ModeTcp && !portOk) Banner.Error(Strings.InvalidPort);
        else return true;
        return false;
    }

    private Task RunModeAsync(int mode, string target, int port, CancellationToken token) => mode switch
    {
        ModePing => PingLoopAsync(target, token),
        ModeTcp => TcpOnceAsync(target, port, token),
        _ => TraceAsync(target, token),
    };

    private async Task PingLoopAsync(string target, CancellationToken token)
    {
        AddLine(Strings.PingHeader(target), LogKind.Info);
        while (true)
        {
            var outcome = await _probe.PingAsync(target, 1000, null, token);
            Stats = Stats.Add(outcome);
            AddLine(ConnectionText.Ping(outcome), outcome.Success ? LogKind.Normal : LogKind.Warning);
            Elapsed = (DateTime.Now - _started).ToString(@"hh\:mm\:ss");
            await Task.Delay(PingGap, token);
        }
    }

    private async Task TcpOnceAsync(string target, int port, CancellationToken token)
    {
        AddLine(Strings.TcpHeader(target, port), LogKind.Info);
        var outcome = await _probe.ConnectAsync(target, port, 3000, token);
        AddLine(ConnectionText.Tcp(port, outcome), outcome.Result == TcpResult.Connected ? LogKind.Normal : LogKind.Warning);
    }

    private async Task TraceAsync(string target, CancellationToken token)
    {
        AddLine(Strings.TraceHeader(target), LogKind.Info);
        for (var ttl = 1; ttl <= 30; ttl++)
        {
            var outcome = await _probe.PingAsync(target, 1000, ttl, token);
            AddLine(ConnectionText.Hop(ttl, outcome), outcome.Address is null ? LogKind.Warning : LogKind.Normal);
            if (outcome.Success) return;
        }
    }

    private void Begin(int mode)
    {
        Log.Clear();
        _stop = new CancellationTokenSource();
        _started = DateTime.Now;
        (Stats, Elapsed, ShowStats, SaveState) = (PingStats.Empty, "00:00:00", mode == ModePing, Strings.NotSaved);
        Banner.Show(BannerKind.Running, mode switch { ModePing => Strings.PingRunning, ModeTcp => Strings.TcpRunning, _ => Strings.TraceRunning });
        IsRunning = true;
    }

    private void Finish(string title)
    {
        AddLine(title, LogKind.Info);
        Banner.Show(BannerKind.Done, title);
        IsRunning = false;
    }

    private void Fail(string message)
    {
        AddLine(message, LogKind.Warning);
        Banner.Error(message);
        IsRunning = false;
    }

    private void AddLine(string text, LogKind kind) => Log.Add(new LogLine(ConnectionText.Stamp(DateTime.Now, text), kind));

    private void Save()
    {
        try
        {
            var folder = _folder.EnsureCategory(Strings.CategoryConnection);
            if (folder is null) return;
            var path = OutputPaths.New(folder, "connection", "txt");
            File.WriteAllLines(path, Log.Select(l => l.Text), Encoding.UTF8);
            SaveState = Strings.SavedFile(Path.GetFileName(path));
        }
        catch (Exception ex) { Banner.Error(ex.Message); }
    }

    private void OnRunningChanged()
    {
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(IsPortEnabled));
        StartCommand.RaiseCanExecuteChanged();
        StopCommand.RaiseCanExecuteChanged();
        SaveCommand.RaiseCanExecuteChanged();
    }
}
