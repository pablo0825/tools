namespace NetworkToolbox.Core.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly LocalNetViewModel _localNet;
    private readonly ScanViewModel _scan;

    public MainViewModel(OutputFolderViewModel folder, LocalNetViewModel localNet, ScanViewModel scan,
        ConnectionViewModel connection, CaptureViewModel capture)
    {
        Folder = folder;
        (_localNet, _scan) = (localNet, scan);
        Pages =
        [
            new NavItem("localnet", Strings.NavLocalNet, "IconMonitor", localNet),
            new NavItem("scan", Strings.NavScan, "IconSearch", scan),
            new NavItem("connection", Strings.NavConnection, "IconArrow", connection),
            new NavItem("capture", Strings.NavCapture, "IconPulse", capture),
        ];
        Selected = Pages[0];
    }

    public OutputFolderViewModel Folder { get; }
    public IReadOnlyList<NavItem> Pages { get; }
    public string Title => Strings.AppTitle;
    public string VersionText => Strings.Version(AppInfo.Version);

    public NavItem Selected { get; set => Set(ref field, value); }

    /// <summary>First data load after the window appears (also used before screenshots).</summary>
    public Task InitializeAsync()
    {
        _scan.LoadAdapters();
        return _localNet.RefreshAsync();
    }
}
