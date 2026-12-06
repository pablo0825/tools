using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class WingetRulesTests
{
    [TestMethod]
    public void FirstVersion_ReadsVersionTable() =>
        Assert.AreEqual("24.11.0", VersionParser.FirstVersion("Found Node.js [OpenJS.NodeJS.LTS]\r\nVersion\r\n-------\r\n24.11.0\r\n24.10.0\r\n"));

    [TestMethod]
    [DataRow("Error 0x80070001: Failed package 3.13")]
    [DataRow("Downloading 1.2 MB / 3.4 MB")]
    [DataRow("")]
    public void FirstVersion_IgnoresNumbersInsideText(string output) => Assert.IsNull(VersionParser.FirstVersion(output));

    [TestMethod]
    [DataRow("2.5.4594.1", true)]
    [DataRow("1.0.0-beta.2", true)]
    [DataRow("5", false)]
    [DataRow("v1.2", false)]
    [DataRow("1.2 ", false)]
    public void IsVersion(string text, bool expected) => Assert.AreEqual(expected, VersionParser.IsVersion(text));

    [TestMethod]
    [DataRow(0, WingetOutcome.Ok)]
    [DataRow(3010, WingetOutcome.OkRebootNeeded)]
    [DataRow(1641, WingetOutcome.OkRebootNeeded)]
    [DataRow(-1978335212, WingetOutcome.PackageNotFound)]
    [DataRow(-1978335189, WingetOutcome.NoApplicableUpdate)]
    [DataRow(1, WingetOutcome.Failed)]
    [DataRow(-1, WingetOutcome.Failed)]
    public void ExitCodes_Map(int code, WingetOutcome expected) => Assert.AreEqual(expected, WingetExitCodes.Map(code));

    [TestMethod]
    public void InstallArgs_PinVersion_AndAddOverrideForPython()
    {
        var python = PackageCatalog.All.Single(p => p.IsPython);
        var args = WingetArgs.Install(python, "3.14.1");
        CollectionAssert.IsSubsetOf(new[] { "--version", "3.14.1", "--silent", "--exact", "--source", "winget" }, args);
        Assert.AreEqual("/quiet InstallAllUsers=1 PrependPath=1 Include_test=0", args[^1]);
        Assert.AreEqual("--override", args[^2]);
    }

    [TestMethod]
    public void InstallArgs_NoOverride_ForOthers() =>
        CollectionAssert.DoesNotContain(WingetArgs.Install(PackageCatalog.All[0], "4.4.1"), "--override");

    [TestMethod]
    public void UninstallArgs_UseGivenId() =>
        Assert.AreEqual("uninstall --id Python.Python.3.13 --exact --source winget --silent --accept-source-agreements --disable-interactivity",
            string.Join(' ', WingetArgs.Uninstall("Python.Python.3.13")));

    [TestMethod]
    public void NpcapArgs_AreInteractive() => CollectionAssert.Contains(WingetArgs.InstallInteractive("Insecure.Npcap"), "--interactive");
}
