using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class DetectionServiceTests
{
    [TestMethod]
    public async Task Detect_CombinesRegistryAndExes()
    {
        var registry = new FakeRegistry();
        registry.Entries.Add(new InstalledEntry("AnyDesk", "9.0"));
        registry.Entries.Add(new InstalledEntry("Git", "2.0"));
        var files = new FakeFileSystem();
        files.Add(Path.Combine(@"C:\Tools\code", "Code.exe"), "1.95.0");
        var finder = new ExecutableFinder(files, registry, () => new SearchLocations([], [@"C:\Tools\code"]));
        var states = await new DetectionService(registry, finder).DetectAsync();
        Assert.IsTrue(states["AnyDesk.AnyDesk"].Installed);
        Assert.IsFalse(states["Git.Git"].Installed);
        Assert.AreEqual("1.95.0", states["Microsoft.VisualStudioCode"].Version);
        Assert.HasCount(7, states);
    }

    [TestMethod]
    public void Npcap_IsTheNpcapService()
    {
        var registry = new FakeRegistry();
        registry.Services.Add("npcap");
        Assert.IsTrue(new DetectionService(registry, new ExecutableFinder(new FakeFileSystem(), registry, () => new([], []))).IsNpcapInstalled());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task RealMachine_DetectsWithoutErrors()
    {
        var registry = new WindowsRegistry();
        var finder = new ExecutableFinder(new FileSystem(), registry, SearchLocations.FromEnvironment);
        var states = await new DetectionService(registry, finder).DetectAsync();
        Assert.HasCount(7, states);
        Assert.IsNotEmpty(registry.UninstallEntries());
    }
}
