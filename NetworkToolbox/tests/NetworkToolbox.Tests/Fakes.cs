using System.Text;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Tests;

internal sealed class FakeDialogs : IDialogService
{
    public string? FolderToPick { get; set; }
    public bool ConfirmAnswer { get; set; } = true;
    public int PickCount { get; private set; }
    public List<string> Confirmations { get; } = [];
    public List<string> Opened { get; } = [];

    public string? PickFolder(string? initialFolder)
    {
        PickCount++;
        return FolderToPick;
    }

    public bool Confirm(string message)
    {
        Confirmations.Add(message);
        return ConfirmAnswer;
    }

    public void OpenFolder(string path) => Opened.Add(path);
}

internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateDirectory(
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ntb-" + Guid.NewGuid().ToString("N"))).FullName;

    public void Dispose() => Directory.Delete(Path, true);
}

internal sealed class FakeNetwork : INetworkInfo
{
    public List<AdapterInfo> Adapters { get; } = [];

    public IReadOnlyList<AdapterInfo> GetAdapters() => Adapters;

    public static AdapterInfo Adapter(string name, string ip = "192.168.0.10", string gateway = "", bool up = true, bool isVirtual = false) =>
        new(Guid.NewGuid().ToString().ToUpperInvariant(), name, name, [ip], ["255.255.255.0"],
            gateway.Length > 0 ? [gateway] : [], up, isVirtual);
}

internal sealed class FakeRunner : IProcessRunner
{
    public ProcessResult Result { get; set; } = new(0, "", "");
    public List<string> Calls { get; } = [];

    public Task<ProcessResult> RunAsync(string exe, IReadOnlyList<string> args, CancellationToken token, Encoding? encoding = null)
    {
        Calls.Add(Path.GetFileName(exe) + " " + string.Join(' ', args));
        return Task.FromResult(Result);
    }
}

internal sealed class FakeProbe : INetworkProbe
{
    public Func<string, int?, PingOutcome> Reply { get; set; } = (ip, _) => new(System.Net.NetworkInformation.IPStatus.Success, ip, 2, 64);
    public TcpOutcome Tcp { get; set; } = new(TcpResult.Connected, 5);
    public Action<int>? OnPing { get; set; }
    public int Pings { get; private set; }
    public List<int?> Ttls { get; } = [];

    public Task<PingOutcome> PingAsync(string ip, int timeoutMs, int? ttl, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Ttls.Add(ttl);
        OnPing?.Invoke(++Pings);
        return Task.FromResult(Reply(ip, ttl));
    }

    public Task<TcpOutcome> ConnectAsync(string ip, int port, int timeoutMs, CancellationToken token) => Task.FromResult(Tcp);
}

internal sealed class FakeScanner : IScanner
{
    public ScanOutcome Outcome { get; set; } = new([], false);
    public ScanRange? LastRange { get; private set; }

    public Task<ScanOutcome> RunAsync(ScanRange range, IProgress<int>? progress, CancellationToken token)
    {
        LastRange = range;
        return Task.FromResult(Outcome);
    }
}

internal sealed class FakeImages : IScanImageExporter
{
    public List<(int Rows, string Title)> Exports { get; } = [];

    public IReadOnlyList<string> Export(IReadOnlyList<ScanRow> rows, string folder, string title)
    {
        Exports.Add((rows.Count, title));
        return rows.Chunk(IScanImageExporter.RowsPerPage).Select((_, i) => $"page{i}.png").ToList();
    }
}

internal sealed class FakeCaptureEngine : ICaptureEngine
{
    public List<CaptureRequest> Requests { get; } = [];
    public FakeSession? Current { get; private set; }
    public string? FailWith { get; set; }

    public Task<ICaptureSession> StartAsync(CaptureRequest request)
    {
        if (FailWith is not null) throw new InvalidOperationException(FailWith);
        Requests.Add(request);
        Current = new FakeSession(request.OutputPath);
        return Task.FromResult<ICaptureSession>(Current);
    }
}

internal sealed class FakeSession(string output) : ICaptureSession
{
    private readonly TaskCompletionSource<CaptureResult> _done = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public PreviewSnapshot Snapshot { get; set; } = new(0, []);
    public bool Disposed { get; private set; }
    public Task<CaptureResult> Completion => _done.Task;

    public void RequestStop() => Finish();

    public void Finish(long? packets = 42)
    {
        File.WriteAllText(output, "pcapng");
        _done.TrySetResult(new CaptureResult(true, packets));
    }

    public void Fail(string message) => _done.TrySetResult(new CaptureResult(false, null, message));

    public PreviewSnapshot Preview() => Snapshot;

    public void Dispose() => Disposed = true;
}

internal sealed class FakeClock
{
    public DateTime Now { get; set; } = new(2026, 1, 1, 8, 0, 0);
}
