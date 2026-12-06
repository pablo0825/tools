using System.Text.RegularExpressions;

namespace NetworkToolbox.Core.Models;

/// <summary>Strict dotted IPv4 (no leading zeros, no spaces) and its 32-bit number.</summary>
public static class IPv4
{
    private static readonly Regex Shape = new(@"\A[0-9]{1,3}(\.[0-9]{1,3}){3}\z");

    public static bool IsValid(string? text) =>
        text is not null && Shape.IsMatch(text) && text.Split('.').All(IsOctet);

    public static uint ToNumber(string text)
    {
        if (!IsValid(text)) throw new FormatException(Strings.InvalidIp(text));
        return text.Split('.').Aggregate(0u, (n, part) => n * 256 + uint.Parse(part));
    }

    public static string FromNumber(uint n) => $"{n >> 24}.{(n >> 16) & 255}.{(n >> 8) & 255}.{n & 255}";

    private static bool IsOctet(string part) => int.Parse(part) <= 255 && !(part.Length > 1 && part[0] == '0');
}
