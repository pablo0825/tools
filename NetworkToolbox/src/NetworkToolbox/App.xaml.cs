using System.IO;
using System.Windows;
using System.Windows.Threading;
using NetworkToolbox.Core;

namespace NetworkToolbox;

public partial class App : Application
{
    private bool _headless;

    public static string CrashLogPath => Path.Combine(Path.GetTempPath(), "NetworkToolbox-crash.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnUiException;
        AppDomain.CurrentDomain.UnhandledException += (_, a) => WriteCrashLog(a.ExceptionObject.ToString());
        base.OnStartup(e);
        var main = Composition.CreateMainViewModel();
        var screenshots = CommandLine.ScreenshotFolder(e.Args);
        if (screenshots is null)
        {
            new MainWindow(main).Show();
            return;
        }
        _headless = true;
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Dispatcher.InvokeAsync(async () => Shutdown(await Screenshots.RenderAllAsync(main, screenshots)));
    }

    private void OnUiException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        WriteCrashLog(e.Exception.ToString());
        if (!_headless)
            MessageBox.Show($"程式發生錯誤，詳細內容已存到：\n{CrashLogPath}", "NetworkToolbox", MessageBoxButton.OK, MessageBoxImage.Error);
        Shutdown(1);
        e.Handled = true;
    }

    public static void WriteCrashLog(string? text) =>
        File.AppendAllText(CrashLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n{text}\n\n");
}
