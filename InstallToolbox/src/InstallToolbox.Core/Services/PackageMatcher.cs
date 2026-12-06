using System.Text.RegularExpressions;
using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>Decides from found entries whether a package is installed (rules of v0.3.9).</summary>
public static class PackageMatcher
{
    public static PackageState GetState(Package package, IReadOnlyList<InstalledEntry> entries)
    {
        var found = entries.Where(e => Regex.IsMatch(e.Name, package.Match, RegexOptions.IgnoreCase)).ToList();
        var fromExe = found.Where(e => e.FromExe).ToList();
        // A found exe is the most reliable; RequireExe packages (Git) never trust the registry alone.
        var shown = fromExe.Count > 0 || package.RequireExe ? fromExe : found;
        var version = string.Join(", ", shown.Select(e => e.Version).Distinct());
        return new PackageState(shown.Count > 0, version, UninstallId(package, found));
    }

    /// <summary>Python is uninstalled with the id of the installed minor line, e.g. Python.Python.3.13.</summary>
    public static string UninstallId(Package package, IReadOnlyList<InstalledEntry> found)
    {
        if (!package.IsPython || found.Count == 0) return package.Id;
        var minor = Regex.Match(found[0].Version, @"^3\.\d+");
        return minor.Success ? "Python.Python." + minor.Value : package.Id;
    }
}
