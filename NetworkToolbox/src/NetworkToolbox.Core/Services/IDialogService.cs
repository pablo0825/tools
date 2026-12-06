namespace NetworkToolbox.Core.Services;

/// <summary>User dialogs and shell actions; implemented by the WPF app, faked in tests.</summary>
public interface IDialogService
{
    string? PickFolder(string? initialFolder);

    bool Confirm(string message);

    void OpenFolder(string path);
}
