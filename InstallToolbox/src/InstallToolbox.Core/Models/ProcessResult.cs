namespace InstallToolbox.Core.Models;

/// <summary>Exit code and combined stdout + stderr of a finished process.</summary>
public sealed record ProcessResult(int ExitCode, string Output);
