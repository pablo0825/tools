using System.Text.RegularExpressions;

namespace NetworkToolbox.Core.Models;

/// <summary>One network adapter as Windows reports it. Id = GUID, upper case, no braces.</summary>
public sealed record AdapterInfo(
    string Id, string Name, string Description,
    IReadOnlyList<string> Ipv4, IReadOnlyList<string> Masks, IReadOnlyList<string> Gateways,
    bool IsUp, bool IsVirtual)
{
    // No bare "Hyper-V": a VM guest's real NIC is "Microsoft Hyper-V Network Adapter";
    // the host's switch adapters are "Hyper-V Virtual Ethernet Adapter" and match "Virtual".
    private static readonly Regex VirtualPattern =
        new("Virtual|VMware|TAP|TUN|WSL|Loopback", RegexOptions.IgnoreCase);

    /// <summary>Main adapter = up and has a default gateway.</summary>
    public bool IsMain => IsUp && Gateways.Count > 0;
    public string Ipv4Text => Join(Ipv4);
    public string MaskText => Join(Masks);
    public string GatewayText => Join(Gateways);
    public string StatusText => IsUp ? Strings.Connected : Strings.Disconnected;

    public static bool LooksVirtual(string description, bool isLoopback) =>
        isLoopback || VirtualPattern.IsMatch(description);

    public static string NormalizeId(string id) => id.Trim('{', '}').ToUpperInvariant();

    private static string Join(IReadOnlyList<string> values) => values.Count == 0 ? "—" : string.Join(", ", values);
}
