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
    public const string NoFolderChosen = "尚未選擇資料夾";
    public const string NoFolderTip = "按儲存時會請你選擇";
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

    // IP 掃描
    public const string CategoryScan = "IP掃描";
    public const string ScanAdapter = "網卡（帶入網段）";
    public const string FirstIp = "起始 IP";
    public const string LastIp = "結束 IP";
    public const string ScanMode = "掃描方式";
    public const string ModeAdvanced = "Advanced IP Scanner";
    public const string ModeBasicPing = "基本 Ping";
    public const string ScanResults = "掃描結果";
    public const string OnlineOnly = "只顯示在線";
    public const string Online = "在線";
    public const string NoReply = "無回應";
    public const string ColIp = "IP";
    public const string ColName = "名稱";
    public const string ColMac = "MAC";
    public const string ColVendor = "廠商";
    public const string Scanning = "掃描中";
    public const string ScanDone = "掃描完成";
    public const string ScanStopped = "掃描已停止（部分結果）";
    public const string Csv = "CSV";
    public const string Image = "圖片";
    public const string SaveCsvTip = "儲存 CSV（含原始輸出）";
    public const string SaveImageTip = "儲存表格圖片 PNG";
    public const string Only24Note = "（僅帶入本機 /24）";
    public const string RangeReversed = "結束 IP 必須大於或等於起始 IP。";
    public const string RangeTooLarge = "每次最多掃描 1024 個 IP，請縮小範圍。";
    public const string ScannerMissing = "未找到 Advanced IP Scanner console，請使用安裝工具箱安裝。";
    public const string ScannerNoOutput = "掃描器沒有產生結果檔。";
    public const string ScannerRunning = "Advanced IP Scanner 執行中…";
    public const string SummaryTotal = "共 ";
    public const string SummaryOnline = " 個 IP：在線 ";
    public const string SummaryNoReply = "、無回應 ";
    public static string ScannerExit(int code) => $"掃描器結束碼：{code}。";
    public static string PingProgress(int done, int total) => $"已完成 {done} / {total}";
    public static string Summary(int total, int online, int noReply) => $"共 {total} 個 IP：在線 {online}、無回應 {noReply}";
    public static string ImageTitle(string range, bool partial) => $"IP 掃描  {range}" + (partial ? "（部分結果）" : "");
    public static string SavedImages(int pages) => $"已儲存 {pages} 頁圖片";

    // 封包擷取
    public const string CategoryCapture = "封包擷取";
    public const string CaptureAdapterLabel = "網卡";
    public const string CaptureTarget = "目標 IP（可留白）";
    public const string CaptureMinutes = "時長（分）";
    public const string SaveCaptureTip = "儲存封包（停止後才能儲存）";
    public const string SaveCapture = "儲存封包";
    public const string LivePackets = "即時封包";
    public const string ColTime = "時間";
    public const string ColSource = "來源 IP";
    public const string ColDestination = "目的 IP";
    public const string ColProtocol = "協定";
    public const string ColLength = "長度";
    public const string Capturing = "擷取中";
    public const string CaptureStopping = "正在停止…";
    public const string CapturePaused = "已暫停";
    public const string CaptureStopped = "擷取已停止";
    public const string NoPacketsYet = "還沒抓到封包，請確認網卡和目標 IP";
    public const string PacketsLabel = "封包 ";
    public const string TimeSeparator = " ／ ";
    public const string WaitingPackets = "等待封包…";
    public const string NoIpv4 = "沒有 IPv4";
    public const string PickAdapter = "請先選擇網卡";
    public const string InvalidCaptureTarget = "目標 IP 格式不正確";
    public const string InvalidMinutes = "擷取時長必須介於 1 到 120 分鐘";
    public const string DumpcapMissing = "未找到 Wireshark，請使用安裝工具箱安裝。";
    public const string TsharkMissing = "即時封包表格需要 TShark，請在 Wireshark 安裝程式補裝。";
    public const string NpcapMissing = "未找到 Npcap。請開啟安裝工具箱，按「補裝 Npcap」。";
    public const string CaptureForced = "擷取未回應停止，已強制結束；暫存封包可能不完整，已保留供檢查。";
    public const string CaptureNoFile = "擷取沒有產生檔案。";
    public const string CaptureStopFailed = "無法送出擷取停止訊號。";
    public const string CaptureCopyMismatch = "複製長度不符，暫存檔仍保留。";
    public const string StopBeforeClose = "工作仍在進行，要先停止再關閉嗎？";
    public const string UnsavedCaptureClose = "封包尚未儲存。關閉後保留暫存，下次開啟可繼續儲存。確定關閉？";
    public static string DumpcapExit(int code, string detail) => $"dumpcap 結束碼 {code}：{detail}";
    public static string PreviewCount(long count) => $"本段 {count:N0} 筆，顯示最近 500 筆";
    public static string PreviewFailed(string error) => $"封包預覽無法更新：{error}";
    public static string SegmentsUnsaved(int count) => $"尚未儲存 {count} 段";
    public static string SegmentsSaved(int count) => $"已儲存 {count} 段";
    public static string PendingFound(int count) => $"已找到 {count} 段未儲存封包，可按儲存。";
    public static string CaptureTargetExists(string path) => $"目的檔案已存在，暫存檔仍保留：{path}";

    public static string Version(string version) => $"v{version}";
}
