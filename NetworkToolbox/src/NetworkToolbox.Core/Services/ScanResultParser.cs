using System.Text.RegularExpressions;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

/// <summary>
/// Port of v0.3.9 ScanCore.ps1 Convert-ScanText. Reads the Advanced IP Scanner result file:
/// a "Status | ... | MAC address" table when present, otherwise loose delimited lines.
/// Only alive/online is 在線; anything else is 無回應. Nothing is invented.
/// </summary>
public static partial class ScanResultParser
{
    private static readonly string[] InfoKeys = ["Type", "Operating system", "NetBIOS group", "User"];

    public static List<ScanRow> Parse(string text, ScanRange range)
    {
        var seen = new Dictionary<uint, ScanRow>();
        string[]? header = null;
        foreach (var line in Regex.Split(text.TrimStart('﻿'), @"\r?\n"))
        {
            if (IsHeader(line)) header = SplitColumns(line);
            else if ((header is null ? ParseLoose(line) : ParseTableRow(header, line)) is { } row && InRange(row, range))
                seen[IPv4.ToNumber(row.Ip)] = row;
        }
        return seen.OrderBy(p => p.Key).Select(p => p.Value).ToList();
    }

    private static bool IsHeader(string line) => HeaderStart().IsMatch(line) && MacHeader().IsMatch(line);

    private static string[] SplitColumns(string line) => line.Split('|').Select(c => c.Trim()).ToArray();

    private static bool InRange(ScanRow row, ScanRange range) => range.Contains(IPv4.ToNumber(row.Ip));

    /// <summary>Table row: empty columns are kept so a missing name never shifts the vendor.</summary>
    private static ScanRow? ParseTableRow(string[] header, string line)
    {
        var values = SplitColumns(line);
        if (values.Length != header.Length) return null;
        var record = header.Zip(values).GroupBy(p => p.First).ToDictionary(g => g.Key, g => g.First().Second);
        var ip = record.GetValueOrDefault("IP", "");
        if (!IPv4.IsValid(ip)) return null;
        var name = record.GetValueOrDefault("Name", "");
        if (name.Length == 0) name = record.GetValueOrDefault("NetBIOS name", "");
        return new ScanRow(ip, IsOnline(record.GetValueOrDefault("Status", "")), name,
            NormalizeMac(record.GetValueOrDefault("MAC address", "")), TableInfo(record));
    }

    private static string TableInfo(Dictionary<string, string> record)
    {
        var info = new List<string>();
        if (record.GetValueOrDefault("Manufacturer", "").Length > 0) info.Add(record["Manufacturer"]);
        info.AddRange(InfoKeys.Where(k => record.GetValueOrDefault(k, "").Length > 0).Select(k => $"{k}: {record[k]}"));
        return string.Join(" | ", info);
    }

    /// <summary>Loose line: first IPv4, a state word, a MAC; the rest is name then info.</summary>
    private static ScanRow? ParseLoose(string line)
    {
        var ip = LooseIp().Match(line);
        if (!ip.Success || !IPv4.IsValid(ip.Value)) return null;
        var fields = LooseSplit().Split(line).Select(f => f.Trim().Trim('"')).Where(f => f.Length > 0).ToList();
        var state = fields.FirstOrDefault(f => StateWord().IsMatch(f)) ?? "";
        var mac = LooseMac().Match(line);
        var rest = fields.Where(f => f != ip.Value && !StateWord().IsMatch(f) && !WholeMac().IsMatch(f)).ToList();
        var name = rest.Count > 0 && !rest[0].Any(char.IsWhiteSpace) ? rest[0] : "";
        var info = string.Join(" | ", name.Length > 0 ? rest.Skip(1) : rest);
        return new ScanRow(ip.Value, IsOnline(state), name, mac.Success ? NormalizeMac(mac.Value) : "", info);
    }

    private static bool IsOnline(string status) => OnlineWord().IsMatch(status);

    private static string NormalizeMac(string mac)
    {
        var normalized = mac.ToUpperInvariant().Replace(':', '-');
        return normalized == "00-00-00-00-00-00" ? "" : normalized;
    }

    [GeneratedRegex(@"^\s*Status\s*\|", RegexOptions.IgnoreCase)]
    private static partial Regex HeaderStart();

    [GeneratedRegex(@"\bMAC address\b", RegexOptions.IgnoreCase)]
    private static partial Regex MacHeader();

    [GeneratedRegex(@"(?<![0-9.])[0-9]{1,3}(?:\.[0-9]{1,3}){3}(?![0-9.])")]
    private static partial Regex LooseIp();

    [GeneratedRegex(@"\t|\||;|\s{2,}")]
    private static partial Regex LooseSplit();

    [GeneratedRegex(@"^(alive|online|dead|offline|unknown|在線|在线|離線|离线|未知)$", RegexOptions.IgnoreCase)]
    private static partial Regex StateWord();

    [GeneratedRegex(@"^(alive|online|在線|在线)$", RegexOptions.IgnoreCase)]
    private static partial Regex OnlineWord();

    [GeneratedRegex(@"(?<![0-9a-f])[0-9a-f]{2}(?:[:-][0-9a-f]{2}){5}(?![0-9a-f])", RegexOptions.IgnoreCase)]
    private static partial Regex LooseMac();

    [GeneratedRegex(@"^[0-9a-f]{2}(?:[:-][0-9a-f]{2}){5}$", RegexOptions.IgnoreCase)]
    private static partial Regex WholeMac();
}
