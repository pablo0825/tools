using System.ComponentModel;
using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>Runs winget hidden and logged; version check with an overall deadline and one retry.</summary>
public sealed class WingetService(IProcessRunner runner, Func<string?> findWinget, WingetLog log) : IWingetService
{
    public TimeSpan Deadline { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan RetryDeadline { get; init; } = TimeSpan.FromSeconds(20);

    public string LogPath => log.Path;

    public bool IsAvailable() => findWinget() != null;

    public async Task<IReadOnlyDictionary<string, VersionResult>> GetLatestVersionsAsync(IReadOnlyList<string> ids, CancellationToken cancel)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        deadline.CancelAfter(Deadline);
        var results = await Task.WhenAll(ids.Select(id => QueryWithRetryAsync(id, deadline.Token, cancel)));
        return ids.Zip(results).ToDictionary(p => p.First, p => p.Second);
    }

    public async Task<int> RunAsync(IReadOnlyList<string> args) => (await RunLoggedAsync(args, CancellationToken.None)).ExitCode;

    // Parallel queries sometimes fail while winget updates its source index: retry once.
    // A timeout is not retried, so a slow network does not double the wait.
    private async Task<VersionResult> QueryWithRetryAsync(string id, CancellationToken deadline, CancellationToken cancel)
    {
        var first = await QueryAsync(id, deadline, cancel);
        if (first.Version != null || first.TimedOut) return first;
        using var retry = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        retry.CancelAfter(RetryDeadline);
        return await QueryAsync(id, retry.Token, cancel);
    }

    private async Task<VersionResult> QueryAsync(string id, CancellationToken deadline, CancellationToken cancel)
    {
        try { return ToVersion(await RunLoggedAsync(WingetArgs.ShowVersions(id), deadline)); }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            return new VersionResult(null, Strings.VersionTimeout, TimedOut: true);
        }
    }

    private static VersionResult ToVersion(ProcessResult result)
    {
        if (result.ExitCode != 0) return new VersionResult(null, ErrorText(result));
        var version = VersionParser.FirstVersion(result.Output);
        return version != null ? new VersionResult(version) : new VersionResult(null, Strings.VersionUnrecognized);
    }

    private static string ErrorText(ProcessResult result) =>
        result.Output.Trim() is { Length: > 0 } output ? output : Strings.WingetExitCode(result.ExitCode);

    private async Task<ProcessResult> RunLoggedAsync(IReadOnlyList<string> args, CancellationToken cancel)
    {
        var file = findWinget() ?? throw new InvalidOperationException(Strings.WingetMissing);
        try
        {
            var result = await StartAsync(file, args, cancel);
            log.Append(args, result);
            return result;
        }
        catch (OperationCanceledException) { log.Append(args, null); throw; }
    }

    private async Task<ProcessResult> StartAsync(string file, IReadOnlyList<string> args, CancellationToken cancel)
    {
        try { return await runner.RunAsync(file, args, cancel); }
        catch (Win32Exception e) { return new ProcessResult(-1, e.Message); }
    }
}
