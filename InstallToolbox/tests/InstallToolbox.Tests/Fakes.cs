using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;
using InstallToolbox.Core.ViewModels;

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

internal sealed class FakeRunner : IProcessRunner
{
    private int _running;
    private int _calls;

    public TimeSpan Delay { get; set; } = TimeSpan.Zero;
    public Func<int, ProcessResult> Reply { get; set; } = _ => new ProcessResult(0, "1.0.0");
    public int Calls => _calls;
    public int MaxConcurrent { get; private set; }

    public async Task<ProcessResult> RunAsync(string file, IReadOnlyList<string> args, CancellationToken cancel)
    {
        var call = Interlocked.Increment(ref _calls);
        lock (this) MaxConcurrent = Math.Max(MaxConcurrent, ++_running);
        try
        {
            await Task.Delay(Delay, cancel);
            return Reply(call);
        }
        finally { lock (this) _running--; }
    }
}

internal sealed class FakeWinget : IWingetService
{
    public bool Available { get; set; } = true;
    public Dictionary<string, VersionResult> Versions { get; } = [];
    public List<string> Commands { get; } = [];
    public Func<IReadOnlyList<string>, int> ExitCode { get; set; } = _ => 0;
    public Action<IReadOnlyList<string>>? OnRun { get; set; }
    public TaskCompletionSource? Gate { get; set; }

    public string LogPath => @"C:\temp\InstallToolbox-winget.log";

    public bool IsAvailable() => Available;

    public async Task<IReadOnlyDictionary<string, VersionResult>> GetLatestVersionsAsync(IReadOnlyList<string> ids, CancellationToken cancel)
    {
        if (Gate != null) await Gate.Task.WaitAsync(cancel);
        return ids.ToDictionary(id => id, id => Versions.GetValueOrDefault(id) ?? new VersionResult("1.0.0"));
    }

    public async Task<int> RunAsync(IReadOnlyList<string> args)
    {
        Commands.Add(string.Join(' ', args));
        if (Gate != null) await Gate.Task;
        OnRun?.Invoke(args);
        return ExitCode(args);
    }
}

internal sealed class FakeNetwork : INetworkCheck
{
    public bool Online { get; set; } = true;

    public Task<bool> IsOnlineAsync(CancellationToken cancel) => Task.FromResult(Online);
}

internal sealed class FakeDialogs : IDialogService
{
    public bool Answer { get; set; } = true;
    public List<string> Messages { get; } = [];

    public bool Confirm(string message)
    {
        Messages.Add(message);
        return Answer;
    }

    public void Inform(string message) => Messages.Add(message);
}

internal sealed class FakeUrlOpener : IUrlOpener
{
    public List<string> Opened { get; } = [];

    public void Open(string url) => Opened.Add(url);
}
