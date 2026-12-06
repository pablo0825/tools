using System.Text.RegularExpressions;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

public static partial class CaptureArgs
{
    /// <summary>500 MB segment cap, in dumpcap's kB units.</summary>
    public const int SegmentLimitKb = 512000;

    public static List<string> Dumpcap(CaptureRequest r)
    {
        var args = new List<string> { "-i", r.Device, "-w", r.OutputPath, "-a", $"duration:{r.Seconds}", "-a", $"filesize:{SegmentLimitKb}" };
        if (string.IsNullOrEmpty(r.TargetIp)) return args;
        if (!IPv4.IsValid(r.TargetIp)) throw new ArgumentException(Strings.InvalidCaptureTarget);
        return [.. args, "-f", $"host {r.TargetIp}"];
    }

    /// <summary>Read the growing capture from stdin; protocol field is lowercase _ws.col.protocol (Wireshark ≥ 4.2).</summary>
    public static List<string> TsharkPreview() =>
    [
        "-l", "-n", "-r", "-", "-T", "fields", "-E", "occurrence=f",
        "-e", "frame.time_epoch", "-e", "ip.src", "-e", "ipv6.src", "-e", "arp.src.proto_ipv4",
        "-e", "ip.dst", "-e", "ipv6.dst", "-e", "arp.dst.proto_ipv4", "-e", "_ws.col.protocol", "-e", "frame.len",
    ];

    /// <summary>"Packets captured: N" (or "Packets: N") from dumpcap stderr; null when absent.</summary>
    public static long? PacketCount(string dumpcapStderr) =>
        PacketsLine().Match(dumpcapStderr) is { Success: true } m ? long.Parse(m.Groups[1].Value) : null;

    [GeneratedRegex(@"Packets(?: captured)?\s*:\s*(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex PacketsLine();
}
