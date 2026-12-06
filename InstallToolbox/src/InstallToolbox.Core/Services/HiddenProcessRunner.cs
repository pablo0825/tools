using System.Diagnostics;
using System.Text;
using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

public sealed class HiddenProcessRunner : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(string file, IReadOnlyList<string> args, CancellationToken cancel)
    {
        using var process = Process.Start(StartInfo(file, args)) ?? throw new InvalidOperationException(file);
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try { await process.WaitForExitAsync(cancel); }
        catch (OperationCanceledException) { Kill(process); throw; }
        return new ProcessResult(process.ExitCode, await output + await error);
    }

    private static ProcessStartInfo StartInfo(string file, IReadOnlyList<string> args)
    {
        var info = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        return info;
    }

    private static void Kill(Process process)
    {
        try { process.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { } // already exited
    }
}
