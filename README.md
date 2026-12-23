# 螢幕鍵盤 OnScreenKeyboard

Windows 用的螢幕小鍵盤，類似 Click-N-Type。用滑鼠點按鍵，字就會打進目前正在使用的視窗。點鍵盤時不會搶走焦點，鍵盤會永遠浮在最上層。

使用 C# WinForms（.NET 8）開發，全部程式碼都在 `KeyboardForm.cs` 一個檔案裡。

**下載**：到 [Releases](https://github.com/doom4ster/OnScreenKeyboard/releases/latest) 下載 exe。不知道選哪個，就選 `OnScreenKeyboard-win-x64-standalone.exe`（內含執行環境，下載就能用）。

## 功能

- **99 鍵配列**：96% 配列再加上 Ins、Home、End，包含 F1–F12、方向鍵和數字鍵盤。
- **注音符號**：按鍵上標示大千配列的注音，用 Windows 注音輸入法打字。
- **Shift 符號**：符號鍵像實體鍵盤一樣標示兩個字元，例如 `{` 在 `[` 上方。
- **修飾鍵鎖定**：Shift、Ctrl、Alt、Win 按一下會鎖定（亮起），按下一個鍵時一起送出，送出後自動放開。例如先按 Ctrl 再按 C 就是複製，再按一次修飾鍵可以取消鎖定。快速點 Shift 兩下會送出一次單獨的 Shift，用來切換輸入法的中／英模式。
- **可調整大小**：拖拉視窗邊框，按鍵和字體會跟著縮放。
- **高 DPI**：使用 PerMonitorV2 模式，在 150%、200% 縮放下畫面清楚不模糊，在不同 DPI 的螢幕之間拖動時會自動重新排版。
- **系統托盤**：鍵盤不會顯示在工作列上，最小化會收進系統托盤。
- **配色**：內建深色、淺色、高對比、跟隨系統，另有 5 組 Coolors 配色，也能匯入自己在 Coolors 產生的配色。
- **透明度**：可以調成 100% 到 10%，鍵盤擋住內容時調低一點就能看到後面。滑鼠停在哪個鍵上，那個鍵就會變成不透明，看得比較清楚。

## 使用方式

| 操作 | 方法 |
|---|---|
| 打字 | 先點目標視窗（例如記事本），再點鍵盤上的按鍵 |
| 打 Shift 符號（例如 `{`） | 先點 **Shift**（會亮起），再點 `{ [` 鍵 |
| 切換中／英（注音輸入法） | 快速點 **Shift** 兩下，等同在實體鍵盤上單按一下 Shift |
| 組合鍵（例如 Ctrl+C） | 先點 **Ctrl**，再點 **C** |
| 隱藏或顯示鍵盤 | 左鍵點托盤圖示，或按視窗的最小化按鈕 |
| 選單 | 右鍵點托盤圖示或任一按鍵 |
| 調透明度 | 右鍵選單 → **透明度**，選 100% 到 10%，設定會存在 `%AppData%\OnScreenKeyboard\opacity.txt` |
| 結束程式 | 右鍵選單選「結束」，或按視窗的 X |

> Windows 11 預設會把新程式的托盤圖示藏在工作列右下角的 `^` 裡。想讓它一直顯示的話，可以把圖示拖到工作列上，或到「設定 → 個人化 → 工作列 → 其他系統匣圖示」開啟「螢幕鍵盤」。

### 配色

右鍵選單 → **配色**：

- **深色 / 淺色 / 高對比 / 跟隨系統**：「跟隨系統」會依照 Windows 的深色或淺色模式切換，系統一變，鍵盤會立即跟著變。
- **海岸 / 午夜橘 / 森林 / 復古 / 粉彩**：Coolors 熱門配色。
- **從 Coolors 匯入…**：在 [coolors.co](https://coolors.co/generate) 按 **Export → Copy URL** 複製網址，再選這個選項。剪貼簿裡的網址會自動填好，按確定就會套用。也可以直接貼上色碼，例如 `264653-2a9d8f-e9c46a`，至少要 3 個顏色。
- **開啟 Coolors 產生器**：用瀏覽器開啟 coolors.co。

Coolors 的配色會自動分配到各個部分：最暗的顏色當背景，最亮的顏色當文字，最鮮豔的顏色用在功能鍵（Esc、Tab、Shift 等）和修飾鍵鎖定時的高亮。如果文字和底色對比不到 4.5:1（WCAG 標準），會自動改用黑字或白字。

選好的配色會存在 `%AppData%\OnScreenKeyboard\theme.txt`，下次開啟時會沿用。

### 注音輸入

鍵盤只負責送出按鍵，把按鍵轉成注音字是 Windows 注音輸入法的工作，所以要先把輸入法切換到注音。輸入法在中文模式時，按 Shift+符號打出來的可能是全形標點（例如「『」），要打半形符號請先切換到英文模式。

## 開發環境與必要條件

### 開發必要條件

| 項目 | 需求 | 說明 |
|---|---|---|
| 作業系統 | Windows 10 或 11 | WinForms 只能在 Windows 上建置和執行 |
| .NET SDK | **8.0**（8.0.100 以上） | [下載](https://dotnet.microsoft.com/download/dotnet/8.0)，SDK 已內含 WinForms，也包含 Desktop Runtime |
| PowerShell | 5.1 以上（Windows 內建） | 只有執行 `tools\MakeIcon.ps1` 重新產生圖示時才需要 |
| IDE（可省略） | Visual Studio 2022 17.8 以上，或 VS Code 加上 C# Dev Kit | 全部指令都能用 `dotnet` 命令列完成，不一定需要 IDE。介面是用程式碼排版的，所以用不到 WinForms 設計工具 |

這個專案沒有使用任何 NuGet 套件，只用到 .NET 8 和 Windows 內建的 API（`user32.dll`、`dwmapi.dll`）。

檢查環境是否齊全：

```powershell
dotnet --list-sdks       # 要有 8.0.x
dotnet new list winforms # 要看得到「Windows Forms 應用程式」
```

### 實際開發與測試的環境

| 項目 | 版本 |
|---|---|
| 作業系統 | Windows 11 Pro 10.0.26300，ARM64（Apple silicon 上的虛擬機） |
| .NET SDK | 8.0.428 |
| .NET Runtime | Microsoft.NETCore.App / WindowsDesktop.App 8.0.34（arm64） |
| 螢幕縮放 | 200% |
| 輸入法 | Microsoft 注音 |

### 已測試可執行的環境

| 作業系統 | 架構 | 測試的版本 | 結果 |
|---|---|---|---|
| Windows 11 Pro 10.0.26300 | ARM64 | `publish-fd\win-arm64`（開發環境） | 可正常執行 |
| Windows 11 | x64 | `publish\`（內含執行環境）、`publish-fd\win-x64`（不含執行環境） | 都可正常執行 |

### 執行必要條件（給使用者）

| 版本 | 需求 |
|---|---|
| 內含執行環境（`publish\`） | Windows 10 或 11，x64（ARM 電腦可透過 x64 模擬執行），不需要另外安裝任何東西 |
| 不含執行環境（`publish-fd\`） | Windows 10 或 11，加上和 exe 同一種架構（x64 或 ARM64）的 [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) |

- 深色標題列需要 Windows 10 20H1 以上，在更舊的版本上標題列會維持淺色，其他功能不受影響。
- 要打注音，必須安裝 Windows 的注音輸入法（Microsoft 注音）。

## 建置與執行

```powershell
dotnet run                 # 開發時直接執行
dotnet build               # 建置 Debug 版到 bin\Debug\net8.0-windows\
```

### 打包成單一 exe

```powershell
# 內含執行環境（約 68 MB，不用安裝 .NET 就能執行）
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish

# 不含執行環境（約 160 KB，需要安裝 .NET 8 Desktop Runtime）
dotnet publish -c Release -r win-x64   --self-contained false -p:PublishSingleFile=true -p:DebugType=none -o publish-fd\win-x64
dotnet publish -c Release -r win-arm64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -o publish-fd\win-arm64
```

ARM 電腦（例如 Snapdragon 筆電，或 Apple silicon 上的 Windows）要用 `win-arm64` 版。x64 版在 ARM 電腦上需要另外安裝 x64 的 Runtime，否則會跳出「You must install .NET Desktop Runtime」的錯誤。

## 專案結構

```
OnScreenKeyboard.csproj   專案設定：PerMonitorV2、圖示、內嵌資源
Program.cs                程式進入點
KeyboardForm.cs           全部程式邏輯（見下方說明）
keyboard.ico              圖示（16–256 px）
tools\MakeIcon.ps1        產生 keyboard.ico 的腳本
```

### KeyboardForm.cs 內容

| 部分 | 用途 |
|---|---|
| `Theme` | 配色的定義（內建配色），以及把 Coolors 配色轉成鍵盤配色的邏輯（`FromPalette`、對比度計算） |
| `KeyButton` | 不會取得焦點的按鈕 |
| `KeyHighlight` | 滑鼠停留時蓋在按鍵上的不透明複本 |
| `K` / `Rows` | 按鍵配列：標籤、虛擬鍵碼、寬度、Shift 符號、是否為延伸鍵 |
| `Zhuyin` | 大千配列的注音對照表（以虛擬鍵碼為索引） |
| `LayoutKeys` | 依視窗大小計算每個鍵的位置，以及各自的字體大小 |
| `Press` / `ToggleMod` | 用 `SendInput` 送出按鍵，處理修飾鍵鎖定 |
| `ApplyTheme` / `SetTheme` | 套用配色、存檔、切換深色或淺色標題列 |
| `Native` | Win32 API 宣告（`SendInput`、`DwmSetWindowAttribute`、`SetWindowPos`、`SetLayeredWindowAttributes`） |

### 重點技術

- **不搶焦點**：視窗加上 `WS_EX_NOACTIVATE` 樣式，攔截 `WM_MOUSEACTIVATE` 訊息並回傳 `MA_NOACTIVATE`。按鈕設定 `ControlStyles.Selectable = false`，否則 WinForms 會呼叫 `SetFocus`，讓鍵盤視窗變成作用中的視窗。
- **送出按鍵**：用 `SendInput` 送出虛擬鍵碼。方向鍵、導覽鍵、右側修飾鍵和數字鍵盤的 `/` 與 Enter，要加上 `KEYEVENTF_EXTENDEDKEY` 旗標，否則 Shift+方向鍵選取文字會失效。
- **縮放**：關閉 WinForms 的 `AutoScaleMode`，改成依 `ClientSize` 自己排版。間距和最小尺寸用 `LogicalToDeviceUnits` 依 DPI 放大。每個鍵的字體大小，依該鍵最長一行文字的實際寬度（`TextRenderer.MeasureText`）和行高計算出放得下的最大值。
- **托盤**：`ShowInTaskbar = false` 搭配 `NotifyIcon`。托盤圖示依 `SystemInformation.SmallIconSize` 從內嵌的 ico 取對應尺寸，所以不會模糊。
- **滑鼠停留的按鍵不透明**：整個視窗的透明度是一致的，沒辦法只讓一個按鍵不透明。所以另外開一個小視窗（`KeyHighlight`），用 `DrawToBitmap` 複製按鍵目前的樣子，蓋在原本的按鍵上。這個小視窗設定成滑鼠可以穿透（`WS_EX_LAYERED` + `WS_EX_TRANSPARENT`），點擊還是會送到底下真正的按鍵。它也要設成最上層，否則會被同樣在最上層的鍵盤蓋住。

## 修改指南

- **調整配列**：修改 `Rows`。`K(標籤, 虛擬鍵碼, 寬度, Shift 符號)`，延伸鍵用 `E(...)`，修飾鍵用 `M(...)`。改完後要更新建構函式裡 `Debug.Assert(keys.Count == 99)` 的數量。
- **新增內建配色**：在 `Theme` 加一個靜態欄位，並在 `ThemeNames` 和 `ApplyTheme` 裡加上對應項目。
- **新增 Coolors 預設配色**：在 `ThemeNames` 加上一行 `("coolors:色碼-色碼-…", "名稱")`。
- **重新產生圖示**：修改 `tools\MakeIcon.ps1` 的 `Draw` 方法，再執行：
  ```powershell
  .\tools\MakeIcon.ps1 -Out .\keyboard.ico
  ```

## 已知限制

- 沒辦法把按鍵送進「以系統管理員身分執行」的視窗（Windows 的 UIPI 限制）。要做到的話，manifest 要設定 `uiAccess="true"`，程式要有數位簽章，而且要安裝在 Program Files 底下。
- 開啟 Caps Lock 時，按鍵上的字母不會跟著變大寫，但打出來的字是正確的。
- 沒有 Fn、PrtSc 鍵。
- 右鍵選單和匯入對話框不會套用配色，維持系統的淺色樣式。
- exe 沒有數位簽章，在別台電腦第一次執行時，SmartScreen 可能會跳出警告，按「其他資訊 → 仍要執行」即可。
