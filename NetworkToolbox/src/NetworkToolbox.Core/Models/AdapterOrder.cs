namespace NetworkToolbox.Core.Models;

public static class AdapterOrder
{
    /// <summary>Main adapter first, then connected, then by name. Hides virtual/disconnected unless showAll.</summary>
    public static List<AdapterInfo> ForDisplay(IEnumerable<AdapterInfo> adapters, bool showAll) =>
        adapters.Where(a => showAll || (a.IsUp && !a.IsVirtual))
            .OrderByDescending(a => a.IsMain)
            .ThenByDescending(a => a.IsUp)
            .ThenBy(a => a.Name, StringComparer.CurrentCulture)
            .ToList();
}
