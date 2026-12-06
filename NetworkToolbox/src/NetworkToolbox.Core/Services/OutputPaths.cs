namespace NetworkToolbox.Core.Services;

public static class OutputPaths
{
    /// <summary>prefix_yyyyMMdd_HHmmss_fff_xxxxxx.ext — the random suffix prevents collisions.</summary>
    public static string New(string folder, string prefix, string extension)
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        var suffix = Guid.NewGuid().ToString("N")[..6];
        return Path.Combine(folder, $"{prefix}_{stamp}_{suffix}.{extension}");
    }
}
