using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NetworkToolbox.Core;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Services;

/// <summary>Draws the scan table (not a scanner screenshot) as 1500×1000 PNG pages of 25 rows.</summary>
public sealed class ScanImageExporter : IScanImageExporter
{
    private const int Width = 1500, Height = 1000, RowHeight = 34;
    private static readonly double[] Columns = [20, 180, 320, 680, 900, 1480];
    private static readonly Typeface Font = new("Microsoft JhengHei UI");
    private static readonly Pen RowLine = new(new SolidColorBrush(Color.FromRgb(0xEE, 0xF0, 0xF3)), 1);

    public IReadOnlyList<string> Export(IReadOnlyList<ScanRow> rows, string folder, string title)
    {
        var pages = rows.Chunk(IScanImageExporter.RowsPerPage).ToList();
        var paths = new List<string>();
        for (var i = 0; i < pages.Count; i++)
        {
            var path = OutputPaths.New(folder, $"scan_page_{i + 1}", "png");
            SavePng(DrawPage(pages[i], $"{title}  ({i + 1}/{pages.Count})"), path);
            paths.Add(path);
        }
        return paths;
    }

    private static DrawingVisual DrawPage(ScanRow[] rows, string title)
    {
        var visual = new DrawingVisual();
        using var dc = visual.RenderOpen();
        dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, Width, Height));
        DrawText(dc, title, 20, 16, Width - 40, Brushes.Black, FontWeights.Bold);
        DrawRow(dc, [Strings.ColIp, Strings.ColStatus, Strings.ColName, Strings.ColMac, Strings.ColVendor], 55, Brushes.DimGray);
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 90 + i * RowHeight;
            var r = rows[i];
            DrawRow(dc, [r.Ip, r.StatusText, r.Name, r.Mac, r.Vendor], y, r.Online ? Brushes.Black : Brushes.Gray);
            dc.DrawLine(RowLine, new Point(20, y + RowHeight - 2), new Point(Width - 20, y + RowHeight - 2));
        }
        return visual;
    }

    private static void DrawRow(DrawingContext dc, string[] cells, double y, Brush brush)
    {
        for (var c = 0; c < cells.Length; c++)
            DrawText(dc, cells[c], Columns[c], y, Columns[c + 1] - Columns[c] - 8, brush, FontWeights.Normal);
    }

    /// <summary>Long cells are cut with an ellipsis; the CSV keeps the full text.</summary>
    private static void DrawText(DrawingContext dc, string text, double x, double y, double width, Brush brush, FontWeight weight)
    {
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(Font.FontFamily, FontStyles.Normal, weight, FontStretches.Normal), 15, brush, 1.0)
        {
            MaxTextWidth = Math.Max(1, width), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis,
        };
        dc.DrawText(formatted, new Point(x, y));
    }

    private static void SavePng(Visual visual, string path)
    {
        var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
