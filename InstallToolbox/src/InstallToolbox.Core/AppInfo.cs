namespace InstallToolbox.Core;

public static class AppInfo
{
    public const string Name = "InstallToolbox";

    public static string Version =>
        typeof(AppInfo).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
}
