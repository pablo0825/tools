namespace NetworkToolbox.Core;

public static class AppInfo
{
    public const string Name = "NetworkToolbox";

    public static string Version =>
        typeof(AppInfo).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
}
