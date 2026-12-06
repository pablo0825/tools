namespace InstallToolbox.Core.Models;

/// <summary>Something found on this PC: an uninstall-registry entry or an exe (<paramref name="FromExe"/>).</summary>
public sealed record InstalledEntry(string Name, string Version, bool FromExe = false);
