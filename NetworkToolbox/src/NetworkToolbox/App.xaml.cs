using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace NetworkToolbox;

public partial class App : Application
{
    public static string CrashLogPath => Path.Combine(Path.GetTempPath(), "NetworkToolbox-crash.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnUiException;
        AppDomain.CurrentDomain.UnhandledException += (_, a) => WriteCrashLog(a.ExceptionObject.ToString());
        base.OnStartup(e);
    }

    private void OnUiException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        WriteCrashLog(e.Exception.ToString());
        MessageBox.Show($"程式發生錯誤，詳細內容已存到：\n{CrashLogPath}", "NetworkToolbox", MessageBoxButton.OK, MessageBoxImage.Error);
        Shutdown(1);
        e.Handled = true;
    }

    private static void WriteCrashLog(string? text) =>
        File.AppendAllText(CrashLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n{text}\n\n");
}
