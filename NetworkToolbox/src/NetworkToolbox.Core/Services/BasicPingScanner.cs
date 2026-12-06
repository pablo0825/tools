using System.Collections.Concurrent;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

/// <summary>Plain ICMP sweep: at most 64 pings in flight, 800 ms timeout. No name/MAC/vendor.</summary>
public sealed class BasicPingScanner(INetworkProbe probe) : IScanner
{
    public const int MaxInFlight = 64;
    public const int TimeoutMs = 800;

    public async Task<ScanOutcome> RunAsync(ScanRange range, IProgress<int>? progress, CancellationToken token)
    {
        var rows = new ConcurrentBag<ScanRow>();
        using var gate = new SemaphoreSlim(MaxInFlight);
        await Task.WhenAll(range.Addresses().Select(ip => PingOneAsync(ip, gate, rows, progress, token)));
        var sorted = rows.OrderBy(r => IPv4.ToNumber(r.Ip)).ToList();
        return new ScanOutcome(sorted, token.IsCancellationRequested);
    }

    /// <summary>Addresses not yet started when the user stops are skipped; started ones finish.</summary>
    private async Task PingOneAsync(string ip, SemaphoreSlim gate, ConcurrentBag<ScanRow> rows, IProgress<int>? progress, CancellationToken token)
    {
        try { await gate.WaitAsync(token).ConfigureAwait(false); }
        catch (OperationCanceledException) { return; }
        try
        {
            var outcome = await probe.PingAsync(ip, TimeoutMs, null, CancellationToken.None).ConfigureAwait(false);
            rows.Add(new ScanRow(ip, outcome.Success));
            progress?.Report(rows.Count);
        }
        catch (Exception) { rows.Add(new ScanRow(ip, false)); }
        finally { gate.Release(); }
    }
}
