using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

public interface INetworkProbe
{
    /// <summary>One ICMP echo; ttl null = system default.</summary>
    Task<PingOutcome> PingAsync(string ip, int timeoutMs, int? ttl, CancellationToken token);

    Task<TcpOutcome> ConnectAsync(string ip, int port, int timeoutMs, CancellationToken token);
}
