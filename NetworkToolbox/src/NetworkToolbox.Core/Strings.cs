namespace NetworkToolbox.Core;

/// <summary>All UI text (Traditional Chinese) in one place.</summary>
public static class Strings
{
    // Shell
    public const string AppTitle = "網路工具箱";
    public const string NavLocalNet = "本機網路";
    public const string NavScan = "IP 掃描";
    public const string NavConnection = "連線測試";
    public const string NavCapture = "封包擷取";
    public const string CaptureRunningDot = "封包擷取進行中";
    public const string OutputFolder = "成果資料夾";
    public const string Browse = "瀏覽…";
    public const string OpenOutputFolder = "開啟成果資料夾";
    public const string PickFolderTitle = "選擇成果資料夾；儲存時依功能分類，既有檔案不會搬移。";
    public const string FolderMissing = "儲存資料夾無法使用，請按瀏覽重新選擇。";
    public static string Version(string version) => $"v{version}";
}
