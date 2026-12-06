using System.Globalization;

namespace NetworkToolbox.Core.Models;

/// <summary>One packet in the live preview (TShark fields).</summary>
public sealed record PacketRow(string Time, string Source, string Destination, string Protocol, string Length)
{
    /// <summary>
    /// Line from <c>tshark -T fields</c>: time_epoch, ip/ipv6/arp source, ip/ipv6/arp destination,
    /// _ws.col.protocol, frame.len (tab separated). Returns null for anything else.
    /// </summary>
    public static PacketRow? Parse(string line)
    {
        var f = line.Split('\t');
        if (f.Length < 9) return null;
        return new PacketRow(LocalTime(f[0]), FirstNonEmpty(f[1], f[2], f[3]), FirstNonEmpty(f[4], f[5], f[6]), f[7], f[8]);
    }

    private static string LocalTime(string epoch) =>
        double.TryParse(epoch, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            ? DateTimeOffset.FromUnixTimeMilliseconds((long)(seconds * 1000)).ToLocalTime().ToString("HH:mm:ss.fff")
            : epoch;

    private static string FirstNonEmpty(params string[] values) => values.FirstOrDefault(v => v.Length > 0) ?? "";
}
