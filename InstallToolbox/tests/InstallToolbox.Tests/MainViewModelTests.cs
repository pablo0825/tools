using InstallToolbox.Core;
using InstallToolbox.Core.Models;
using InstallToolbox.Core.ViewModels;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class MainViewModelTests
{
    private readonly FakeDetection _detection = new();
    private readonly FakeWinget _winget = new();
    private readonly FakeNetwork _network = new();

    private MainViewModel NewViewModel() => new(PackageCatalog.All, _detection, _winget, _network);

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
        Assert.IsFalse(vm.HasStatusText);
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
}
