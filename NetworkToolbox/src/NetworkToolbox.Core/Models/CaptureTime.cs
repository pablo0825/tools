namespace NetworkToolbox.Core.Models;

public static class CaptureTime
{
    public const int MinMinutes = 1, MaxMinutes = 120;

    /// <summary>Elapsed as hh:mm:ss.</summary>
    public static string Elapsed(double seconds) => TimeSpan.FromSeconds(Math.Floor(seconds)).ToString(@"hh\:mm\:ss");

    /// <summary>Configured duration as mm:00 (e.g. 05:00, 120:00).</summary>
    public static string Total(int minutes) => $"{minutes:00}:00";

    public static string Packets(long? count) => count is long n ? n.ToString("N0") : "—";
}
