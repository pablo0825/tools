using System.Diagnostics;

namespace InstallToolbox.Core.Services;

public sealed class FileSystem : IFileSystem
{
    public bool FileExists(string path) => File.Exists(path);

    public string? ProductVersion(string path) => FileVersionInfo.GetVersionInfo(path).ProductVersion?.Trim();

    public IEnumerable<string> Directories(string parent, string pattern) =>
        Directory.Exists(parent) ? Directory.GetDirectories(parent, pattern) : [];
}
