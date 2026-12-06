using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class PackageMatcherTests
{
    private static Package Get(string id) => PackageCatalog.All.Single(p => p.Id == id);

    private static PackageState State(string id, params InstalledEntry[] entries) => PackageMatcher.GetState(Get(id), entries);

    [TestMethod]
    public void Catalog_HasSevenPackages() => Assert.HasCount(7, PackageCatalog.All);

    [TestMethod]
    [DataRow("WiresharkFoundation.Wireshark", "Wireshark 4.4.1 x64")]
    [DataRow("Famatech.AdvancedIPScanner", "Advanced IP Scanner 2.5")]
    [DataRow("AnyDesk.AnyDesk", "AnyDesk")]
    [DataRow("OpenJS.NodeJS.LTS", "Node.js")]
    [DataRow("Python.Python.3.14", "Python 3.13.1 (64-bit)")]
    [DataRow("Microsoft.VisualStudioCode", "Microsoft Visual Studio Code (User)")]
    public void RegistryName_IsDetected(string id, string displayName) =>
        Assert.IsTrue(State(id, new InstalledEntry(displayName, "1.0")).Installed);

    [TestMethod]
    [DataRow("WiresharkFoundation.Wireshark", "WiresharkPortable")]
    [DataRow("OpenJS.NodeJS.LTS", "Node.js 22 tools")]
    [DataRow("Python.Python.3.14", "Python Launcher")]
    [DataRow("Python.Python.3.14", "Python 2.7.18")]
    [DataRow("Git.Git", "Git LFS version 3.5.1")]
    public void SimilarName_IsNotDetected(string id, string displayName) =>
        Assert.IsFalse(State(id, new InstalledEntry(displayName, "1.0")).Installed);

    [TestMethod]
    public void Git_RegistryWithoutExe_IsNotInstalled() =>
        Assert.IsFalse(State("Git.Git", new InstalledEntry("Git", "2.47.1")).Installed);

    [TestMethod]
    public void Git_WithExe_IsInstalled() =>
        Assert.IsTrue(State("Git.Git", new InstalledEntry("Git", "2.47.1", FromExe: true)).Installed);

    [TestMethod]
    public void ExeVersion_WinsOverRegistryVersion()
    {
        var state = State("AnyDesk.AnyDesk", new InstalledEntry("AnyDesk", "9.0.4", true), new InstalledEntry("AnyDesk", "ad 9.0"));
        Assert.AreEqual("9.0.4", state.Version);
    }

    [TestMethod]
    public void Versions_AreJoinedOnce()
    {
        var state = State("Python.Python.3.14", new InstalledEntry("Python 3.12.1 (64-bit)", "3.12.1"),
            new InstalledEntry("Python 3.12.1 Core Interpreter (64-bit)", "3.12.1"), new InstalledEntry("Python 3.13.0 (64-bit)", "3.13.0"));
        Assert.AreEqual("3.12.1, 3.13.0", state.Version);
    }

    [TestMethod]
    public void Python_UninstallId_UsesInstalledMinor() =>
        Assert.AreEqual("Python.Python.3.13", State("Python.Python.3.14", new InstalledEntry("Python 3.13.1", "3.13.1", true)).UninstallId);

    [TestMethod]
    public void Python_NotInstalled_KeepsCatalogId() =>
        Assert.AreEqual("Python.Python.3.14", State("Python.Python.3.14").UninstallId);

    [TestMethod]
    public void OtherPackage_UninstallId_IsCatalogId() =>
        Assert.AreEqual("Git.Git", State("Git.Git", new InstalledEntry("Git", "2", true)).UninstallId);
}
