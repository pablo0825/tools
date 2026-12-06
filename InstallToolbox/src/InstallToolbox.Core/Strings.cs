namespace InstallToolbox.Core;

/// <summary>All UI text of the app (Traditional Chinese), in one place.</summary>
public static class Strings
{
    public const string AppTitle = "安裝工具箱";
    public const string WindowTitle = "安裝工具箱（系統管理員）";
    public const string Refresh = "重新檢查";

    public const string ColumnSoftware = "軟體";
    public const string ColumnStatus = "狀態";
    public const string ColumnVersion = "版本";
    public const string ColumnActions = "操作";
    public const string SelectAllMissing = "全選未安裝";
    public const string StatusInstalled = "已安裝";
    public const string StatusMissing = "未安裝";

    public const string InstallAll = "一鍵安裝";
    public const string InstallSelected = "安裝勾選項目";
    public const string InstallNpcap = "補裝 Npcap";
    public const string InstallNpcapTip = "Wireshark 已安裝但缺少 Npcap（擷取封包需要）";

    public const string VersionChecking = "查詢中";
    public const string VersionUnknown = "版本未取得";
    public const string ExeVersionUnknown = "版本未知";
    public const string CheckingVersions = "正在查詢最新版本";
    public const string VersionsUnavailable = "無法查詢最新版本";
    public const string VersionTimeout = "查詢逾時";
    public const string VersionUnrecognized = "無法辨識可安裝版本";
    public const string PartialVersionFailure = "部分版本查詢失敗；滑鼠移到版本欄可看原因。可開啟終端執行 winget source update 後再試。";

    public const string WingetMissing = "未找到 WinGet。請從 Microsoft Store 安裝或更新「應用程式安裝程式」。";
    public const string Offline = "目前沒有網路連線（連不到 winget 套件來源）。連上網路後請按「重新檢查」。";

    public const string NotStarted = "尚未開始安裝";
    public const string NothingToInstall = "沒有待安裝項目";
    public const string AlreadyInstalledSkipped = "已安裝，略過";
    public const string InvalidVersion = "尚未取得確切安裝版本，請重新檢查。";
    public const string Done = "完成";
    public const string DoneRebootNeeded = "完成（需要重新開機才會生效）";
    public const string AllDone = "處理完成";
    public const string RebootHint = "部分軟體需要重新開機才會生效";
    public const string Unchanged = "完成後偵測結果未改變，可能需要重新開機。";
    public const string PackageNotFound = "WinGet 找不到這個套件。";
    public const string NoApplicableUpdate = "WinGet 回報沒有可套用的更新。";
    public const string CloseBlocked = "正在安裝／移除，請等完成後再關閉。";

    public const string NpcapProgress = "正在安裝 Npcap：請在跳出的視窗依序按 I Agree → Install → Next → Finish";
    public const string NpcapInstalled = "Npcap 已安裝";
    public const string NpcapManual = "winget 找不到 Npcap，已開啟官方下載頁，請手動下載安裝";
    public const string NpcapFailed = "Npcap 沒有裝好（可能按了取消），可按「補裝 Npcap」再試";

    public const string Separator = "；";

    public static string InstalledCount(int count) => $"{count} 項已安裝";
    public static string MissingCount(int count) => $"{count} 項待安裝";
    public static string VersionsChecked(DateTimeOffset time) => $"最新版本已查詢 {time:HH:mm}";
    public static string VersionsCheckedTip(DateTimeOffset time) => $"{time:HH:mm} 已向網路查詢各軟體的最新版本";
    public static string SelectPackage(string name) => $"選取 {name}";
    public static string InstallPackage(string name) => $"安裝 {name}";
    public static string RemovePackage(string name) => $"移除 {name}";
    public static string ConfirmRemove(string name) => $"要移除 {name} 嗎？";
    public static string Installing(string name, int index, int total) => $"正在安裝 {name}（{index}/{total}）";
    public static string Removing(string name) => $"正在移除 {name}（1/1）";
    public static string Elapsed(int seconds) => $"已 {seconds} 秒";
    public static string MissingVersion(string name) => $"{name} 尚未取得安裝版本，請重新檢查。";
    public static string WingetExitCode(int code) => $"WinGet 結束碼：{code}";
    public static string WingetFailed(int code, string logPath) => $"WinGet 結束碼：{code}。詳細記錄：{logPath}";
    public static string Crashed(string logPath) => $"程式發生錯誤，詳細內容已存到：\n{logPath}";
    public static string PackageResult(string name, string message) => $"{name}：{message}";
}
