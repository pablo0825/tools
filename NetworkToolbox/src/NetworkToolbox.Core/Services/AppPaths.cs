namespace NetworkToolbox.Core.Services;

public static class AppPaths
{
    /// <summary>%LOCALAPPDATA%\FieldToolboxes\Pending — work files and unsaved captures (shared with v0.3.9).</summary>
    public static string Pending => Directory.CreateDirectory(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FieldToolboxes", "Pending")).FullName;
}
