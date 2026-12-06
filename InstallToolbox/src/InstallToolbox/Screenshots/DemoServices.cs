using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;
using InstallToolbox.Core.ViewModels;

namespace InstallToolbox.Screenshots;

/// <summary>In-memory state for --screenshots: no registry, no winget, no network.</summary>
internal sealed class DemoDetection : IDetectionService
{
    private static readonly Dictionary<string, string> InstalledVersions = new()
    {
        ["WiresharkFoundation.Wireshark"] = "5.0.0",
        ["Famatech.AdvancedIPScanner"] = "2.5.4594.1",
        ["Git.Git"] = "2.56.1",
        ["OpenJS.NodeJS.LTS"] = "24.14.1",
        ["Python.Python.3.14"] = "3.12.10",
        ["Microsoft.VisualStudioCode"] = "1.135.0",
    };

    public Task<IReadOnlyDictionary<string, PackageState>> DetectAsync() =>
        Task.FromResult<IReadOnlyDictionary<string, PackageState>>(
            InstalledVersions.ToDictionary(p => p.Key, p => new PackageState(true, p.Value, p.Key)));

    public bool IsNpcapInstalled() => true;
}

internal sealed class DemoWinget : IWingetService
{
    public string LogPath => "";

    public bool IsAvailable() => true;

    public Task<IReadOnlyDictionary<string, VersionResult>> GetLatestVersionsAsync(IReadOnlyList<string> ids, CancellationToken cancel) =>
        Task.FromResult<IReadOnlyDictionary<string, VersionResult>>(ids.ToDictionary(id => id, _ => new VersionResult("9.8.5")));

    /// <summary>Never finishes, so the screenshot shows an install in progress.</summary>
    public Task<int> RunAsync(IReadOnlyList<string> args) => new TaskCompletionSource<int>().Task;
}

internal sealed class DemoNetwork : INetworkCheck
{
    public Task<bool> IsOnlineAsync(CancellationToken cancel) => Task.FromResult(true);
}

internal sealed class DemoDialogs : IDialogService
{
    public bool Confirm(string message) => false;

    public void Inform(string message) { }
}

internal static class DemoState
{
    public static MainViewModel CreateViewModel()
    {
        var (detection, winget) = (new DemoDetection(), new DemoWinget());
        var installer = new PackageInstaller(winget, detection, new DemoUrlOpener());
        return new MainViewModel(PackageCatalog.All, detection, winget, new DemoNetwork(), installer, new DemoDialogs());
    }
}

internal sealed class DemoUrlOpener : IUrlOpener
{
    public void Open(string url) { }
}
