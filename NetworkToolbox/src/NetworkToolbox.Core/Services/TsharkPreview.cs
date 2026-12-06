using System.Diagnostics;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

/// <summary>
/// Feeds the growing capture file to TShark on stdin and keeps the last 500 decoded rows.
/// Never opens a second capture. Preview failures never stop the raw capture.
/// </summary>
internal sealed class TsharkPreview : IDisposable
{
    private const int Keep = 500;
    private readonly Process _process;
    private readonly Queue<PacketRow> _rows = new();
    private readonly Lock _gate = new();
    private readonly Task _pump, _read;
    private readonly Task<string> _errors;
    private volatile bool _finished;
    private long _count;
    private string _error = "";

    public TsharkPreview(string tshark, string file)
    {
        var info = new ProcessStartInfo(tshark)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        CaptureArgs.TsharkPreview().ForEach(info.ArgumentList.Add);
        _process = Process.Start(info)!;
        _errors = _process.StandardError.ReadToEndAsync();
        _read = Task.Run(ReadAsync);
        _pump = Task.Run(() => PumpAsync(file));
    }

    public PreviewSnapshot Snapshot()
    {
        lock (_gate) return new PreviewSnapshot(_error.Length > 0 ? null : _count, _rows.ToList(), _error);
    }

    /// <summary>Drain what is left of the file, then let TShark exit.</summary>
    public void Finish()
    {
        _finished = true;
        if (!_pump.Wait(3000)) Kill();
        if (!_process.WaitForExit(3000)) Kill();
        _read.Wait(1000);
        if (_process.HasExited && _process.ExitCode != 0 && _errors.IsCompleted) SetError(_errors.Result.Trim());
    }

    public void Dispose()
    {
        if (!_finished) Finish();
        _process.Dispose();
    }

    private async Task ReadAsync()
    {
        try
        {
            while (await _process.StandardOutput.ReadLineAsync().ConfigureAwait(false) is { } line)
                if (PacketRow.Parse(line) is { } row) Add(row);
        }
        catch (Exception ex) { SetError(ex.Message); }
    }

    private async Task PumpAsync(string file)
    {
        try
        {
            while (!File.Exists(file)) { if (_finished) return; await Task.Delay(100); }
            await using var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            await CopyGrowingAsync(input, _process.StandardInput.BaseStream);
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally { try { _process.StandardInput.Close(); } catch (IOException) { } }
    }

    private async Task CopyGrowingAsync(Stream input, Stream output)
    {
        var buffer = new byte[65536];
        while (true)
        {
            var n = await input.ReadAsync(buffer);
            if (n > 0) { await output.WriteAsync(buffer.AsMemory(0, n)); await output.FlushAsync(); }
            else if (_finished) return;
            else await Task.Delay(100);
        }
    }

    private void Add(PacketRow row)
    {
        lock (_gate)
        {
            _rows.Enqueue(row);
            _count++;
            while (_rows.Count > Keep) _rows.Dequeue();
        }
    }

    private void SetError(string message)
    {
        lock (_gate) if (_error.Length == 0 && message.Length > 0) _error = message;
    }

    private void Kill()
    {
        try { _process.Kill(); } catch (InvalidOperationException) { }
    }
}
