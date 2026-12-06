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
        var folder = new OutputFolderViewModel(dialogs);
        var localNet = new LocalNetViewModel(network, new IpconfigService(runner), folder);
        return new MainViewModel(folder, localNet, new ScanViewModel(), new ConnectionViewModel(), new CaptureViewModel());
    }
}
