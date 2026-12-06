using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class ExecutableFinderTests
{
    private const string ProgramFiles = @"C:\Program Files";
    private const string WindowsApps = @"C:\Users\example\AppData\Local\Microsoft\WindowsApps";
    private const string UserBin = @"C:\Users\example\bin";
    private readonly FakeFileSystem _files = new();
    private readonly FakeRegistry _registry = new();

    private IReadOnlyList<InstalledEntry> Find() =>
        new ExecutableFinder(_files, _registry, () => new SearchLocations([ProgramFiles], [WindowsApps, UserBin])).Find();

    [TestMethod]
    public void NothingOnDisk_FindsNothing() => Assert.IsEmpty(Find());

    [TestMethod]
    public void GitExeInProgramFiles_IsFoundWithVersion()
    {
        _files.Add(Path.Combine(ProgramFiles, @"Git\cmd\git.exe"), "2.47.1");
        Assert.AreEqual(new InstalledEntry("Git", "2.47.1", true), Find().Single());
    }

    [TestMethod]
    public void ToolOnPath_IsFound_WithUnknownVersion()
    {
        _files.Add(Path.Combine(UserBin, "node.exe"), null);
        Assert.AreEqual(new InstalledEntry("Node.js", "版本未知", true), Find().Single());
    }

    [TestMethod]
    public void PythonStubInWindowsApps_IsIgnored()
    {
        _files.Add(Path.Combine(WindowsApps, "python.exe"), "3.12.0");
        Assert.IsEmpty(Find());
    }

    [TestMethod]
    public void PythonInProgramFiles_IsNamedByVersion()
    {
        var folder = Path.Combine(ProgramFiles, "Python312");
        _files.AddFolder(ProgramFiles, folder);
        _files.Add(Path.Combine(folder, "python.exe"), "3.12.10");
        Assert.AreEqual(new InstalledEntry("Python 3.12.10", "3.12.10", true), Find().Single());
    }

    [TestMethod]
    public void PythonFromRegistry_IsFound()
    {
        _registry.PythonPaths.Add(@"D:\Py\python.exe");
        _files.Add(@"D:\Py\python.exe", "3.13.1");
        Assert.AreEqual("Python 3.13.1", Find().Single().Name);
    }

    [TestMethod]
    public void Python2_IsIgnored()
    {
        _files.Add(Path.Combine(UserBin, "python.exe"), "2.7.18");
        Assert.IsEmpty(Find());
    }

    [TestMethod]
    public void SamePathTwice_IsReportedOnce()
    {
        _registry.PythonPaths.Add(Path.Combine(UserBin, "python.exe"));
        _files.Add(Path.Combine(UserBin, "python.exe"), "3.14.0");
        Assert.HasCount(1, Find());
    }
}
