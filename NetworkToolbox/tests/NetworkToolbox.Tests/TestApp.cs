using NetworkToolbox.Core.Services;
using NetworkToolbox.Core.ViewModels;

namespace NetworkToolbox.Tests;

/// <summary>Builds view models wired to fakes.</summary>
internal static class TestApp
{
    public static OutputFolderViewModel Folder(FakeDialogs? dialogs = null) => new(dialogs ?? new FakeDialogs());

    public static LocalNetViewModel LocalNet(FakeNetwork network, FakeRunner runner, OutputFolderViewModel folder) =>
        new(network, new IpconfigService(runner), folder);

    public static ConnectionViewModel Connection(FakeProbe probe, FakeDialogs? dialogs = null)
    {
        dialogs ??= new FakeDialogs();
        return new(probe, Folder(dialogs), dialogs) { PingGap = TimeSpan.Zero };
    }

    public static ScanViewModel Scan(FakeNetwork network, FakeScanner scanner, FakeDialogs? dialogs = null, FakeImages? images = null) =>
        new(network, scanner, scanner, images ?? new FakeImages(), Folder(dialogs));

    public static MainViewModel Shell()
    {
        var folder = Folder();
        return new MainViewModel(folder, LocalNet(new FakeNetwork(), new FakeRunner(), folder),
            Scan(new FakeNetwork(), new FakeScanner()), Connection(new FakeProbe()), new CaptureViewModel());
    }
}
