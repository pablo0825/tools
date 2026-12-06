using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>Registry reads used for detection (fake in tests).</summary>
public interface IRegistryReader
{
    /// <summary>DisplayName/DisplayVersion from HKLM, HKLM WOW6432Node and HKCU uninstall keys.</summary>
    IReadOnlyList<InstalledEntry> UninstallEntries();

    /// <summary>python.exe paths from PythonCore\*\InstallPath.</summary>
    IReadOnlyList<string> PythonExePaths();

    bool ServiceExists(string name);
}
