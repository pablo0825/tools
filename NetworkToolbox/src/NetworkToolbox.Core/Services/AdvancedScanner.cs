using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

/// <summary>advanced_ip_scanner_console.exe /r:FIRST-LAST /f:RESULTFILE, then parse the result file.</summary>
public sealed class AdvancedScanner(IProcessRunner runner, Func<string?> findConsole, string workFolder) : IScanner
{
    public async Task<ScanOutcome> RunAsync(ScanRange range, IProgress<int>? progress, CancellationToken token)
    {
        var exe = findConsole() ?? throw new InvalidOperationException(Strings.ScannerMissing);
        var raw = OutputPaths.New(workFolder, "scanner_raw", "txt");
        var cancelled = await RunConsoleAsync(exe, range, raw, token);
        if (File.Exists(raw)) return new ScanOutcome(ScanFileReader.Read(raw, range), cancelled, raw);
        return cancelled ? new ScanOutcome([], true) : throw new InvalidOperationException(Strings.ScannerNoOutput);
    }

    /// <summary>True when stopped by the user (the process tree is killed).</summary>
    private async Task<bool> RunConsoleAsync(string exe, ScanRange range, string raw, CancellationToken token)
    {
        try
        {
            var result = await runner.RunAsync(exe, [$"/r:{range.Text}", $"/f:{raw}"], token);
            if (result.ExitCode != 0) throw new InvalidOperationException(Strings.ScannerExit(result.ExitCode));
            return false;
        }
        catch (OperationCanceledException) { return true; }
    }
}
