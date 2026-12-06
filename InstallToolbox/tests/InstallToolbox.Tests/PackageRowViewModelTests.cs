using InstallToolbox.Core;
using InstallToolbox.Core.Models;
using InstallToolbox.Core.ViewModels;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class PackageRowViewModelTests
{
    private static PackageRowViewModel NewRow() =>
        new(PackageCatalog.All[0], _ => Task.CompletedTask, _ => Task.CompletedTask);

    [TestMethod]
    public void Installed_ShowsInstalledVersion_AndCanOnlyBeRemoved()
    {
        var row = NewRow();
        row.SetState(new PackageState(true, "4.2.0", row.Package.Id));
        Assert.AreEqual("4.2.0", row.VersionText);
        Assert.IsTrue(row.RemoveCommand.CanExecute(null));
        Assert.IsFalse(row.InstallCommand.CanExecute(null));
        Assert.IsFalse(row.IsSelectable);
    }

    [TestMethod]
    public void Missing_WithoutLatestVersion_CannotInstall()
    {
        var row = NewRow();
        row.SetChecking(true);
        Assert.AreEqual(Strings.VersionChecking, row.VersionText);
        row.SetChecking(false);
        row.SetLatest(new VersionResult(null, "boom"));
        Assert.AreEqual(Strings.VersionUnknown, row.VersionText);
        Assert.AreEqual("boom", row.VersionTip);
        Assert.IsFalse(row.InstallCommand.CanExecute(null));
    }

    [TestMethod]
    public void Missing_WithLatestVersion_CanInstallUnlessBusy()
    {
        var row = NewRow();
        row.SetLatest(new VersionResult("4.4.1"));
        Assert.AreEqual("4.4.1", row.VersionText);
        Assert.IsTrue(row.InstallCommand.CanExecute(null));
        row.SetIdle(false);
        Assert.IsFalse(row.InstallCommand.CanExecute(null));
        Assert.IsFalse(row.IsSelectable);
    }

    [TestMethod]
    public void BecomingInstalled_ClearsCheck()
    {
        var row = NewRow();
        row.IsChecked = true;
        row.SetState(new PackageState(true, "1", row.Package.Id));
        Assert.IsFalse(row.IsChecked);
    }
}
