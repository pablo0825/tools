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

    public static CaptureViewModel Capture(FakeNetwork network, FakeCaptureEngine engine, string pending,
        FakeClock? clock = null, FakeDialogs? dialogs = null)
    {
        clock ??= new FakeClock();
        return new(network, engine, new PendingCaptures(pending), Folder(dialogs)) { Clock = () => clock.Now, Tick = TimeSpan.FromMilliseconds(5) };
    }

    public static MainViewModel Shell(FakeDialogs? dialogs = null, CaptureViewModel? capture = null)
    {
        dialogs ??= new FakeDialogs();
        var folder = Folder(dialogs);
        capture ??= Capture(new FakeNetwork(), new FakeCaptureEngine(), Path.GetTempPath());
        return new MainViewModel(dialogs, folder, LocalNet(new FakeNetwork(), new FakeRunner(), folder),
            Scan(new FakeNetwork(), new FakeScanner()), Connection(new FakeProbe()), capture);
    }

    /// <summary>Waits for background view-model work (capture watch loop) to reach a state.</summary>
    public static async Task Until(Func<bool> condition, string what)
    {
        for (var i = 0; i < 400 && !condition(); i++) await Task.Delay(10);
        Assert.IsTrue(condition(), "timed out waiting for " + what);
    }
}
