using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;
using NetworkToolbox.Core;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Services;

public sealed class DialogService : IDialogService
{
    public string? PickFolder(string? initialFolder)
    {
        var dialog = new OpenFolderDialog { Title = Strings.PickFolderTitle, InitialDirectory = initialFolder ?? "" };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public bool Confirm(string message) =>
        MessageBox.Show(message, Strings.AppTitle, MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;

    public void OpenFolder(string path) =>
        Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { path }, UseShellExecute = false });
}
