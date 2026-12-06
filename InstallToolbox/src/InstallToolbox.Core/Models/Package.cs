namespace InstallToolbox.Core.Models;

/// <summary>One installable application.</summary>
/// <param name="Match">Regex for the uninstall-registry DisplayName.</param>
/// <param name="ExePaths">Exe paths relative to Program Files / LocalAppData.</param>
/// <param name="ExeName">Exe name looked up on PATH; empty = no exe detection.</param>
/// <param name="RequireExe">Installed only when the exe is found (registry alone does not count).</param>
/// <param name="Override">Installer arguments for winget --override; empty = winget default.</param>
public sealed record Package(
    string Id,
    string Name,
    string Match,
    IReadOnlyList<string> ExePaths,
    string ExeName = "",
    bool RequireExe = false,
    string Override = "")
{
    public bool IsPython => Id.StartsWith("Python.Python.", StringComparison.Ordinal);
}
