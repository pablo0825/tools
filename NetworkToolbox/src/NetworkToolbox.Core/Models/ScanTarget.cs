using System.Numerics;

namespace NetworkToolbox.Core.Models;

/// <summary>An adapter offered in IP 掃描 with the range its subnet fills in.</summary>
public sealed record ScanTarget(string Label, string First, string Last)
{
    /// <summary>Subnet of the adapter's first IPv4 (v0.3.9 Get-LocalScanRange); subnets over 1024 fall back to /24.</summary>
    public static ScanTarget? FromAdapter(AdapterInfo adapter)
    {
        if (adapter.Ipv4.Count == 0 || adapter.Masks.Count == 0) return null;
        if (!IPv4.IsValid(adapter.Ipv4[0]) || !IPv4.IsValid(adapter.Masks[0])) return null;
        var ip = IPv4.ToNumber(adapter.Ipv4[0]);
        var mask = IPv4.ToNumber(adapter.Masks[0]);
        var prefix = BitOperations.PopCount(mask);
        if (prefix != BitOperations.LeadingZeroCount(~mask)) return null;
        var size = prefix == 0 ? 1UL << 32 : 1UL << (32 - prefix);
        var note = size > ScanRange.MaxCount ? Strings.Only24Note : "";
        if (note.Length > 0) size = 256;
        return Build(adapter, ip, prefix, size, note);
    }

    private static ScanTarget Build(AdapterInfo adapter, uint ip, int prefix, ulong size, string note)
    {
        var start = ip - (uint)(ip % size);
        var end = (uint)(start + size - 1);
        if (size > 2) (start, end) = (start + 1, end - 1);
        var label = $"{adapter.Name}　{adapter.Ipv4[0]}/{prefix}{note}";
        return new ScanTarget(label, IPv4.FromNumber(start), IPv4.FromNumber(end));
    }

    public override string ToString() => Label;
}
