namespace NetworkToolbox.Core;

public static class CommandLine
{
    /// <summary>Folder after <c>--screenshots</c>, or null when the switch is absent.</summary>
    public static string? ScreenshotFolder(IReadOnlyList<string> args)
    {
        var index = args.ToList().FindIndex(a => a.Equals("--screenshots", StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Count ? args[index + 1] : null;
    }
}
