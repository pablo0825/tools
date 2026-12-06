using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

public interface IWingetService
{
    string LogPath { get; }

    bool IsAvailable();

    /// <summary>Latest version per package id, all queried in parallel.</summary>
    Task<IReadOnlyDictionary<string, VersionResult>> GetLatestVersionsAsync(IReadOnlyList<string> ids, CancellationToken cancel);

    /// <summary>Runs winget with the given arguments and returns its exit code.</summary>
    Task<int> RunAsync(IReadOnlyList<string> args);
}
