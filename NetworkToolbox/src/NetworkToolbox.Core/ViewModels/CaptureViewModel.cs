using System.Collections.ObjectModel;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Core.ViewModels;

/// <summary>
/// 封包擷取. A run is one or more segments: pause closes the segment, resume starts a new one
/// with the remaining time. Finished segments wait in Pending until saved.
/// </summary>
public sealed class CaptureViewModel : ObservableObject
{
    private static readonly TimeSpan NoPacketWarning = TimeSpan.FromSeconds(10);
    private readonly INetworkInfo _network;
    private readonly ICaptureEngine _engine;
    private readonly PendingCaptures _pending;
    private readonly OutputFolderViewModel _folder;
    private ICaptureSession? _session;
    private Task _watch = Task.CompletedTask;
    private (string Device, string? Ip, int Minutes) _run;
    private double _secondsBefore;
    private DateTime _segmentStart;
    private bool _pauseRequested;
    private long? _shownCount;

    public CaptureViewModel(INetworkInfo network, ICaptureEngine engine, PendingCaptures pending, OutputFolderViewModel folder)
    {
        (_network, _engine, _pending, _folder) = (network, engine, pending, folder);
        StartCommand = new AsyncRelayCommand(StartAsync, () => CanEdit);
        PauseCommand = new AsyncRelayCommand(PauseOrResumeAsync, () => State is CaptureState.Running or CaptureState.Paused);
        StopCommand = new RelayCommand(Stop, () => State is CaptureState.Running or CaptureState.Paused);
        SaveCommand = new RelayCommand(Save, () => !IsCapturing && PendingCount > 0);
    }

    public ObservableCollection<CaptureAdapter> Adapters { get; } = [];
    public ObservableCollection<PacketRow> Packets { get; } = [];
    public BannerState Banner { get; } = new(BannerKind.Idle, Strings.NotStarted);
    public AsyncRelayCommand StartCommand { get; }
    public AsyncRelayCommand PauseCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand SaveCommand { get; }
    public Func<DateTime> Clock { get; init; } = () => DateTime.Now;
    public TimeSpan Tick { get; init; } = TimeSpan.FromMilliseconds(500);

    public CaptureAdapter? SelectedAdapter { get; set => Set(ref field, value); }
    public string TargetIp { get; set => Set(ref field, value); } = "";
    public string Minutes { get; set => Set(ref field, value); } = "5";
    public string ElapsedText { get; private set => Set(ref field, value); } = CaptureTime.Elapsed(0);
    public string TotalText { get; private set => Set(ref field, value); } = "";
    public double Progress { get; private set => Set(ref field, value); }
    public string PacketText { get; private set => Set(ref field, value); } = "—";
    public bool HasMetrics { get; private set => Set(ref field, value); }
    public string PreviewNote { get; private set => Set(ref field, value); } = "";
    public int PendingCount { get; private set { if (Set(ref field, value)) OnSegmentsChanged(); } }
    public int SavedCount { get; private set { if (Set(ref field, value)) OnSegmentsChanged(); } }
    public string SegmentsNote { get; private set => Set(ref field, value); } = "";
    public CaptureState State { get; private set { if (Set(ref field, value)) OnStateChanged(); } }
    public bool IsCapturing => State is CaptureState.Running or CaptureState.Stopping;
    public bool CanEdit => State is CaptureState.Idle or CaptureState.Stopped;
    public string PauseLabel => State == CaptureState.Paused ? Strings.Resume : Strings.Pause;

    /// <summary>Finishes when the current segment has closed (used by close-window and tests).</summary>
    public Task Completion => _watch;

    public void Initialize()
    {
        try
        {
            Adapters.Clear();
            var all = _network.GetAdapters();
            var shown = AdapterOrder.ForDisplay(all, false) is { Count: > 0 } usable ? usable : AdapterOrder.ForDisplay(all, true);
            shown.Select(CaptureAdapter.FromAdapter).ToList().ForEach(Adapters.Add);
            SelectedAdapter = Adapters.FirstOrDefault();
            RefreshPending();
            if (PendingCount > 0) Banner.Show(BannerKind.Idle, Strings.NotStarted, Strings.PendingFound(PendingCount));
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    public void Stop()
    {
        if (State == CaptureState.Paused) StopWhilePaused();
        else if (State == CaptureState.Running) RequestSegmentStop(pause: false);
    }

    private async Task StartAsync()
    {
        if (!TryReadInputs()) return;
        (_secondsBefore, _shownCount, SavedCount) = (0, null, 0);
        TotalText = CaptureTime.Total(_run.Minutes);
        await StartSegmentAsync();
    }

    private bool TryReadInputs()
    {
        var ip = TargetIp.Trim();
        var minutesOk = int.TryParse(Minutes.Trim(), out var minutes) && minutes is >= CaptureTime.MinMinutes and <= CaptureTime.MaxMinutes;
        if (SelectedAdapter is null) ShowError(Strings.PickAdapter);
        else if (ip.Length > 0 && !IPv4.IsValid(ip)) ShowError(Strings.InvalidCaptureTarget);
        else if (!minutesOk) ShowError(Strings.InvalidMinutes);
        else
        {
            _run = (SelectedAdapter.Device, ip.Length > 0 ? ip : null, minutes);
            return true;
        }
        return false;
    }

    private int RemainingSeconds => (int)Math.Ceiling(_run.Minutes * 60 - _secondsBefore);

    private async Task StartSegmentAsync()
    {
        var output = _pending.NewSegmentPath();
        try { _session = await _engine.StartAsync(new CaptureRequest(_run.Device, output, RemainingSeconds, _run.Ip)); }
        catch (Exception ex)
        {
            ShowError(ex.Message);
            if (State == CaptureState.Paused) State = CaptureState.Stopped;
            return;
        }
        (_segmentStart, _pauseRequested, HasMetrics) = (Clock(), false, true);
        Packets.Clear();
        PreviewNote = Strings.WaitingPackets;
        State = CaptureState.Running;
        _watch = WatchAsync(_session, output);
    }

    private async Task WatchAsync(ICaptureSession session, string output)
    {
        try
        {
            while (await Task.WhenAny(session.Completion, Task.Delay(Tick)) != session.Completion) ShowProgress(session);
            ShowProgress(session);
            FinishSegment(await session.Completion, output);
        }
        catch (Exception ex) { FinishSegment(new CaptureResult(false, null, ex.Message), output); }
        finally { session.Dispose(); }
    }

    private void ShowProgress(ICaptureSession session)
    {
        var seconds = SegmentSeconds() + _secondsBefore;
        ElapsedText = CaptureTime.Elapsed(seconds);
        Progress = Math.Min(1, seconds / (_run.Minutes * 60.0));
        var preview = session.Preview();
        PacketText = CaptureTime.Packets(preview.Count);
        ShowPreview(preview);
        if (State == CaptureState.Running) ShowRunningBanner(preview.Count);
    }

    private double SegmentSeconds() => (Clock() - _segmentStart).TotalSeconds;

    private void ShowPreview(PreviewSnapshot preview)
    {
        if (preview.Error.Length > 0) { PreviewNote = Strings.PreviewFailed(preview.Error); return; }
        if (preview.Count == _shownCount) return;
        _shownCount = preview.Count;
        Packets.Clear();
        foreach (var row in preview.Rows) Packets.Add(row);
        PreviewNote = preview.Count > 0 ? Strings.PreviewCount(preview.Count ?? 0) : Strings.WaitingPackets;
    }

    private void ShowRunningBanner(long? count)
    {
        var silent = count == 0 && Clock() - _segmentStart >= NoPacketWarning;
        Banner.Show(silent ? BannerKind.Paused : BannerKind.Running, silent ? Strings.NoPacketsYet : Strings.Capturing);
    }

    private void FinishSegment(CaptureResult result, string output)
    {
        _secondsBefore += SegmentSeconds();
        _session = null;
        if (!result.Completed)
        {
            ShowError(result.Message);
            State = CaptureState.Stopped;
            return;
        }
        _pending.MarkComplete(output);
        RefreshPending();
        PacketText = CaptureTime.Packets(result.Packets);
        var paused = _pauseRequested && RemainingSeconds > 0;
        Banner.Show(paused ? BannerKind.Paused : BannerKind.Done, paused ? Strings.CapturePaused : Strings.CaptureStopped);
        State = paused ? CaptureState.Paused : CaptureState.Stopped;
    }

    private async Task PauseOrResumeAsync()
    {
        if (State == CaptureState.Paused) await StartSegmentAsync();
        else RequestSegmentStop(pause: true);
    }

    private void RequestSegmentStop(bool pause)
    {
        _pauseRequested = pause;
        Banner.Show(BannerKind.Running, Strings.CaptureStopping);
        State = CaptureState.Stopping;
        _session?.RequestStop();
    }

    private void StopWhilePaused()
    {
        Banner.Show(BannerKind.Done, Strings.CaptureStopped);
        State = CaptureState.Stopped;
    }

    private void Save()
    {
        var before = PendingCount;
        try
        {
            var folder = _folder.EnsureCategory(Strings.CategoryCapture);
            if (folder is not null) _pending.SaveAll(folder);
        }
        catch (Exception ex) { ShowError(ex.Message); }
        finally
        {
            RefreshPending();
            SavedCount += before - PendingCount;
        }
    }

    /// <summary>Red banner with the message only (time/packet metrics hidden).</summary>
    private void ShowError(string message)
    {
        HasMetrics = false;
        Banner.Error(message);
    }

    private void RefreshPending() => PendingCount = _pending.Completed().Count;

    private void OnSegmentsChanged()
    {
        SegmentsNote = PendingCount > 0 ? Strings.SegmentsUnsaved(PendingCount) : SavedCount > 0 ? Strings.SegmentsSaved(SavedCount) : "";
        SaveCommand.RaiseCanExecuteChanged();
    }

    private void OnStateChanged()
    {
        OnPropertyChanged(nameof(IsCapturing));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(PauseLabel));
        StartCommand.RaiseCanExecuteChanged();
        PauseCommand.RaiseCanExecuteChanged();
        StopCommand.RaiseCanExecuteChanged();
        SaveCommand.RaiseCanExecuteChanged();
    }
}
