namespace InstallToolbox.Core.Models;

/// <summary>Latest version found by winget, or why it could not be found.</summary>
public sealed record VersionResult(string? Version, string Error = "", bool TimedOut = false);
