namespace InstallToolbox.Core.Services;

/// <summary>Where to look for exes: install roots (Program Files, LocalAppData) and PATH folders.</summary>
public sealed record SearchLocations(IReadOnlyList<string> Roots, IReadOnlyList<string> PathFolders)
{
    private static readonly EnvironmentVariableTarget[] PathTargets =
        [EnvironmentVariableTarget.Process, EnvironmentVariableTarget.Machine, EnvironmentVariableTarget.User];

    /// <summary>Reads machine and user PATH too, so tools installed after start are found.</summary>
    public static SearchLocations FromEnvironment() => new(
        [.. new[] { "ProgramFiles", "ProgramFiles(x86)", "LOCALAPPDATA" }.Select(Environment.GetEnvironmentVariable).OfType<string>()],
        [.. PathTargets.SelectMany(PathOf).Distinct(StringComparer.OrdinalIgnoreCase)]);

    private static string[] PathOf(EnvironmentVariableTarget target) =>
        (Environment.GetEnvironmentVariable("PATH", target) ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
