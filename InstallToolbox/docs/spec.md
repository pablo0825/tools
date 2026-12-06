# InstallToolbox — spec (v1.0.0)

C# / WPF / .NET 11 rewrite of the PowerShell InstallToolbox v0.3.9.
Visual direction: **A — clean light**. Behaviour: same as v0.3.9 unless this file says otherwise.

## Architecture

```
src/InstallToolbox        Views only (XAML + thin code-behind), App startup, icons, styles
src/InstallToolbox.Core   ViewModels → Services → Models (no WPF; builds and tests on Linux)
tests/InstallToolbox.Tests
```

- Dependency direction: `Views → ViewModels → Services → Models`. Never the reverse.
  A test in `tests/` enforces it by scanning `using` lines per folder.
- ViewModels use a tiny in-house `ObservableObject` + `RelayCommand` / `AsyncRelayCommand`
  (no third-party MVVM package).
- OS access (winget process, registry, file system, TCP precheck) sits behind small interfaces
  so ViewModels can be tested with fakes.
- All UI text lives in `src/InstallToolbox.Core/Strings.cs`.
- The exe manifest already requests administrator (`requireAdministrator`).
- Long-running work is `async` with `CancellationToken`; never block the UI thread.

## Package catalog (same as v0.3.9)

| Name | winget Id | Installed when | Notes |
|---|---|---|---|
| Wireshark | `WiresharkFoundation.Wireshark` | registry name `^Wireshark(\s|$)` or exe | triggers Npcap step after install |
| Advanced IP Scanner | `Famatech.AdvancedIPScanner` | `^Advanced IP Scanner(\s|$)` or exe | |
| AnyDesk | `AnyDesk.AnyDesk` | `^AnyDesk(\s|$)` or exe | latest version |
| Git | `Git.Git` | **only if `git.exe` exists** (Git LFS alone must not count) | |
| Node.js | `OpenJS.NodeJS.LTS` | `^Node\.js$` or exe | |
| Python | `Python.Python.3.14` | python 3.x exe (ignore `WindowsApps` stub) | override `/quiet InstallAllUsers=1 PrependPath=1 Include_test=0`; uninstall uses the installed minor id |
| Visual Studio Code | `Microsoft.VisualStudioCode` | registry or `Code.exe` | |

Detection = uninstall registry keys (HKLM, HKLM WOW6432Node, HKCU) + known exe paths
(`ProgramFiles`, `ProgramFiles(x86)`, `LOCALAPPDATA`, PATH). See `Packages.ps1` in v0.3.9.

## winget rules (already proven in v0.3.9)

- Precheck network: TCP connect `cdn.winget.microsoft.com:443`, 3 s. Fail → offline message, no waiting per package.
- Latest-version check: run `winget show --id <id> --exact --source winget --versions --disable-interactivity --accept-source-agreements`
  for **all packages in parallel**, 30 s overall deadline, one retry for non-timeout errors.
  Version = first line that is a whole version string.
- Install: `install --id <id> --exact --version <v> --source winget --silent --accept-package-agreements
  --accept-source-agreements --disable-interactivity [--override ...]`.
- Uninstall: `uninstall --id <id> --exact --source winget --silent --accept-source-agreements --disable-interactivity`.
- Exit codes: 0 ok; 3010 / 1641 ok but reboot needed; `-1978335212` = package not found;
  `-1978335189` = no applicable update. Anything else = failure with log path.
- After each install/uninstall re-detect; unchanged → 「完成後偵測結果未改變，可能需要重新開機。」
- Log every winget call to `%TEMP%\InstallToolbox-winget.log`. Hide winget console windows.
- winget missing → 「未找到 WinGet。請從 Microsoft Store 安裝或更新「應用程式安裝程式」。」

## Npcap

- Free Npcap cannot install silently. After Wireshark installs, run interactive
  `winget install --id <id> --interactive ...` trying `Insecure.Npcap` then `Nmap.Npcap`.
- Progress text: 「正在安裝 Npcap：請在跳出的視窗依序按 I Agree → Install → Next → Finish」.
- Detected by Windows service `npcap`. No package found → open `https://npcap.com/#download`.
- Button 補裝 Npcap runs only this step.

## UI (direction A)

- Window width 1120 (min 900); height follows the content (`SizeToContent="Height"`). Light background, font `Microsoft JhengHei UI`.
- Header with title + pills; status line 「最新版本已查詢 HH:mm」 with green check; refresh icon button.
- Table columns: checkbox | 軟體 | 狀態 (circle ✓ green / ✗) | 版本 (gray when not installed) |
  操作 (icon-only: download = install, trash = uninstall, with tooltips).
- Buttons: 一鍵安裝 (primary, installs everything not yet installed), 安裝勾選項目 (white with blue download icon), 補裝 Npcap.
- Progress text e.g. 「正在安裝 AnyDesk（1/1）」. No 「請稍候」 text.
- The bottom panel is always shown, so the window never changes height: idle with no message it shows
  one gray line 「尚未開始安裝」; progress bar and elapsed time are visible only while working (space kept).
- Closing during install is blocked with a message; closing during version check cancels the check.
- Icons: copy the SVG `path` data from the design file into WPF `Geometry` resources.

## Test hook

`InstallToolbox.exe --screenshots <folder>` renders the main page (fake catalog state, no winget calls)
to `<folder>/main.png` with `RenderTargetBitmap` (1120 wide, content-fit height), then exits with code 0. CI prints it as base64
so reviewers can see the UI without downloading artifacts.
