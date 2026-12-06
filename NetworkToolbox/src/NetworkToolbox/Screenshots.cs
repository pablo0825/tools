using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NetworkToolbox.Core.ViewModels;
using NetworkToolbox.Views;

namespace NetworkToolbox;

/// <summary>Test hook: <c>--screenshots folder</c> renders every page (idle) to folder/page.png.</summary>
public static class Screenshots
{
    private const int Width = 1120, Height = 760;

    public static async Task<int> RenderAllAsync(MainViewModel main, string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var shell = new ShellView { DataContext = main, Width = Width, Height = Height };
            var window = CreateHostWindow(shell);
            window.Show();
            await main.InitializeAsync();
            foreach (var page in main.Pages)
                await RenderPageAsync(shell, main, page, Path.Combine(folder, page.Key + ".png"));
            window.Close();
            return 0;
        }
        catch (Exception ex)
        {
            App.WriteCrashLog(ex.ToString());
            return 1;
        }
    }

    /// <summary>
    /// The shell sits in a Canvas, which arranges it at its own 1120×760 even when the screen
    /// (e.g. a small CI display) keeps the window smaller. The window only provides a live visual tree.
    /// </summary>
    private static Window CreateHostWindow(ShellView shell) => new()
    {
        Content = new Canvas { Children = { shell } },
        Width = 400,
        Height = 300,
        WindowStyle = WindowStyle.None,
        ResizeMode = ResizeMode.NoResize,
        ShowInTaskbar = false,
        ShowActivated = false,
        WindowStartupLocation = WindowStartupLocation.Manual,
        Left = -20000,
        Top = -20000,
    };

    private static async Task RenderPageAsync(ShellView shell, MainViewModel main, NavItem page, string path)
    {
        main.Selected = page;
        await shell.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        shell.Measure(new Size(Width, Height));
        shell.Arrange(new Rect(0, 0, Width, Height));
        shell.UpdateLayout();
        var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(shell);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
