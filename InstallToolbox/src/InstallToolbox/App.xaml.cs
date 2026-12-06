using System.IO;
using System.Windows;
using System.Windows.Threading;
using InstallToolbox.Core;
using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;
using InstallToolbox.Core.ViewModels;
using InstallToolbox.Screenshots;
using InstallToolbox.Views;

namespace InstallToolbox;

public partial class App : Application
{
    private bool _isHeadless;

    public static string CrashLogPath => Path.Combine(Path.GetTempPath(), "InstallToolbox-crash.log");

    protected override async void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnUiException;
        AppDomain.CurrentDomain.UnhandledException += (_, a) => WriteCrashLog(a.ExceptionObject.ToString());
        base.OnStartup(e);
        if (ScreenshotRenderer.GetFolder(e.Args) is { } folder)
        {
            _isHeadless = true;
            await ScreenshotRenderer.SaveAsync(folder);
            Shutdown(0);
            return;
        }
        new MainWindow(CreateMainViewModel()).Show();
    }

    private static MainViewModel CreateMainViewModel()
    {
        var (files, registry) = (new FileSystem(), new WindowsRegistry());
        var detection = new DetectionService(registry, new ExecutableFinder(files, registry, SearchLocations.FromEnvironment));
        var locator = new WingetLocator(files, SearchLocations.FromEnvironment);
        var winget = new WingetService(new HiddenProcessRunner(), locator.Find, new WingetLog(WingetLog.DefaultPath));
        var installer = new PackageInstaller(winget, detection, new ShellUrlOpener());
        return new MainViewModel(PackageCatalog.All, detection, winget, new TcpNetworkCheck(), installer, new DialogService());
    }

    private void OnUiException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        WriteCrashLog(e.Exception.ToString());
        if (!_isHeadless) MessageBox.Show(Strings.Crashed(CrashLogPath), Strings.AppTitle, MessageBoxButton.OK, MessageBoxImage.Error);
        Shutdown(1);
        e.Handled = true;
    }

    private static void WriteCrashLog(string? text) =>
        File.AppendAllText(CrashLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n{text}\n\n");
}
