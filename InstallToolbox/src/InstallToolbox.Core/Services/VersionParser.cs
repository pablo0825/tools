using System.Text.RegularExpressions;

namespace InstallToolbox.Core.Services;

public static class VersionParser
{
    private static readonly Regex WholeVersion = new(@"^\d+\.\d+(?:\.\d+)*(?:[-+][A-Za-z0-9.-]+)?$");

    public static bool IsVersion(string? text) => text != null && WholeVersion.IsMatch(text);

    /// <summary>First line of `winget show --versions` that is a whole version (never a number inside a message).</summary>
    public static string? FirstVersion(string output) =>
        output.Split('\n').Select(line => line.Trim()).FirstOrDefault(IsVersion);
}
