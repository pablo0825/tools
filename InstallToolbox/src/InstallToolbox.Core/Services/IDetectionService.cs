using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>Finds which packages are installed on this PC.</summary>
public interface IDetectionService
{
    /// <summary>State per package id.</summary>
    Task<IReadOnlyDictionary<string, PackageState>> DetectAsync();

    bool IsNpcapInstalled();
}
