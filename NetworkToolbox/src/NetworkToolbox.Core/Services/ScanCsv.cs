using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

public static class ScanCsv
{
    public static string Format(IEnumerable<ScanRow> rows)
    {
        var header = Line(Strings.ColIp, Strings.ColStatus, Strings.ColName, Strings.ColMac, Strings.ColVendor);
        return string.Concat(rows.Select(r => Line(r.Ip, r.StatusText, r.Name, r.Mac, r.Vendor)).Prepend(header));
    }

    private static string Line(params string[] fields) => string.Join(',', fields.Select(Quote)) + "\r\n";

    private static string Quote(string field) =>
        field.IndexOfAny([',', '"', '\r', '\n']) < 0 ? field : "\"" + field.Replace("\"", "\"\"") + "\"";
}
