using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>winget command lines (proven in v0.3.9).</summary>
public static class WingetArgs
{
    public static string[] ShowVersions(string id) =>
        ["show", "--id", id, "--exact", "--source", "winget", "--versions", "--disable-interactivity", "--accept-source-agreements"];

    public static string[] Install(Package package, string version)
    {
        string[] args = ["install", "--id", package.Id, "--exact", "--version", version, "--source", "winget", "--silent",
            "--accept-package-agreements", "--accept-source-agreements", "--disable-interactivity"];
        return package.Override.Length > 0 ? [.. args, "--override", package.Override] : args;
    }

    public static string[] Uninstall(string id) =>
        ["uninstall", "--id", id, "--exact", "--source", "winget", "--silent", "--accept-source-agreements", "--disable-interactivity"];

    /// <summary>Npcap free edition shows its own installer window.</summary>
    public static string[] InstallInteractive(string id) =>
        ["install", "--id", id, "--exact", "--source", "winget", "--interactive", "--accept-package-agreements", "--accept-source-agreements"];
}
