using NetworkToolbox.Core.ViewModels;
using NetworkToolbox.Services;

namespace NetworkToolbox;

/// <summary>Composition root: the only place that picks concrete services.</summary>
public static class Composition
{
    public static MainViewModel CreateMainViewModel()
    {
        var dialogs = new DialogService();
        var folder = new OutputFolderViewModel(dialogs);
        return new MainViewModel(folder, new LocalNetViewModel(), new ScanViewModel(),
            new ConnectionViewModel(), new CaptureViewModel());
    }
}
