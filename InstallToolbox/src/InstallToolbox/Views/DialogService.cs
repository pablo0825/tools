using System.Windows;
using InstallToolbox.Core;
using InstallToolbox.Core.ViewModels;

namespace InstallToolbox.Views;

public sealed class DialogService : IDialogService
{
    public bool Confirm(string message) =>
        MessageBox.Show(Owner, message, Strings.AppTitle, MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;

    public void Inform(string message) =>
        MessageBox.Show(Owner, message, Strings.AppTitle, MessageBoxButton.OK, MessageBoxImage.Information);

    private static Window Owner => Application.Current.MainWindow;
}
