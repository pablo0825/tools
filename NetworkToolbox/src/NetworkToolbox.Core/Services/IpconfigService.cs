namespace NetworkToolbox.Core.Services;

public sealed class IpconfigService(IProcessRunner runner)
{
    public async Task<string> ReadAllAsync(CancellationToken token)
    {
        var exe = Path.Combine(Environment.SystemDirectory, "ipconfig.exe");
        var result = await runner.RunAsync(exe, ["/all"], token, ProcessRunner.OemEncoding());
        if (result.ExitCode != 0) throw new InvalidOperationException(Strings.IpconfigFailed);
        return result.Output;
    }
}
