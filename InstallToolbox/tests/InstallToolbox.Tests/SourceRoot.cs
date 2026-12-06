namespace InstallToolbox.Tests;

/// <summary>Finds the tool folder (the one with InstallToolbox.slnx) from the test output folder.</summary>
internal static class SourceRoot
{
    public static readonly string ToolFolder = Find();
    public static string CoreFolder => Path.Combine(ToolFolder, "src", "InstallToolbox.Core");

    private static string Find()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "InstallToolbox.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("InstallToolbox.slnx not found");
    }
}
