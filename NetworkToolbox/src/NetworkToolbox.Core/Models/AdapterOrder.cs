namespace NetworkToolbox.Core.Models;

public static class AdapterOrder
{
    /// <summary>
    /// Main adapter first, then connected, then by name. Hides virtual/disconnected unless showAll,
    /// but never hides the main adapter (up with a gateway).
    /// </summary>
    public static List<AdapterInfo> ForDisplay(IEnumerable<AdapterInfo> adapters, bool showAll) =>
        adapters.Where(a => showAll || a.IsMain || (a.IsUp && !a.IsVirtual))
            .OrderByDescending(a => a.IsMain)
            .ThenByDescending(a => a.IsUp)
            .ThenBy(a => a.Name, StringComparer.CurrentCulture)
            .ToList();
}
