using System.Diagnostics;

namespace NetworkToolbox.Core.Services;

/// <summary>One dumpcap segment plus its TShark preview. Stop = Ctrl+C, then Ctrl+Break, then kill (reported as failure).</summary>
internal sealed class DumpcapSession : ICaptureSession
{
    private readonly Process _process;
    private readonly TsharkPreview _preview;
    private readonly Task<string> _stderr;
    private readonly TaskCompletionSource _stop = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public DumpcapSession(string dumpcap, string tshark, CaptureRequest request)
    {
        ConsoleControl.RestoreCtrlC();
        var info = new ProcessStartInfo(dumpcap)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        CaptureArgs.Dumpcap(request).ForEach(info.ArgumentList.Add);
        _process = Process.Start(info)!;
        _stderr = _process.StandardError.ReadToEndAsync();
        _ = _process.StandardOutput.ReadToEndAsync();
        _preview = new TsharkPreview(tshark, request.OutputPath);
        Completion = RunAsync(request.OutputPath);
    }

    public Task<CaptureResult> Completion { get; }

    public void RequestStop() => _stop.TrySetResult();

    public PreviewSnapshot Preview() => _preview.Snapshot();

    public void Dispose()
    {
        _preview.Dispose();
        _process.Dispose();
    }

    /// <summary>Runs off the UI thread (ConfigureAwait(false)): stopping and draining the preview may block for seconds.</summary>
    private async Task<CaptureResult> RunAsync(string output)
    {
        var exited = _process.WaitForExitAsync();
        var stopRequested = await Task.WhenAny(exited, _stop.Task).ConfigureAwait(false) != exited;
        var forced = stopRequested && await StopAsync(exited).ConfigureAwait(false);
        _preview.Finish();
        var stderr = await _stderr.ConfigureAwait(false);
        await File.WriteAllTextAsync(output + ".log", stderr).ConfigureAwait(false);
        return Result(output, stderr, forced);
    }

    /// <summary>True when the process had to be killed (file may be incomplete).</summary>
    private async Task<bool> StopAsync(Task exited)
    {
        if (ConsoleControl.Send(_process.Id, ConsoleControl.CtrlC) && await ExitsWithin(exited, 5).ConfigureAwait(false)) return false;
        if (ConsoleControl.Send(_process.Id, ConsoleControl.CtrlBreak) && await ExitsWithin(exited, 7).ConfigureAwait(false)) return false;
        _process.Kill();
        await exited.ConfigureAwait(false);
        return true;
    }

    private static async Task<bool> ExitsWithin(Task exited, int seconds) =>
        await Task.WhenAny(exited, Task.Delay(TimeSpan.FromSeconds(seconds))).ConfigureAwait(false) == exited;

    private CaptureResult Result(string output, string stderr, bool forced)
    {
        if (forced) return new CaptureResult(false, null, Strings.CaptureForced);
        if (_process.ExitCode != 0) return new CaptureResult(false, null, Strings.DumpcapExit(_process.ExitCode, LastLine(stderr)));
        if (!File.Exists(output)) return new CaptureResult(false, null, Strings.CaptureNoFile);
        return new CaptureResult(true, CaptureArgs.PacketCount(stderr) ?? _preview.Snapshot().Count);
    }

    private static string LastLine(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault() ?? "";
}
