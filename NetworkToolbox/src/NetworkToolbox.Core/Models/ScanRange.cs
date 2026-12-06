namespace NetworkToolbox.Core.Models;

/// <summary>Inclusive IPv4 range, at most <see cref="MaxCount"/> addresses.</summary>
public sealed record ScanRange(uint First, uint Last)
{
    public const int MaxCount = 1024;

    public int Count => (int)(Last - First + 1);
    public string Text => $"{IPv4.FromNumber(First)}-{IPv4.FromNumber(Last)}";

    public static ScanRange Parse(string first, string last)
    {
        if (!IPv4.IsValid(first)) throw new ArgumentException(Strings.InvalidIp(first));
        if (!IPv4.IsValid(last)) throw new ArgumentException(Strings.InvalidIp(last));
        var range = new ScanRange(IPv4.ToNumber(first), IPv4.ToNumber(last));
        if (range.Last < range.First) throw new ArgumentException(Strings.RangeReversed);
        if (range.Last - range.First >= MaxCount) throw new ArgumentException(Strings.RangeTooLarge);
        return range;
    }

    public bool Contains(uint number) => number >= First && number <= Last;

    public IEnumerable<string> Addresses()
    {
        for (var n = First; n >= First && n <= Last; n++) yield return IPv4.FromNumber(n);
    }
}
