namespace NetworkToolbox.Core.Models;

/// <summary>One scanned address. Name/MAC/Vendor are only what the scanner reported (never invented).</summary>
public sealed record ScanRow(string Ip, bool Online, string Name = "", string Mac = "", string Vendor = "")
{
    public string StatusText => Online ? Strings.Online : Strings.NoReply;
}
