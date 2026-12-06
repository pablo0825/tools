using InstallToolbox.Core;
using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;
using InstallToolbox.Core.ViewModels;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class MainViewModelTests
{
    private readonly FakeDetection _detection = new();
    private readonly FakeWinget _winget = new();
    private readonly FakeNetwork _network = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly FakeUrlOpener _urls = new();

    private MainViewModel NewViewModel() =>
        new(PackageCatalog.All, _detection, _winget, _network, new PackageInstaller(_winget, _detection, _urls), _dialogs);

    private async Task<MainViewModel> ReadyViewModel()
    {
        var vm = NewViewModel();
        await vm.InitializeAsync();
        return vm;
    }

    private void InstallEverythingOnRun() =>
        _winget.OnRun = args => _detection.SetInstalled(args[2]);

    private void InstallAllExcept(string id)
    {
        foreach (var p in PackageCatalog.All.Where(p => p.Id != id)) _detection.SetInstalled(p.Id);
    }

    [TestMethod]
    public async Task Initialize_ShowsCounts()
    {
        _detection.SetInstalled("Git.Git");
        var vm = NewViewModel();
        await vm.InitializeAsync();
        Assert.AreEqual("1 項已安裝", vm.InstalledCountText);
        Assert.AreEqual("6 項待安裝", vm.MissingCountText);
        Assert.IsTrue(vm.HasMissing);
    }

    [TestMethod]
    public async Task SelectAll_ChecksOnlyMissingRows()
    {
        _detection.SetInstalled("Git.Git");
        var vm = NewViewModel();
        await vm.InitializeAsync();
        vm.AllMissingSelected = true;
        Assert.AreEqual(6, vm.Rows.Count(r => r.IsChecked));
        Assert.IsTrue(vm.AllMissingSelected);
    }

    [TestMethod]
    public async Task NpcapNeeded_OnlyWhenWiresharkInstalledWithoutNpcap()
    {
        _detection.SetInstalled(PackageCatalog.WiresharkId);
        _detection.NpcapInstalled = false;
        var vm = NewViewModel();
        await vm.InitializeAsync();
        Assert.IsTrue(vm.IsNpcapNeeded);
    }

    [TestMethod]
    public async Task VersionCheck_FillsRows_AndShowsTime()
    {
        _winget.Versions["AnyDesk.AnyDesk"] = new VersionResult("9.8.5");
        var vm = NewViewModel();
        await vm.InitializeAsync();
        Assert.AreEqual("9.8.5", vm.Rows.Single(r => r.Name == "AnyDesk").VersionText);
        Assert.IsTrue(vm.AreVersionsChecked);
        StringAssert.StartsWith(vm.VersionStatusText, "最新版本已查詢 ");
        Assert.IsTrue(vm.IsStatusPlaceholder);
        Assert.AreEqual(Strings.NotStarted, vm.StatusText);
    }

    [TestMethod]
    public async Task PartialFailure_IsReported()
    {
        _winget.Versions["Git.Git"] = new VersionResult(null, "boom");
        var vm = NewViewModel();
        await vm.InitializeAsync();
        Assert.AreEqual(Strings.PartialVersionFailure, vm.StatusText);
    }

    [TestMethod]
    public async Task Offline_ShowsMessage_WithoutQuerying()
    {
        _network.Online = false;
        var vm = NewViewModel();
        await vm.InitializeAsync();
        Assert.AreEqual(Strings.Offline, vm.StatusText);
        Assert.AreEqual(Strings.VersionsUnavailable, vm.VersionStatusText);
    }

    [TestMethod]
    public async Task WingetMissing_ShowsMessage()
    {
        _winget.Available = false;
        var vm = NewViewModel();
        await vm.InitializeAsync();
        Assert.AreEqual(Strings.WingetMissing, vm.StatusText);
    }

    [TestMethod]
    public async Task Close_DuringVersionCheck_CancelsIt()
    {
        _winget.Gate = new TaskCompletionSource();
        var vm = NewViewModel();
        var init = vm.InitializeAsync();
        Assert.AreEqual(Strings.CheckingVersions, vm.VersionStatusText);
        Assert.IsFalse(vm.IsIdle);
        Assert.IsTrue(vm.TryClose());
        await init;
        Assert.IsTrue(vm.IsIdle);
    }

    [TestMethod]
    public async Task InstallAll_InstallsOnlyMissing_InOrder()
    {
        InstallAllExcept("AnyDesk.AnyDesk");
        _detection.States.Remove("Git.Git");
        InstallEverythingOnRun();
        var vm = await ReadyViewModel();
        await vm.InstallAllCommand.ExecuteAsync();
        CollectionAssert.AreEqual(new[] { "AnyDesk.AnyDesk", "Git.Git" }, _winget.Commands.Select(c => c.Split(' ')[2]).ToArray());
        Assert.AreEqual(Strings.AllDone, vm.StatusText);
        Assert.IsFalse(vm.HasMissing);
        Assert.IsTrue(vm.IsIdle);
    }

    [TestMethod]
    public async Task InstallSelected_InstallsOnlyChecked()
    {
        InstallEverythingOnRun();
        var vm = await ReadyViewModel();
        vm.Rows.Single(r => r.Name == "Node.js").IsChecked = true;
        await vm.InstallSelectedCommand.ExecuteAsync();
        StringAssert.StartsWith(_winget.Commands.Single(), "install --id OpenJS.NodeJS.LTS");
    }

    [TestMethod]
    public async Task Install_ShowsProgress_AndBlocksClose()
    {
        _winget.Gate = new TaskCompletionSource();
        InstallAllExcept("AnyDesk.AnyDesk");
        var vm = NewViewModel();
        _winget.Gate.SetResult();
        await vm.InitializeAsync();
        _winget.Gate = new TaskCompletionSource();
        var install = vm.InstallAllCommand.ExecuteAsync();
        Assert.AreEqual("正在安裝 AnyDesk（1/1）", vm.StatusText);
        Assert.IsTrue(vm.IsWorking);
        Assert.AreEqual("已 0 秒", vm.ElapsedText);
        Assert.IsFalse(vm.TryClose());
        Assert.AreEqual(Strings.CloseBlocked, _dialogs.Messages.Single());
        Assert.IsFalse(vm.RefreshCommand.CanExecute(null));
        _winget.Gate.SetResult();
        await install;
        Assert.IsTrue(vm.TryClose());
    }

    [TestMethod]
    public async Task Progress_IsNotPlaceholder_AndResultStays()
    {
        InstallAllExcept("AnyDesk.AnyDesk");
        _winget.OnRun = args => _detection.SetInstalled(args[2]);
        var vm = await ReadyViewModel();
        Assert.IsTrue(vm.IsStatusPlaceholder);
        await vm.InstallAllCommand.ExecuteAsync();
        Assert.IsFalse(vm.IsStatusPlaceholder);
        Assert.IsFalse(vm.IsWorking);
    }

    [TestMethod]
    public async Task Install_Failure_ListsPackageAndMessage()
    {
        InstallAllExcept("AnyDesk.AnyDesk");
        var vm = await ReadyViewModel();
        await vm.InstallAllCommand.ExecuteAsync();
        Assert.AreEqual("AnyDesk：" + Strings.Unchanged, vm.StatusText);
    }

    [TestMethod]
    public async Task Install_Offline_DoesNotRunWinget()
    {
        var vm = await ReadyViewModel();
        _network.Online = false;
        await vm.InstallAllCommand.ExecuteAsync();
        Assert.AreEqual(Strings.Offline, vm.StatusText);
        Assert.IsEmpty(_winget.Commands);
    }

    [TestMethod]
    public async Task Install_MissingVersion_AsksToRecheck()
    {
        _winget.Versions["Git.Git"] = new VersionResult(null, "boom");
        var vm = await ReadyViewModel();
        await vm.InstallAllCommand.ExecuteAsync();
        Assert.AreEqual(Strings.MissingVersion("Git"), vm.StatusText);
        Assert.IsEmpty(_winget.Commands);
    }

    [TestMethod]
    public async Task Wireshark_Install_IsFollowedByNpcap()
    {
        InstallAllExcept(PackageCatalog.WiresharkId);
        _detection.NpcapInstalled = false;
        _winget.OnRun = args =>
        {
            if (args[2] == PackageCatalog.WiresharkId) _detection.SetInstalled(args[2]);
            else _detection.NpcapInstalled = true;
        };
        var vm = await ReadyViewModel();
        await vm.InstallAllCommand.ExecuteAsync();
        StringAssert.Contains(_winget.Commands[1], "Insecure.Npcap");
        Assert.AreEqual(Strings.AllDone + Strings.Separator + Strings.NpcapInstalled, vm.StatusText);
        Assert.IsFalse(vm.IsNpcapNeeded);
    }

    [TestMethod]
    public async Task NothingMissing_InstallAll_RunsNpcapWhenNeeded()
    {
        InstallAllExcept("none");
        _detection.NpcapInstalled = false;
        _winget.ExitCode = _ => WingetExitCodes.PackageNotFound;
        var vm = await ReadyViewModel();
        await vm.InstallAllCommand.ExecuteAsync();
        Assert.AreEqual(Strings.NpcapManual, vm.StatusText);
        Assert.HasCount(1, _urls.Opened);
    }

    [TestMethod]
    public async Task NothingMissing_InstallAll_SaysSo()
    {
        InstallAllExcept("none");
        var vm = await ReadyViewModel();
        await vm.InstallAllCommand.ExecuteAsync();
        Assert.AreEqual(Strings.NothingToInstall, vm.StatusText);
    }

    [TestMethod]
    public async Task Remove_AsksFirst_AndCancelDoesNothing()
    {
        _detection.SetInstalled("Git.Git");
        _dialogs.Answer = false;
        var vm = await ReadyViewModel();
        await vm.Rows.Single(r => r.Name == "Git").RemoveCommand.ExecuteAsync();
        Assert.AreEqual(Strings.ConfirmRemove("Git"), _dialogs.Messages.Single());
        Assert.IsEmpty(_winget.Commands);
    }

    [TestMethod]
    public async Task Remove_Confirmed_UninstallsAndRedetects()
    {
        _detection.SetInstalled("Git.Git");
        _winget.OnRun = _ => _detection.States.Remove("Git.Git");
        var vm = await ReadyViewModel();
        await vm.Rows.Single(r => r.Name == "Git").RemoveCommand.ExecuteAsync();
        StringAssert.StartsWith(_winget.Commands.Single(), "uninstall --id Git.Git");
        Assert.IsTrue(vm.Rows.Single(r => r.Name == "Git").IsMissing);
        Assert.AreEqual(Strings.AllDone, vm.StatusText);
    }

    [TestMethod]
    public async Task WingetMissing_InstallShowsMessage()
    {
        var vm = await ReadyViewModel();
        _winget.Available = false;
        await vm.InstallAllCommand.ExecuteAsync();
        Assert.AreEqual(Strings.WingetMissing, vm.StatusText);
    }
}
