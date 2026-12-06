using System.IO;
using System.Windows;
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
            var window = CreateHostWindow(main);
            window.Show();
            await main.InitializeAsync();
            foreach (var page in main.Pages)
                await RenderPageAsync(window, main, page, Path.Combine(folder, page.Key + ".png"));
            window.Close();
            return 0;
        }
        catch (Exception ex)
        {
            App.WriteCrashLog(ex.ToString());
            return 1;
        }
    }

    private static Window CreateHostWindow(MainViewModel main) => new()
    {
        Content = new ShellView { DataContext = main, Width = Width, Height = Height },
        SizeToContent = SizeToContent.WidthAndHeight,
        WindowStyle = WindowStyle.None,
        ResizeMode = ResizeMode.NoResize,
        ShowInTaskbar = false,
        ShowActivated = false,
        WindowStartupLocation = WindowStartupLocation.Manual,
        Left = -20000,
        Top = -20000,
    };

    private static async Task RenderPageAsync(Window window, MainViewModel main, NavItem page, string path)
    {
        main.Selected = page;
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render((Visual)window.Content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
