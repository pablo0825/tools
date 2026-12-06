using System.Windows;
using InstallToolbox.Core;

namespace InstallToolbox;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = $"{Title}  v{AppInfo.Version}";
    }
}
