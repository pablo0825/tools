namespace NetworkToolbox.Core.Services;

/// <summary>Finds external tools in Program Files or on PATH (v0.3.9 Find-Tool).</summary>
public static class ToolLocator
{
    public const string ScannerConsole = "advanced_ip_scanner_console.exe";

    public static string? FindWireshark(string exe) =>
        FirstExisting(ProgramRoots().Select(r => Path.Combine(r, "Wireshark", exe)).Concat(OnPath(exe)));

    /// <summary>The console exe next to the installed GUI, else on PATH.</summary>
    public static string? FindScannerConsole()
    {
        var gui = FirstExisting(ProgramRoots().Select(r => Path.Combine(r, "Advanced IP Scanner", "advanced_ip_scanner.exe"))
            .Concat(OnPath("advanced_ip_scanner.exe")));
        var nextToGui = gui is null ? [] : new[] { Path.Combine(Path.GetDirectoryName(gui)!, ScannerConsole) };
        return FirstExisting(nextToGui.Concat(OnPath(ScannerConsole)));
    }

    public static string? FirstExisting(IEnumerable<string> candidates) => candidates.FirstOrDefault(File.Exists);

    private static IEnumerable<string> ProgramRoots() =>
        new[] { "ProgramFiles", "ProgramFiles(x86)", "ProgramW6432" }
            .Select(Environment.GetEnvironmentVariable).OfType<string>().Where(r => r.Length > 0).Distinct();

    private static IEnumerable<string> OnPath(string exe) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(dir => Path.Combine(dir.Trim('"'), exe));
}
