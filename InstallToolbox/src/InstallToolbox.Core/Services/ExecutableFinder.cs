using System.Text.RegularExpressions;
using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>Finds package exes in known install folders and on PATH.</summary>
public sealed class ExecutableFinder(IFileSystem files, IRegistryReader registry, Func<SearchLocations> locations)
{
    public IReadOnlyList<InstalledEntry> Find()
    {
        var where = locations();
        var tools = PackageCatalog.All.Where(p => p.ExeName.Length > 0).SelectMany(p => FindTool(p, where));
        return [.. tools.Concat(FindPython(where))];
    }

    private IEnumerable<InstalledEntry> FindTool(Package package, SearchLocations where) =>
        Existing(ToolCandidates(package, where))
            .Select(path => new InstalledEntry(package.Name, VersionOf(path), FromExe: true));

    private static IEnumerable<string> ToolCandidates(Package package, SearchLocations where) =>
        where.Roots.SelectMany(root => package.ExePaths.Select(relative => Path.Combine(root, relative)))
            .Concat(where.PathFolders.Select(folder => Path.Combine(folder, package.ExeName)));

    /// <summary>Any Python 3.x counts; the WindowsApps python.exe is only a Store stub.</summary>
    private IEnumerable<InstalledEntry> FindPython(SearchLocations where) =>
        Existing(PythonCandidates(where))
            .Select(path => files.ProductVersion(path) ?? "")
            .Where(version => Regex.IsMatch(version, @"^3\.\d+"))
            .Select(version => new InstalledEntry("Python " + version, version, FromExe: true));

    private IEnumerable<string> PythonCandidates(SearchLocations where) =>
        where.Roots.SelectMany(PythonFolders).Select(folder => Path.Combine(folder, "python.exe"))
            .Concat(registry.PythonExePaths())
            .Concat(where.PathFolders.Where(f => !IsWindowsApps(f)).Select(f => Path.Combine(f, "python.exe")));

    private IEnumerable<string> PythonFolders(string root) =>
        files.Directories(root, "Python3*").Concat(files.Directories(Path.Combine(root, @"Programs\Python"), "Python3*"));

    private IEnumerable<string> Existing(IEnumerable<string> paths) =>
        paths.Distinct(StringComparer.OrdinalIgnoreCase).Where(files.FileExists);

    private string VersionOf(string path) => files.ProductVersion(path) is { Length: > 0 } v ? v : Strings.ExeVersionUnknown;

    private static bool IsWindowsApps(string folder) =>
        folder.Split('\\', '/').Contains("WindowsApps", StringComparer.OrdinalIgnoreCase);
}
