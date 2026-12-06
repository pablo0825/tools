using System.Windows;
using NetworkToolbox.Core;

namespace NetworkToolbox;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = $"{Title}  v{AppInfo.Version}";
    }
}
