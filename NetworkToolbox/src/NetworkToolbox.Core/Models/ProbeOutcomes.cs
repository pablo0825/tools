using System.Net.NetworkInformation;

namespace NetworkToolbox.Core.Models;

/// <summary>One ICMP echo. Address is null when nobody answered.</summary>
public sealed record PingOutcome(IPStatus Status, string? Address, long RoundtripMs, int? Ttl)
{
    public bool Success => Status == IPStatus.Success;
}

public enum TcpResult
{
    Connected,
    TimedOut,
    Failed,
}

public sealed record TcpOutcome(TcpResult Result, long ElapsedMs, string Error = "");
