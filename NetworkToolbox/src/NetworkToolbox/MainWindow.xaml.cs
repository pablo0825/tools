using System.Windows;
using NetworkToolbox.Core.ViewModels;

namespace NetworkToolbox;

public partial class MainWindow : Window
{
    private readonly MainViewModel _main;

    public MainWindow(MainViewModel main)
    {
        InitializeComponent();
        DataContext = _main = main;
        Loaded += async (_, _) => await _main.InitializeAsync();
    }
}
