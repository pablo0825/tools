namespace InstallToolbox.Core.Services;

/// <summary>Finds winget.exe on PATH or in the WindowsApps alias folder.</summary>
public sealed class WingetLocator(IFileSystem files, Func<SearchLocations> locations)
{
    public string? Find() => Candidates().FirstOrDefault(files.FileExists);

    private IEnumerable<string> Candidates()
    {
        var aliases = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps");
        return locations().PathFolders.Append(aliases).Select(folder => Path.Combine(folder, "winget.exe"));
    }
}
