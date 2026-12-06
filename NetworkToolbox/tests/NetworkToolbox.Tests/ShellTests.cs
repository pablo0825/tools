using NetworkToolbox.Core;
using NetworkToolbox.Core.Services;
using NetworkToolbox.Core.ViewModels;

namespace NetworkToolbox.Tests;

[TestClass]
public sealed class ShellTests
{
    [TestMethod]
    public void ScreenshotFolder_ReadsValueAfterSwitch()
    {
        Assert.AreEqual("out", CommandLine.ScreenshotFolder(["--screenshots", "out"]));
        Assert.IsNull(CommandLine.ScreenshotFolder(["--screenshots"]));
        Assert.IsNull(CommandLine.ScreenshotFolder([]));
    }

    [TestMethod]
    public void OutputPaths_NeverCollide()
    {
        var paths = Enumerable.Range(0, 100).Select(_ => OutputPaths.New("x", "test", "txt")).ToList();
        Assert.HasCount(100, paths.Distinct());
        StringAssert.Matches(Path.GetFileName(paths[0]), new(@"^test_\d{8}_\d{6}_\d{3}_[0-9a-f]{6}\.txt$"));
    }

    [TestMethod]
    public void OutputFolder_StartsEmpty_AndCancelKeepsItEmpty()
    {
        var folder = new OutputFolderViewModel(new FakeDialogs());
        Assert.AreEqual("", folder.Path);
        Assert.IsNull(folder.EnsureCategory("x"));
    }

    [TestMethod]
    public void OutputFolder_EnsureCategory_PicksOnceThenCreatesSubfolder()
    {
        using var temp = new TempFolder();
        var dialogs = new FakeDialogs { FolderToPick = temp.Path };
        var folder = new OutputFolderViewModel(dialogs);
        var category = folder.EnsureCategory("IP掃描");
        Assert.AreEqual(Path.Combine(temp.Path, "IP掃描"), category);
        folder.EnsureCategory("IP掃描");
        Assert.AreEqual(1, dialogs.PickCount);
    }

    [TestMethod]
    public void OutputFolder_Open_BrowsesWhenEmpty()
    {
        var dialogs = new FakeDialogs { FolderToPick = "/x" };
        new OutputFolderViewModel(dialogs).OpenCommand.Execute(null);
        CollectionAssert.AreEqual(new[] { "/x" }, dialogs.Opened);
    }

    [TestMethod]
    public void MainViewModel_HasFourPagesInSpecOrder()
    {
        var main = new MainViewModel(new OutputFolderViewModel(new FakeDialogs()), new LocalNetViewModel(),
            new ScanViewModel(), new ConnectionViewModel(), new CaptureViewModel());
        CollectionAssert.AreEqual(new[] { "localnet", "scan", "connection", "capture" }, main.Pages.Select(p => p.Key).ToList());
        Assert.AreSame(main.Pages[0], main.Selected);
        Assert.AreEqual(Strings.AppTitle, main.Title);
    }

    [TestMethod]
    public async Task AsyncCommand_IsDisabledWhileRunning()
    {
        var gate = new TaskCompletionSource();
        var command = new AsyncRelayCommand(() => gate.Task);
        var run = command.ExecuteAsync();
        Assert.IsFalse(command.CanExecute(null));
        gate.SetResult();
        await run;
        Assert.IsTrue(command.CanExecute(null));
    }
}
