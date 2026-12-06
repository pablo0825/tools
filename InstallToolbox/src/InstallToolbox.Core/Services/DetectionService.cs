using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>Combines exe and uninstall-registry detection for the whole catalog.</summary>
public sealed class DetectionService(IRegistryReader registry, ExecutableFinder finder) : IDetectionService
{
    public Task<IReadOnlyDictionary<string, PackageState>> DetectAsync() =>
        Task.Run<IReadOnlyDictionary<string, PackageState>>(Detect);

    public bool IsNpcapInstalled() => registry.ServiceExists(PackageCatalog.NpcapServiceName);

    private Dictionary<string, PackageState> Detect()
    {
        // Exe entries first: Python's uninstall id comes from the first match.
        var entries = finder.Find().Concat(registry.UninstallEntries()).ToList();
        return PackageCatalog.All.ToDictionary(p => p.Id, p => PackageMatcher.GetState(p, entries));
    }
}
