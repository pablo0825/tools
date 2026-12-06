using System.Globalization;
using System.Text;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

public static class ScanFileReader
{
    public static List<ScanRow> Read(string path, ScanRange range) =>
        ScanResultParser.Parse(Decode(File.ReadAllBytes(path)), range);

    /// <summary>UTF-16 LE/BE by BOM, else strict UTF-8, else the system ANSI code page.</summary>
    public static string Decode(byte[] bytes)
    {
        if (bytes is [0xFF, 0xFE, ..]) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes is [0xFE, 0xFF, ..]) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { return Ansi().GetString(bytes); }
    }

    private static Encoding Ansi()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.ANSICodePage);
    }
}
