<p align="center">
  <img src="Assets/VTS/logo.png" width="96" alt="VTS Logo" />
</p>

# VTS — Unity Terminal & Config System

**VTS**（`StarlightLab.VTS`）是一套輕量級的 Unity 執行期指令終端、設定檔解析器、按鍵綁定系統與 Play Mode 編輯器工具。

本專案的靈感來自 **Valve** 遊戲與 **Doom** 等經典作品內建的開發者終端（Developer Console）。在開發過程中，能即時檢視 Log、調整數值、綁定按鍵與生成測試物件非常關鍵，因此我自行開發了 VTS，目前使用在我的 **Backrooms** 專案中。

> **語言：** [English](readme.md) | **繁體中文** | [日本語](README.ja.md)

---

## 目錄

- [目錄結構](#目錄結構)
- [快速開始](#快速開始)
- [InputManager（`bind` 與 `unbind`）](#inputmanagerbind-與-unbind)
- [VTS Terminal](#vts-terminal)
- [ConfigManager 與新增 Setting 要點](#configmanager-與新增-setting-要點)
- [Editor 工具](#editor-工具)
- [已知注意事項](#已知注意事項)
- [外部資源與授權聲明（Fonts）](#外部資源與授權聲明fonts)
- [文件致謝](#文件致謝)

---

## 目錄結構

```text
Assets/VTS/
├── VTS.prefab                        # 內含 VTSMain 與 PromptUI 的即用 Prefab
├── VTSMain.cs                        # 入口點與生命週期協調
├── logo.png                          # VTS 圖示
├── game.config                       # 預設設定檔範本（可複製到 Build 輸出 .exe 同層）
├── Resources/
│   └── game.txt                      # 供 Resources.Load 使用的內建預設備援檔（請勿移除）
├── Fonts/
│   └── ContiNeue2P-otf-1.0.1/        # 外部點陣字型與 OFL-1.1 授權檔
├── Editor/
│   ├── VTSEditorDefine.asmdef        # Editor Assembly Definition (StarlightLab.VTS.Editor)
│   ├── VTSImportPopup.cs             # 匯入後一次性彈出 Setup Checker 視窗
│   ├── VTSSetupChecker.cs            # Input 後端、asmdef、EventSystem 與設定檔檢查工具
│   └── VTSTerminalConfigWindow.cs    # Play Mode 用的 Prompt 執行與 Bind 檢視視窗
└── Scripts/
    ├── VTSDefine.asmdef              # Runtime Assembly Definition (StarlightLab.VTS)
    ├── ConfigManager.cs              # 管理 ISetting 類別與生命週期
    ├── ConfigLineTokenizer.cs        # 支援引號、註解與跳脫字元的設定行拆解器
    ├── InputManager.cs               # 輪詢按鍵綁定、追蹤 InputParse 狀態與觸發指令
    ├── VTSInput.cs                   # 封裝舊版與新版 Input System
    ├── TerminalProcess.cs            # 指令註冊、派發與 Unity Log 擷取
    ├── SpawnerProcess.cs             # 內建 `spawn` 指令（支援 Primitive 與 Resources Prefab）
    ├── Parameters/
    │   ├── InterfaceStatus.cs        # UI 與游標狀態管理 (Running / Pause / Typing)
    │   ├── Keybind.cs                # 按鍵別名映射、跳脫與設定檔序列化
    │   └── Valuebind.cs              # 浮點數參數記錄與設定檔序列化
    ├── Settings/
    │   ├── ISetting.cs               # 可擴充設定類別介面
    │   ├── InputSetting.cs           # 按鍵綁定與靈敏度（`game.config`）
    │   └── GraphicSetting.cs         # 畫面設定開發中架構（`graphics.config`）
    └── UI/
        ├── PromptUI.cs               # 遊戲內終端介面與 Log 檢視器
        └── VInputField.cs            # 擴充 onSelect / onDeselect 事件的 InputField
```

---

## 快速開始

1. **將 `VTS.prefab` 放進啟動場景**（或手動掛載 `VTSMain` 並指定 `PromptUI` 參考）。`VTSMain` 會呼叫 `DontDestroyOnLoad`，並在 `Awake()` 中依序初始化：
   1. `TerminalProcess.Init()`
   2. `_promptUI.LoadUI()`（並依 `_isDefaultActive` 設定預設開關）
   3. `ConfigManager.Init()`
   4. `SpawnerProcess.Init()`
   5. `InputManager.Init()`
2. **執行 Setup Checker**（**Tools > VTS > Setup Checker**）。套件首次匯入時亦會自動開啟一次，協助檢查：
   - 目前啟用的 Input Backend（Legacy Input Manager、新版 Input System Package，或兩者並用）。
   - `VTSDefine.asmdef` 是否引用 `Unity.InputSystem`，以及是否已加入 `VTS_INPUT_SYSTEM` Scripting Define Symbol（啟用新版 Input System 時）。
   - 場景中的 `EventSystem` 是否搭配正確的 UI 輸入模組（`InputSystemUIInputModule` 或 `StandaloneInputModule`）。
   - `Assets/VTS/game.config` 與 `Assets/VTS/Resources/game.txt` 是否存在。
3. **調整預設設定**：編輯 `game.config`（並務必保留 `Assets/VTS/Resources/game.txt` 作為安全備援）。
4. **在 Play Mode 按下 `` ` ``（反引號）**（預設設定）即可開啟／關閉終端介面。

> **Assembly Definition：** 若要從自訂的 `.asmdef` 存取 VTS，請加入 `StarlightLab.VTS`（`Assets/VTS/Scripts/VTSDefine.asmdef`）的參考。

---

## InputManager（`bind` 與 `unbind`）

`InputManager` 負責將設定檔中的按鍵綁定連接到遊戲邏輯與終端指令。

### 運作方式

- `InputManager.Init()` 會向 `ConfigManager.Instance` 取得 `"Input"` 類別（`InputSetting`），並保留 `inputSetting.KeyBinds` 與 `inputSetting.Sensitivity` 的參考。
- 每幀由 `VTSMain.Update()` 呼叫 `InputManager.Instance.Run()`。
- 實際按鍵偵測透過 `VTSInput` 執行，支援：
  - **Legacy Input Manager**（`ENABLE_LEGACY_INPUT_MANAGER`）
  - **新版 Input System**（`ENABLE_INPUT_SYSTEM && VTS_INPUT_SYSTEM`）
  - **兩者同時啟用**
- 每個曾觸發過的動作會記錄在 `InputManager.Instance.CurrentInputs`（`List<ActParam>`）中，包含：
  - `act`（`string`）：綁定的動作或指令名稱。
  - `parse`（`InputParse`）：`None`、`Down`、`Hold`、`Up`。
  - `value`（`float`）：可選數值（來自 `Keybind`）。
- 當綁定按鍵進入 `InputParse.Down` 狀態時，若 `TerminalProcess.Instance.Contains(act)` 為 `true`，`InputManager` 會自動執行該指令（例如按 `` ` `` 執行 `terminal`，按 `1` 執行 `spawn Cube`）。

### 在遊戲程式中讀取輸入

```csharp
using System.Linq;
using UnityEngine;
using StarlightLab.VTS;

public class PlayerInputExample : MonoBehaviour
{
    void Update()
    {
        if (InputManager.Instance == null) return;

        // 讀取 game.config 中的靈敏度
        float sens = InputManager.Instance.sensitivity;

        // 查詢透過 `bind "w" "forward"` 綁定的動作
        var forward = InputManager.Instance.CurrentInputs
            .FirstOrDefault(x => x.act == "forward");

        bool isHoldingForward = forward != null &&
            (forward.parse == InputParse.Down || forward.parse == InputParse.Hold);

        if (isHoldingForward)
        {
            // 執行前進邏輯...
        }
    }
}
```

### `bind` 與 `unbind` 用法

這兩個指令由 `InputSetting` 註冊，既可寫在 **`game.config`** 中，也可於執行期直接在 **VTS Terminal** 輸入。在終端內執行後會立即呼叫 `Save()` 寫入設定檔。

**語法：**

```text
bind "<key>" "<action or command>"
unbind "<key>"
```

**範例：**

```text
// 移動與互動
bind "w" "forward"
bind "a" "left"
bind "s" "backward"
bind "d" "right"
bind "e" "use"

// 開關 VTS 終端
bind "`" "terminal"

// 綁定含參數的指令（巢狀引號請使用 \" 跳脫）
bind "1" "spawn Cube"
bind "2" "spawn \"Dummy/Cube\""

// 滑鼠按鍵
bind "mouse1" "fire"

// 重複綁定同一按鍵會覆蓋舊設定
bind "1" "spawn Sphere"

// 解除按鍵綁定
unbind "1"
```

### 支援的按鍵別名（`Keybind.cs`）

除了標準 Unity `KeyCode` 名稱（不分大小寫，如 `a`–`z`、`Space`、`F1`–`F12`）外，`Keybind` 亦支援常見的 Console 風格別名：

| 類別 | 支援別名 |
|---|---|
| 導覽與控制 | `esc`/`escape`、`space`、`enter`/`return`、`tab`、`backspace`/`bs`、`del`/`delete`、`ins`/`insert`、`home`、`end`、`pgup`/`pageup`、`pgdn`/`pagedown`、`capslock`、`numlock`、`scrolllock`、`print`、`pause` |
| 方向鍵 | `up`/`uparrow`、`down`/`downarrow`、`left`/`leftarrow`、`right`/`rightarrow` |
| 修飾鍵 | `shift`/`lshift`/`leftshift`、`rshift`/`rightshift`、`ctrl`/`control`/`lctrl`/`leftctrl`、`rctrl`/`rightctrl`、`alt`/`lalt`/`leftalt`、`ralt`/`rightalt` |
| 數字列與功能鍵 | `0`–`9`、`f1`–`f12` |
| 數字鍵盤 | `kp0`–`kp9` / `keypad0`–`keypad9`、`kp_enter`、`kp_plus`、`kp_minus`、`kp_multiply`、`kp_divide`、`kp_period` |
| 符號鍵 | `` ` ``/`~`/`backquote`/`tilde`、`-`、`=`、`[`、`]`、`\`、`;`、`'`、`,`、`.`、`/`（亦支援對應英文單字） |
| 滑鼠 | `mouse1`（左鍵）、`mouse2`（右鍵）、`mouse3`（中鍵） |

存檔時，`Keybind.ToConfigLine()` 會將 `KeyCode` 反向轉換為簡短別名（例如 `Alpha1` → `1`、`BackQuote` → `` ` ``），並自動將內部引號跳脫為 `\"`。

---

## VTS Terminal

終端系統由 `TerminalProcess`（指令派發與 Unity Log 擷取）、`PromptUI`（遊戲內介面）與 `InterfaceStatus`（游標與輸入狀態控制）共同組成。

### 功能特色

- **遊戲內介面（`PromptUI`）**：可捲動的 Log 輸出區、輸入欄、Enter／Close 按鈕，聚焦輸入欄時可直接按 Return 送出。
- **即時擷取 Unity Log**：訂閱 `Application.logMessageReceived`，直接於終端內顯示 `Debug.Log`、Warning、Error 與 Exception。
  - 顯示時間戳 `[HH:mm:ss:fff]`。
  - 依 Log 類型自動著色（Warning／Assert 為黃色，Error／Exception 為紅色）。
  - 支援前綴忽略清單（預設忽略 `"[OVR"`）。
  - 內建 5 ms 簡易節流，避免瞬間大量重複洗版。
- **引號感知拆解器（`ConfigLineTokenizer`）**：支援含空白的引號參數、`\"` 巢狀引號跳脫，以及 `//` 或 `#` 註解。
- **狀態與游標控制（`InterfaceStatus.Current`）**：
  - `Running`：鎖定游標（`CursorLockMode.Locked`），只有 `status == Running` 的指令可由按鍵綁定觸發。
  - `Pause`：解除游標鎖定（`CursorLockMode.None`），可由按鍵觸發 `Pause` 等級的指令（如 `terminal`）。
  - `Typing`：解除游標鎖定；選取輸入欄時自動切換，避免輸入中途誤觸 `terminal` 關閉視窗，並允許以 Return 送出指令。
  - 直接由 Prompt 送出指令（`isPrompt = true`）時會略過狀態限制。
- **動態指令註冊**：任何腳本皆可於執行期自由註冊／解除註冊自訂指令。

### 內建指令一覽

| 指令 | 最低狀態 | 註冊來源 | 說明 |
|---|---|---|---|
| `help` / `/help` / `/h` | `Running` | `TerminalProcess` | 列出所有含有 `helpLog` 說明的指令，以及目前的按鍵綁定。 |
| `clean` | `Running` | `PromptUI` | 清除 `PromptUI` 畫面上的 Log 文字。 |
| `terminal` | `Pause` | `PromptUI` | 開啟／關閉終端面板（`Typing` 狀態下略過）。 |
| `spawn <Primitive \| ResourcesPath>` | `Running` | `SpawnerProcess` | 生成 Unity `PrimitiveType`（不分大小寫）或透過 `Resources.Load<GameObject>(path)` 載入 Prefab。會從 `Camera.main` 向前射線偵測 5 公尺，擊中則放在 `hit.point + hit.normal * 0.5f`，否則放在前方 5 公尺處。 |
| `bind <key> <action>` | `Running` | `InputSetting` | 綁定按鍵至動作或指令並儲存 `game.config`。 |
| `unbind <key>` | `Running` | `InputSetting` | 解除按鍵綁定並儲存 `game.config`。 |
| `sensitivity <float>` | `Running` | `InputSetting` | 設定輸入靈敏度並儲存 `game.config`。 |
| `fov` / `fps_max` | `Running` | `GraphicSetting` | 開發中佔位指令（待 `GraphicSetting` 註冊進 `ConfigManager` 後啟用）。 |

### 註冊自訂指令範例

```csharp
using UnityEngine;
using StarlightLab.VTS;

public class DebugCheats : MonoBehaviour
{
    void OnEnable()
    {
        TerminalProcess.Instance?.Register(
            key: "echo",
            callback: args =>
            {
                if (args.Length > 1)
                    Debug.Log(args[1]);
                else
                    Debug.LogWarning("Usage: echo \"message\"");
            },
            status: InterfaceStatus.Status.Running,
            helpLog: "echo {message}    // 在終端印出訊息"
        );
    }

    void OnDisable()
    {
        TerminalProcess.Instance?.Unregister("echo");
    }
}
```

> 建議填入 `helpLog` 讓指令會自動出現在 `help` 清單中，並在物件停用或結束時記得呼叫 `Unregister`。

---

## ConfigManager 與新增 Setting 要點

`ConfigManager` 統一管理所有 `ISetting` 設定類別，負責查詢、套用設定行與生命週期清理。

### 運作方式

- `ConfigManager.Init()` 建立單例並將各設定模組加入 `_settings`（目前僅註冊 `new InputSetting()`）。
- `ConfigManager.Instance.GetSetting(string category, out ISetting setting)` 依 `Category` 字串查詢設定模組（例如 `"Input"`）。
- `ConfigManager.Instance.Mapping(string[] parts, ISetting setting)` 將拆解後的設定行交由 `setting.TryApply(parts)` 處理。
- `ConfigManager.Instance.Exit()`（於 `VTSMain.OnApplicationQuit()` 呼叫）會對所有已註冊的設定呼叫 `Dispose()` 並清空 `Instance`。

### 設定檔與備援機制

- **`game.config`**：預設外部設定檔，建議置於 Build 後的 `.exe` 同層（開發時可放專案根目錄）。
- **`Assets/VTS/Resources/game.txt`**：內建備援檔。當找不到外部 `game.config` 時會改由 `Resources.Load<TextAsset>("game")` 載入。由於 Unity 的 `Resources.Load` 不會將裸 `.config` 副檔名辨識為 `TextAsset`，因此保留為 `.txt`，**請勿刪除**。

**`game.config` 範例：**

```text
// 支援 // 與 # 註解
sensitivity 1
bind "w" "forward"
bind "a" "left"
bind "s" "backward"
bind "d" "right"
bind "e" "use"
bind "`" "terminal"
bind "1" "spawn Cube"
bind "2" "spawn Sphere"
```

### 新增 Setting 類別的檢查清單

之後擴充新設定群組（例如 `AudioSetting`、`GameplaySetting`，或完成 `GraphicSetting`）時，請留意以下要點：

1. **實作 `ISetting` 介面**（`Assets/VTS/Scripts/Settings/ISetting.cs`）：
   - `Category`：供 `ConfigManager.GetSetting(...)` 查詢用的唯一名稱。
   - `FilePath`：對應的設定檔路徑。
   - `Load()`：讀取檔案並使用 `ConfigLineTokenizer.Tokenize(line)` 拆解後呼叫 `TryApply(parts)`。
   - `TryApply(string[] parts)`：驗證並套用單行設定；若成功處理則回傳 `true`。
   - `Save()`：序列化目前數值寫回檔案（寫入前先確認資料夾存在）。
   - `Dispose()`：解除註冊所有由此設定註冊的終端指令。
2. **在 `ConfigManager.Init()` 中註冊實例**：
   ```csharp
   Instance._settings.Add(new AudioSetting());
   ```
   *（若也在 `ConfigManager` 加上對應屬性，記得一併賦值。）*
3. **正確推導 `FilePath`**：避免只靠相對路徑或 `Application.absoluteURL`。建議改用 `AppContext.BaseDirectory`（或退回 `Directory.GetParent(Application.dataPath)?.FullName`）、可寫入使用者設定則用 `Application.persistentDataPath`，Editor 環境下則使用專案根目錄。
4. **準備安全預設值**：找不到外部設定檔時，應透過 `Resources.Load<TextAsset>`（`.txt`）或預設數值維持正常運作。
5. **防禦性驗證與解析**：存取陣列前先檢查 `parts.Length`，解析數值優先使用 `float.TryParse`（跨語系發佈建議加上 `CultureInfo.InvariantCulture`），格式錯誤時輸出清楚的警告訊息。
6. **註冊／解除註冊對應指令**：在建構子中註冊終端指令並附上 `helpLog`，於執行期修改後呼叫 `TryApply(args)` 與 `Save()`，最後**務必在 `Dispose()` 中將該類別註冊的指令全部 `Unregister`**。
7. **共用現有解析與序列化工具**：統一沿用 `ConfigLineTokenizer`、`Keybind` 與 `Valuebind`，即可直接擁有引號、跳脫字元與註解支援。
8. **（選用）更新 Editor 檢視視窗**：若希望新設定的 `ValueBinds` 也能在 **Tools > VTS > Prompt & Binds** 顯示，請同步更新 `VTSTerminalConfigWindow.RefreshBinds()`。

---

## Editor 工具

所有編輯器視窗皆位於 **Tools > VTS** 選單下：

- **`Tools > VTS > Prompt & Binds`**：僅限 Play Mode 使用，可直接輸入 Prompt 執行指令（含 `Prompt` 核取方塊控制 `isPrompt`）並檢視目前的 `KeyBinds`／`ValueBinds`。
- **`Tools > VTS > Setup Checker`**：檢查 Input Backend 巨集、`VTSDefine.asmdef` 引用與 `VTS_INPUT_SYSTEM` 符號、場景 `EventSystem` UI 模組及設定檔／備援檔狀態。
- **`Tools > VTS > Reset Import Popup Flag`**：重設一次性匯入提醒旗標，讓 Setup Checker 下次重新自動開啟。

---

## 已知注意事項

使用或修改目前程式碼時可留意以下細節：

- **設定檔路徑**：`InputSetting.Load()` 與 `GraphicSetting.Load()` 目前以 `Path.Combine(Application.absoluteURL, ...)` 組成路徑；在桌面版 Build 與 Editor 中 `Application.absoluteURL` 通常為空字串，會變成單純相對路徑。`InputSetting` 內已有 `GetExeDirectoryConfigPath()` 輔助方法示範正確的 `AppContext.BaseDirectory`／`Application.dataPath` 推導方式。
- **`GraphicSetting` 仍為開發中（WIP）**：尚未加入 `ConfigManager.Init()`，且其 `TryApply` 目前誤以 `parts[1]`（而非 `parts[0]`）比對參數名稱。
- **`InputSetting.Dispose()`**：目前只取消註冊 `bind` 與 `unbind`，尚未取消註冊 `sensitivity`。
- **`unbind` 驗證**：目前直接呼叫 `Enum.Parse`，輸入不存在的按鍵名稱會拋出例外。
- **滑鼠滾輪別名**：`mwheelup` 與 `mwheeldown` 目前對應 `KeyCode.None`，`VTSInput` 尚未實作滾輪偵測。
- **倉庫內兩份 `game.config`**：專案根目錄的 `game.config` 包含 `sensitivity 1` 與 `bind "2" "spawn Sphere"`；`Assets/VTS/game.config` 則與 `Assets/VTS/Resources/game.txt` 內容一致。

---

## 外部資源與授權聲明（Fonts）

`Assets/VTS/Fonts/` 目錄下的字型為**第三方外部資源**，非本專案原創：

- **字型名稱：** **Conti Neue 2P**（version 1.0.1）
  - **作者：** Mptra（`t0kri` / `@t0klr`）— [l.t0kri.com](https://l.t0kri.com/) · [x.com/t0klr](https://x.com/t0klr)
  - **版權聲明：** © 2025, Mptra (`t0kri`)，保留字型名稱（Reserved Font Name）：`"Conti Neue"`
  - **基於字型：**
    - **Press Start 2P** — © 2012, CodeMan38（[Google Fonts](https://fonts.google.com/specimen/Press+Start+2P)）
    - **美咲ゴシック第2（Misaki Gothic Dai 2）** — © 2002–2021, horiharah（[littlelimit.net](http://littlelimit.net/misaki.htm)）
  - **授權條款：** [SIL Open Font License, Version 1.1（OFL-1.1）](http://scripts.sil.org/OFL)
  - **完整條款與說明：** 請參閱 [`OFL.txt`](Assets/VTS/Fonts/ContiNeue2P-otf-1.0.1/OFL.txt) 與 [`README.txt`](Assets/VTS/Fonts/ContiNeue2P-otf-1.0.1/README.txt)。
  - **再發佈提醒：** 若隨同專案或遊戲 Build 再發佈此字型，請務必保留 `OFL.txt` 與版權／署名聲明。

---

## 文件致謝

本 README 由 **Gemini**（透過 Antigravity）協助整理與撰寫。
