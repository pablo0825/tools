using System.ComponentModel;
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
        Closing += OnClosing;
    }

    /// <summary>Work still running: stop it first (pcapng must close cleanly), then close.</summary>
    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        var decision = _main.DecideClose();
        if (decision == CloseDecision.Close) return;
        e.Cancel = true;
        if (decision != CloseDecision.StopThenClose) return;
        await _main.StopAllAsync();
        Close();
    }
}
