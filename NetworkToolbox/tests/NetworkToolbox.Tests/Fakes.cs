using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Tests;

internal sealed class FakeDialogs : IDialogService
{
    public string? FolderToPick { get; set; }
    public bool ConfirmAnswer { get; set; } = true;
    public int PickCount { get; private set; }
    public List<string> Confirmations { get; } = [];
    public List<string> Opened { get; } = [];

    public string? PickFolder(string? initialFolder)
    {
        PickCount++;
        return FolderToPick;
    }

    public bool Confirm(string message)
    {
        Confirmations.Add(message);
        return ConfirmAnswer;
    }

    public void OpenFolder(string path) => Opened.Add(path);
}

internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateDirectory(
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ntb-" + Guid.NewGuid().ToString("N"))).FullName;

    public void Dispose() => Directory.Delete(Path, true);
}
