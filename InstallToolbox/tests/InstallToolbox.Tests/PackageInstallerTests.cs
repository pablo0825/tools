using InstallToolbox.Core;
using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class PackageInstallerTests
{
    private readonly FakeWinget _winget = new();
    private readonly FakeDetection _detection = new();
    private readonly FakeUrlOpener _urls = new();
    private static readonly Package AnyDesk = PackageCatalog.All.Single(p => p.Id == "AnyDesk.AnyDesk");

    private PackageInstaller NewInstaller() => new(_winget, _detection, _urls);

    private void InstallsOnRun(string id) => _winget.OnRun = _ => _detection.SetInstalled(id);

    [TestMethod]
    public async Task Install_Success_IsDone()
    {
        InstallsOnRun(AnyDesk.Id);
        var result = await NewInstaller().InstallAsync(AnyDesk, "9.8.5");
        Assert.AreEqual(new OperationResult(true, Strings.Done), result);
        StringAssert.StartsWith(_winget.Commands.Single(), "install --id AnyDesk.AnyDesk --exact --version 9.8.5");
    }

    [TestMethod]
    public async Task Install_AlreadyInstalled_IsSkipped()
    {
        _detection.SetInstalled(AnyDesk.Id);
        Assert.AreEqual(Strings.AlreadyInstalledSkipped, (await NewInstaller().InstallAsync(AnyDesk, "9.8.5")).Message);
        Assert.IsEmpty(_winget.Commands);
    }

    [TestMethod]
    public async Task Install_WithoutExactVersion_IsRefused()
    {
        Assert.IsFalse((await NewInstaller().InstallAsync(AnyDesk, "latest")).Ok);
        Assert.IsEmpty(_winget.Commands);
    }

    [TestMethod]
    public async Task Install_Reboot_IsOkWithHint()
    {
        InstallsOnRun(AnyDesk.Id);
        _winget.ExitCode = _ => 3010;
        Assert.AreEqual(new OperationResult(true, Strings.DoneRebootNeeded, true), await NewInstaller().InstallAsync(AnyDesk, "1.0"));
    }

    [TestMethod]
    public async Task Install_ExitOkButNotDetected_IsUnchanged() =>
        Assert.AreEqual(new OperationResult(false, Strings.Unchanged), await NewInstaller().InstallAsync(AnyDesk, "1.0"));

    [TestMethod]
    public async Task Install_Failure_PointsToLog()
    {
        _winget.ExitCode = _ => 1603;
        Assert.AreEqual(Strings.WingetFailed(1603, _winget.LogPath), (await NewInstaller().InstallAsync(AnyDesk, "1.0")).Message);
    }

    [TestMethod]
    public async Task Install_PackageNotFound_HasOwnMessage()
    {
        _winget.ExitCode = _ => WingetExitCodes.PackageNotFound;
        Assert.AreEqual(Strings.PackageNotFound, (await NewInstaller().InstallAsync(AnyDesk, "1.0")).Message);
    }

    [TestMethod]
    public async Task Uninstall_Python_UsesInstalledMinorId()
    {
        var python = PackageCatalog.All.Single(p => p.IsPython);
        _detection.States[python.Id] = new PackageState(true, "3.13.1", "Python.Python.3.13");
        _winget.OnRun = _ => _detection.States.Remove(python.Id);
        Assert.IsTrue((await NewInstaller().UninstallAsync(python)).Ok);
        StringAssert.StartsWith(_winget.Commands.Single(), "uninstall --id Python.Python.3.13 ");
    }

    [TestMethod]
    public async Task Uninstall_StillDetected_IsUnchanged()
    {
        _detection.SetInstalled(AnyDesk.Id);
        Assert.AreEqual(Strings.Unchanged, (await NewInstaller().UninstallAsync(AnyDesk)).Message);
    }

    [TestMethod]
    public async Task Npcap_AlreadyThere_RunsNothing()
    {
        Assert.AreEqual(NpcapResult.AlreadyInstalled, await NewInstaller().InstallNpcapAsync());
        Assert.IsEmpty(_winget.Commands);
    }

    [TestMethod]
    public async Task Npcap_FirstIdNotFound_TriesSecond()
    {
        _detection.NpcapInstalled = false;
        _winget.ExitCode = args => args.Contains("Insecure.Npcap") ? WingetExitCodes.PackageNotFound : 0;
        _winget.OnRun = args => _detection.NpcapInstalled = args.Contains("Nmap.Npcap");
        Assert.AreEqual(NpcapResult.Installed, await NewInstaller().InstallNpcapAsync());
        Assert.HasCount(2, _winget.Commands);
    }

    [TestMethod]
    public async Task Npcap_NoPackage_OpensDownloadPage()
    {
        _detection.NpcapInstalled = false;
        _winget.ExitCode = _ => WingetExitCodes.PackageNotFound;
        Assert.AreEqual(NpcapResult.OpenedDownloadPage, await NewInstaller().InstallNpcapAsync());
        Assert.AreEqual(PackageCatalog.NpcapDownloadUrl, _urls.Opened.Single());
    }

    [TestMethod]
    public async Task Npcap_Cancelled_IsFailed()
    {
        _detection.NpcapInstalled = false;
        _winget.ExitCode = _ => 1602;
        Assert.AreEqual(NpcapResult.Failed, await NewInstaller().InstallNpcapAsync());
        Assert.HasCount(1, _winget.Commands);
    }
}
