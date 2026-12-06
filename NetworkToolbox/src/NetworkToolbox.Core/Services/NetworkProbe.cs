using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

public sealed class NetworkProbe : INetworkProbe
{
    public async Task<PingOutcome> PingAsync(string ip, int timeoutMs, int? ttl, CancellationToken token)
    {
        using var ping = new Ping();
        var options = ttl is int hops ? new PingOptions(hops, false) : null;
        var watch = Stopwatch.StartNew();
        var reply = await ping.SendPingAsync(IPAddress.Parse(ip), TimeSpan.FromMilliseconds(timeoutMs), new byte[32], options, token)
            .ConfigureAwait(false);
        var ms = reply.Status == IPStatus.Success ? reply.RoundtripTime : watch.ElapsedMilliseconds;
        return new PingOutcome(reply.Status, AddressOrNull(reply.Address), ms, reply.Options?.Ttl);
    }

    public async Task<TcpOutcome> ConnectAsync(string ip, int port, int timeoutMs, CancellationToken token)
    {
        using var client = new TcpClient();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(timeoutMs);
        var watch = Stopwatch.StartNew();
        try
        {
            await client.ConnectAsync(IPAddress.Parse(ip), port, timeout.Token).ConfigureAwait(false);
            return new TcpOutcome(TcpResult.Connected, watch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return new TcpOutcome(TcpResult.TimedOut, watch.ElapsedMilliseconds);
        }
        catch (SocketException ex)
        {
            return new TcpOutcome(TcpResult.Failed, watch.ElapsedMilliseconds, ex.Message);
        }
    }

    private static string? AddressOrNull(IPAddress? address) =>
        address is null || address.Equals(IPAddress.Any) ? null : address.ToString();
}
