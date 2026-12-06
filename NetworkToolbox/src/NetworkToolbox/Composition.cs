using NetworkToolbox.Core.Services;
using NetworkToolbox.Core.ViewModels;
using NetworkToolbox.Services;

namespace NetworkToolbox;

/// <summary>Composition root: the only place that picks concrete services.</summary>
public static class Composition
{
    public static MainViewModel CreateMainViewModel()
    {
        var dialogs = new DialogService();
        var runner = new ProcessRunner();
        var network = new NetworkInfoService();
        var probe = new NetworkProbe();
        var folder = new OutputFolderViewModel(dialogs);
        var localNet = new LocalNetViewModel(network, new IpconfigService(runner), folder);
        var advanced = new AdvancedScanner(runner, ToolLocator.FindScannerConsole, AppPaths.Pending);
        var scan = new ScanViewModel(network, advanced, new BasicPingScanner(probe), new ScanImageExporter(), folder);
        var connection = new ConnectionViewModel(probe, folder, dialogs);
        return new MainViewModel(folder, localNet, scan, connection, new CaptureViewModel());
    }
}
