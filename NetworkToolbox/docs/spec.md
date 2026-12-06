# NetworkToolbox — spec (v1.0.0)

C# / WPF / .NET 11 rewrite of the PowerShell NetworkToolbox v0.3.9.
Visual direction: **B — dark sidebar**. Behaviour: same as v0.3.9 unless this file says otherwise.

## Architecture

```
src/NetworkToolbox        Views only (XAML + thin code-behind), App startup, icons, styles
src/NetworkToolbox.Core   ViewModels → Services → Models (no WPF; builds and tests on Linux)
tests/NetworkToolbox.Tests
```

- Dependency direction: `Views → ViewModels → Services → Models`. Never the reverse.
  A test in `tests/` enforces it by scanning `using` lines per folder.
- ViewModels use a tiny in-house `ObservableObject` + `RelayCommand` / `AsyncRelayCommand`
  (no third-party MVVM package).
- Services that touch the OS (process, ping, sockets, adapters, file system) sit behind
  small interfaces so ViewModels can be tested with fakes.
- All UI text lives in `src/NetworkToolbox.Core/Strings.cs`.
- Long-running work is `async` with `CancellationToken`; never block the UI thread.

## Shell (all pages)

- Window 1120×760, min 900×600, font `Microsoft JhengHei UI`.
- Left sidebar 188 px, background `#18202B`, text `#C9D1DC`, active item background `#2B3645`.
  - Title + version at top.
  - Nav (mockup order): 本機網路 / 封包擷取 / IP 掃描 / 連線測試 (icon + text, 40 px rows, radius 6).
  - Green dot `#4ADE80` on 封包擷取 while a capture is running (any page).
  - Footer: output folder path (tooltip 「成果資料夾」, no label), button 「瀏覽…」, icon button open-folder.
    Path starts **empty** every launch (not remembered). Saving with no folder opens the folder picker;
    cancel keeps unsaved data.
- Content: white header (h1 20 px bold + one-row settings bar), then status banner, then an inset
  card (margin 16 22 22) holding the page's table / log.
- Buttons: 開始/停止 are a segmented pair. Secondary actions are **icon-only** with tooltips.
  Save icon is green `#15803D`.
- Icons: copy the SVG `path` data from the design files into WPF `Geometry` resources.

### Status banner colours (shared rule)

| Colour | Meaning |
|---|---|
| green | running (擷取中 / 掃描中 / Ping 中) |
| blue `#EEF3FB` | finished (e.g. 掃描完成), save buttons sit beside the text |
| yellow | paused, or capture running 10 s with 0 packets → 「還沒抓到封包，請確認網卡和目標 IP」 |
| gray | idle |
| red | real errors only |

## Pages

### 本機網路 (LocalNet)
- Table: 網卡 / IPv4 / 子網路遮罩 / 閘道 / 狀態. Status pill: 已連線 green, 未連線 gray.
- Main adapter (has default gateway, up) row: bold, light-blue background. Virtual adapters get a tag.
- Checkbox 「顯示虛擬及未連線網卡」 (default off). Icon buttons: refresh, save TXT.
- Save TXT = table + full `ipconfig /all`. Nothing is exported automatically.

### IP 掃描 (Scan)
- Settings: 網卡 (fills start/end from its subnet), 起始 IP, 結束 IP, 掃描方式
  (Advanced IP Scanner / 基本 Ping), 開始/停止. Max 1024 addresses.
- Advanced IP Scanner: `advanced_ip_scanner_console.exe /r:FIRST-LAST /f:RESULTFILE`,
  exe found next to the GUI install or on PATH. Parse rules = v0.3.9 `ScanCore.ps1`
  (UTF-8/UTF-16/ANSI, header `Status | ... | MAC address`, keep empty columns, all-zero MAC → empty).
  Never invent names, vendors or status.
- Basic Ping: concurrent ping, **at most 64 in flight**, 800 ms timeout. No name/MAC/vendor.
- Status values shown: 在線 / 無回應 (v0.3.9 「未知」/「離線」 both become 無回應).
- Done → blue banner 「掃描完成 共 N 個 IP：在線 a、無回應 b」 + icon buttons CSV, 圖片.
- Checkbox 「只顯示在線」. Stop keeps partial results.
- CSV = rows + raw scanner output copy. 圖片 = paged PNG of all rows (25 per page).

### 連線測試 (Connection)
- Settings: 測試方式 (Ping / TCP / 路徑追蹤), 目標 IP, 連接埠 (enabled only for TCP), 開始/停止, save icon.
- Ping: continuous until stop, 1 s timeout, ~0.5 s gap. Banner green 「Ping 中」 + sent / received / loss / avg ms.
- TCP: one connect, 3 s timeout. Trace: ICMP TTL 1–30, stop at destination.
- Dark log card. Header text 「尚未儲存」 → after save 「已儲存：<file name>」.
- Save TXT = log text. Editing inputs never rewrites the previous result.

### 封包擷取 (Capture)
- Settings: 網卡, 目標 IP (optional), 時長 1–120 分鐘. Buttons 開始 / 暫停(繼續) / 停止. Save icon
  separate, **disabled while capturing**.
- Banner: `擷取中 · 00:02:14 ／ 05:00 · [progress bar] · 封包 1,284`. Only status, time+progress, packet count.
  「已儲存 N 段」 is not shown while capturing; after stop it sits next to the save button.
- Packet count unknown → 「—」 (never a fake number).
- Table = packet preview from TShark (see pitfalls).

## Pitfalls already solved in v0.3.9 (keep these behaviours)

1. **dumpcap** writes segments to `%LOCALAPPDATA%\FieldToolboxes\Pending`. Stop/pause must send
   **Ctrl+C** so the pcapng is closed properly; killing the process corrupts the file. In v0.3.9 this
   needs console isolation (see `CaptureWorker.ps1`); re-implement with `AttachConsole` /
   `GenerateConsoleCtrlEvent` on a dedicated console. Pause = close segment; resume = new segment
   with the remaining time. Segment cap 500 MB.
2. Save copies finished segments to the output folder, verifies length, then deletes the pending copy.
   Pressing save twice must not duplicate. Unsaved finished segments survive app restart.
3. Pick the dumpcap interface by **adapter GUID** (`\Device\NPF_{GUID}`), not by name
   (Chinese adapter names come back garbled).
4. TShark field for protocol is lowercase **`_ws.col.protocol`** (Wireshark ≥ 4.2).
5. Npcap is detected by the Windows service `npcap`. If missing, tell the user to install it
   with InstallToolbox (no install from here).
6. Closing the window while work runs asks to stop first.
7. Only `uint32`-style explicit types in interop structs; sizes must match the Win32 definition.

## Test hook

`NetworkToolbox.exe --screenshots <folder>` renders each page (idle state) to
`<folder>/<page>.png` with `RenderTargetBitmap`, then exits with code 0. CI prints them as base64
so reviewers can see the UI without downloading artifacts.
