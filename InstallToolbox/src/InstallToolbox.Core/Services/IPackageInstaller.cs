using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

public interface IPackageInstaller
{
    Task<OperationResult> InstallAsync(Package package, string version);

    Task<OperationResult> UninstallAsync(Package package);

    /// <summary>Interactive Npcap install; opens the download page when winget has no package.</summary>
    Task<NpcapResult> InstallNpcapAsync();
}
