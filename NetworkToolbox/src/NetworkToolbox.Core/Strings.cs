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

    public static string InvalidIp(string? text) => $"無效的 IPv4：{text}";

    // Shared buttons
    public const string Start = "▶ 開始";
    public const string Stop = "■ 停止";
    public const string Pause = "‖ 暫停";
    public const string Resume = "▶ 繼續";
    public const string NotSaved = "尚未儲存";
    public const string NotStarted = "尚未開始";

    // 連線測試
    public const string CategoryConnection = "連線測試";
    public const string TestMode = "測試方式";
    public const string ModePing = "持續 Ping";
    public const string ModeTcp = "TCP 連線";
    public const string ModeTrace = "路徑追蹤";
    public const string TargetIp = "目標設備 IP";
    public const string Port = "連接埠";
    public const string LogTitle = "紀錄";
    public const string PingRunning = "Ping 中";
    public const string TcpRunning = "TCP 連線中";
    public const string TraceRunning = "路徑追蹤中";
    public const string TestDone = "測試結束";
    public const string TestStopped = "測試已停止";
    public const string StatSent = "已送 ";
    public const string StatReceived = "收到 ";
    public const string StatLoss = "遺失 ";
    public const string StatAverage = "平均 ";
    public const string InvalidTarget = "請輸入有效的目標 IPv4";
    public const string InvalidPort = "連接埠必須介於 1 到 65535";
    public const string UnsavedTestConfirm = "上一份測試尚未儲存，開始新的測試？";
    public const string PingReached = "已到達目標";
    public const string PingTimedOut = "逾時：沒有回應";
    public const string PingTtlExpired = "中繼節點回應（TTL 到期）";
    public const string HostUnreachable = "目標主機不可達";
    public const string NetworkUnreachable = "目標網路不可達";
    public static string PingHeader(string ip) => $"Ping {ip}（每秒一次，按停止結束）";
    public static string TcpHeader(string ip, int port) => $"TCP {ip}:{port}（最多等待 3 秒）";
    public static string TraceHeader(string ip) => $"路徑追蹤 {ip}（最多 30 跳）";
    public static string PingReply(string ip, long ms, int? ttl) =>
        $"回覆自 {ip}  時間={ms}ms" + (ttl is int t ? $"  TTL={t}" : "");
    public static string TcpConnected(int port, long ms) => $"TCP {port} 連線成功：{ms} ms";
    public static string TcpTimedOut(int port) => $"TCP {port} 連線逾時";
    public static string TcpFailed(int port, string error) => $"TCP {port} 連線失敗：{error}";

    public static string Version(string version) => $"v{version}";
}
