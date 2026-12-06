using System.Net.NetworkInformation;

namespace NetworkToolbox.Core.Models;

/// <summary>Log line texts for 連線測試 (wording lives in Strings).</summary>
public static class ConnectionText
{
    public static string Stamp(DateTime time, string text) => $"[{time:HH:mm:ss}] {text}";

    public static string Ping(PingOutcome o) => o.Success
        ? Strings.PingReply(o.Address ?? "", o.RoundtripMs, o.Ttl)
        : Status(o.Status);

    public static string Hop(int ttl, PingOutcome o) => o.Address is null
        ? $"{ttl}  *  {Status(o.Status)}"
        : $"{ttl}  {o.Address}  {o.RoundtripMs} ms  {Status(o.Status)}";

    public static string Tcp(int port, TcpOutcome o) => o.Result switch
    {
        TcpResult.Connected => Strings.TcpConnected(port, o.ElapsedMs),
        TcpResult.TimedOut => Strings.TcpTimedOut(port),
        _ => Strings.TcpFailed(port, o.Error),
    };

    public static string Status(IPStatus status) => status switch
    {
        IPStatus.Success => Strings.PingReached,
        IPStatus.TimedOut => Strings.PingTimedOut,
        IPStatus.TtlExpired => Strings.PingTtlExpired,
        IPStatus.DestinationHostUnreachable => Strings.HostUnreachable,
        IPStatus.DestinationNetworkUnreachable => Strings.NetworkUnreachable,
        _ => status.ToString(),
    };
}
