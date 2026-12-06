namespace NetworkToolbox.Core.Services;

/// <summary>
/// Capture segments waiting in the Pending folder. A ".done" marker means the segment closed cleanly
/// and may be saved; unmarked files are kept for diagnosis only. Survives app restart.
/// </summary>
public sealed class PendingCaptures(string folder)
{
    private const string Marker = ".done";

    public string NewSegmentPath() => OutputPaths.New(folder, "capture", "pcapng");

    public void MarkComplete(string path) => File.WriteAllText(path + Marker, "");

    public IReadOnlyList<string> Completed() =>
        Directory.GetFiles(folder, "capture_*.pcapng").Where(p => File.Exists(p + Marker)).Order().ToList();

    /// <summary>Copy, verify length, then remove the pending copy. Returns how many were saved.</summary>
    public int SaveAll(string destination)
    {
        var saved = 0;
        foreach (var path in Completed())
        {
            SaveOne(path, destination);
            saved++;
        }
        return saved;
    }

    private static void SaveOne(string path, string destination)
    {
        var target = Path.Combine(destination, Path.GetFileName(path));
        if (File.Exists(target)) throw new IOException(Strings.CaptureTargetExists(target));
        File.Copy(path, target);
        if (new FileInfo(path).Length != new FileInfo(target).Length) throw new IOException(Strings.CaptureCopyMismatch);
        File.Delete(path + Marker);
        File.Delete(path);
    }
}
