using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using InstallToolbox.Core.ViewModels;
using InstallToolbox.Views;

namespace InstallToolbox.Screenshots;

/// <summary>Renders the main page with demo state to PNG at 1120 px wide, content-fit height (test hook: --screenshots &lt;folder&gt;).</summary>
internal static class ScreenshotRenderer
{
    private const int Width = 1120;

    public static string? GetFolder(string[] args)
    {
        var i = Array.IndexOf(args, "--screenshots");
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    public static async Task SaveAsync(string folder)
    {
        var viewModel = DemoState.CreateViewModel();
        await viewModel.InitializeAsync();
        _ = viewModel.InstallAllCommand.ExecuteAsync(); // demo winget never finishes: shows the progress panel
        Directory.CreateDirectory(folder);
        SavePng(await RenderAsync(new MainView { DataContext = viewModel }), Path.Combine(folder, "main.png"));
    }

    // Same as the window (SizeToContent="Height"): fixed width, height fits the content.
    private static async Task<RenderTargetBitmap> RenderAsync(FrameworkElement view)
    {
        var height = await MeasureHeightAsync(view);
        var bitmap = new RenderTargetBitmap(Width, (int)height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        return bitmap;
    }

    // Bindings and item containers settle over several layout passes, so the first desired
    // height is too small (CI got 249 px). Lay out until the desired height stops changing.
    private static async Task<double> MeasureHeightAsync(FrameworkElement view)
    {
        double height = 0;
        for (var pass = 0; pass < 10; pass++)
        {
            var desired = LayOut(view);
            if (desired == height) break;
            height = desired;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }
        return height;
    }

    // Returns the desired height after a full pass; UpdateLayout re-measures but keeps the old arrange rect.
    private static double LayOut(FrameworkElement view)
    {
        view.Measure(new Size(Width, double.PositiveInfinity));
        view.Arrange(new Rect(0, 0, Width, Math.Ceiling(view.DesiredSize.Height)));
        view.UpdateLayout();
        return Math.Ceiling(view.DesiredSize.Height);
    }

    private static void SavePng(BitmapSource bitmap, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
