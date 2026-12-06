using System.ComponentModel;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Core.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IDialogService _dialogs;
    private readonly LocalNetViewModel _localNet;
    private readonly ScanViewModel _scan;
    private readonly ConnectionViewModel _connection;
    private readonly CaptureViewModel _capture;
    private readonly NavItem _captureNav;

    public MainViewModel(IDialogService dialogs, OutputFolderViewModel folder, LocalNetViewModel localNet, ScanViewModel scan,
        ConnectionViewModel connection, CaptureViewModel capture)
    {
        (_dialogs, Folder, _localNet, _scan, _connection, _capture) = (dialogs, folder, localNet, scan, connection, capture);
        Pages =
        [
            new NavItem("localnet", Strings.NavLocalNet, "IconMonitor", localNet),
            _captureNav = new NavItem("capture", Strings.NavCapture, "IconPulse", capture),
            new NavItem("scan", Strings.NavScan, "IconSearch", scan),
            new NavItem("connection", Strings.NavConnection, "IconArrow", connection),
        ];
        Selected = Pages[0];
        capture.PropertyChanged += OnCaptureChanged;
    }

    public OutputFolderViewModel Folder { get; }
    public IReadOnlyList<NavItem> Pages { get; }
    public string Title => Strings.AppTitle;
    public string VersionText => Strings.Version(AppInfo.Version);
    public NavItem Selected { get; set => Set(ref field, value); }
    public bool IsBusy => _capture.IsCapturing || _scan.IsRunning || _connection.IsRunning;

    /// <summary>First data load after the window appears (also used before screenshots).</summary>
    public Task InitializeAsync()
    {
        _scan.LoadAdapters();
        _capture.Initialize();
        return _localNet.RefreshAsync();
    }

    /// <summary>Running work must be stopped first; unsaved captures need a confirmation.</summary>
    public CloseDecision DecideClose()
    {
        if (IsBusy) return _dialogs.Confirm(Strings.StopBeforeClose) ? CloseDecision.StopThenClose : CloseDecision.Cancel;
        if (_capture.PendingCount > 0 && !_dialogs.Confirm(Strings.UnsavedCaptureClose)) return CloseDecision.Cancel;
        return CloseDecision.Close;
    }

    public async Task StopAllAsync()
    {
        _capture.Stop();
        _scan.Stop();
        _connection.Stop();
        for (var waited = 0; IsBusy && waited < 300; waited++) await Task.Delay(100);
    }

    private void OnCaptureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CaptureViewModel.IsCapturing)) _captureNav.HasDot = _capture.IsCapturing;
    }
}
