using InstallToolbox.Core.Models;
using InstallToolbox.Core.ViewModels;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class MainViewModelTests
{
    private readonly FakeDetection _detection = new();

    private MainViewModel NewViewModel() => new(PackageCatalog.All, _detection);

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
}
