using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>Appends every winget call and its output to one text file.</summary>
public sealed class WingetLog(string path)
{
    private readonly Lock _gate = new();

    public static string DefaultPath => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "InstallToolbox-winget.log");

    public string Path => path;

    public void Append(IReadOnlyList<string> args, ProcessResult? result)
    {
        var text = $"\r\n[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] > winget {string.Join(' ', args)}\r\n{Describe(result)}\r\n";
        lock (_gate)
        {
            try { File.AppendAllText(path, text); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // logging must never break an install
        }
    }

    private static string Describe(ProcessResult? result) => result == null
        ? "(canceled)"
        : $"exit code {result.ExitCode}\r\n" + string.Join("\r\n", UsefulLines(result.Output));

    // Drops spinner and progress-bar lines.
    private static IEnumerable<string> UsefulLines(string output) =>
        output.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 1 && !l.Contains('█') && !l.Contains('▒'));
}
