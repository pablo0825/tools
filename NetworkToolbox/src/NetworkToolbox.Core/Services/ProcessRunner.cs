using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace NetworkToolbox.Core.Services;

public sealed class ProcessRunner : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(string exe, IReadOnlyList<string> args, CancellationToken token, Encoding? encoding = null)
    {
        using var process = new Process { StartInfo = StartInfo(exe, args, encoding) };
        process.Start();
        process.StandardInput.Close(); // stdin is redirected only so no std handle is inherited
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try { await process.WaitForExitAsync(token).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            throw;
        }
        return new ProcessResult(process.ExitCode, await output.ConfigureAwait(false), await error.ConfigureAwait(false));
    }

    /// <summary>Console tools such as ipconfig write in the system OEM code page (e.g. 950).</summary>
    public static Encoding OemEncoding()
    {
        if (!OperatingSystem.IsWindows()) return Encoding.UTF8;
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding((int)GetOEMCP());
    }

    private static ProcessStartInfo StartInfo(string exe, IReadOnlyList<string> args, Encoding? encoding)
    {
        var info = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = encoding, StandardErrorEncoding = encoding,
        };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        return info;
    }

    [DllImport("kernel32.dll")]
    private static extern uint GetOEMCP();
}
