namespace InstallToolbox.Core.Services;

/// <summary>The few file-system reads detection needs (fake in tests).</summary>
public interface IFileSystem
{
    bool FileExists(string path);

    string? ProductVersion(string path);

    /// <summary>Sub-directories of <paramref name="parent"/> matching a wildcard; empty when it does not exist.</summary>
    IEnumerable<string> Directories(string parent, string pattern);
}
