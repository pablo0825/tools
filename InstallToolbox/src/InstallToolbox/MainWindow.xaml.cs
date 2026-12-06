using System.ComponentModel;
using System.Windows;
using InstallToolbox.Core.ViewModels;

namespace InstallToolbox;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height; // SizeToContent never grows past the screen; the page scrolls instead
        DataContext = _viewModel = viewModel;
        ContentRendered += async (_, _) => await _viewModel.RefreshCommand.ExecuteAsync();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = !_viewModel.TryClose();
        base.OnClosing(e);
    }
}
