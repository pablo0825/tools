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
    public const string ErrorTitle = "發生錯誤";
    public const string SavedTitle = "已儲存";
    public static string SavedFile(string name) => $"已儲存：{name}";

    // 本機網路
    public const string CategoryLocalNet = "本機網路";
    public const string ShowAllAdapters = "顯示虛擬及未連線網卡";
    public const string Refresh = "重新整理";
    public const string SaveTxt = "儲存 TXT";
    public const string SaveLocalNetTip = "儲存 TXT（含完整 ipconfig /all）";
    public const string ColAdapter = "網卡";
    public const string ColMask = "子網路遮罩";
    public const string ColGateway = "閘道";
    public const string ColStatus = "狀態";
    public const string Connected = "已連線";
    public const string Disconnected = "未連線";
    public const string VirtualTag = "虛擬";
    public const string IpconfigFailed = "讀取 ipconfig /all 失敗。";

    public static string Version(string version) => $"v{version}";
}
