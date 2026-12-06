using System.Text;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

/// <summary>Text saved by 本機網路 → 儲存 TXT: adapter table, then the full ipconfig /all.</summary>
public static class LocalNetReport
{
    public static string Format(IEnumerable<AdapterInfo> adapters, string ipconfig, DateTime time)
    {
        var text = new StringBuilder();
        text.AppendLine($"{Strings.NavLocalNet}  {time:yyyy-MM-dd HH:mm:ss}").AppendLine();
        text.AppendLine(string.Join('\t', Strings.ColAdapter, "IPv4", Strings.ColMask, Strings.ColGateway, Strings.ColStatus));
        foreach (var a in adapters)
            text.AppendLine(string.Join('\t', a.Name, a.Ipv4Text, a.MaskText, a.GatewayText, a.StatusText));
        text.AppendLine().AppendLine("ipconfig /all").AppendLine(ipconfig);
        return text.ToString();
    }
}
