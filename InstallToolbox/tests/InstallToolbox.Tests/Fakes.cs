using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

internal sealed class FakeDetection : IDetectionService
{
    public Dictionary<string, PackageState> States { get; } = [];
    public bool NpcapInstalled { get; set; } = true;
    public int DetectCalls { get; private set; }

    public void SetInstalled(string id, string version = "1.0") => States[id] = new PackageState(true, version, id);

    public Task<IReadOnlyDictionary<string, PackageState>> DetectAsync()
    {
        DetectCalls++;
        return Task.FromResult<IReadOnlyDictionary<string, PackageState>>(new Dictionary<string, PackageState>(States));
    }

    public bool IsNpcapInstalled() => NpcapInstalled;
}

internal sealed class FakeFileSystem : IFileSystem
{
    private readonly Dictionary<string, string?> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(string Parent, string Folder)> _folders = [];

    public void Add(string path, string? productVersion) => _files[path] = productVersion;

    public void AddFolder(string parent, string folder) => _folders.Add((parent, folder));

    public bool FileExists(string path) => _files.ContainsKey(path);

    public string? ProductVersion(string path) => _files[path];

    public IEnumerable<string> Directories(string parent, string pattern) =>
        _folders.Where(f => f.Parent == parent && Path.GetFileName(f.Folder).StartsWith(pattern.TrimEnd('*'), StringComparison.Ordinal))
            .Select(f => f.Folder);
}

internal sealed class FakeRegistry : IRegistryReader
{
    public List<InstalledEntry> Entries { get; } = [];
    public List<string> PythonPaths { get; } = [];
    public HashSet<string> Services { get; } = [];

    public IReadOnlyList<InstalledEntry> UninstallEntries() => Entries;

    public IReadOnlyList<string> PythonExePaths() => PythonPaths;

    public bool ServiceExists(string name) => Services.Contains(name);
}
