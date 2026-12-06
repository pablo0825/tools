using System.Windows;
using InstallToolbox.Core.ViewModels;

namespace InstallToolbox;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
        ContentRendered += async (_, _) => await _viewModel.InitializeAsync();
    }
}
