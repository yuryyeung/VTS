# VTS (Unity Terminal & Config System) — README

[中文](#中文) | [English](#English) | [日本語](#日本語)

---

## 中文

**VTS**（`StarlightLab.VTS`）是一套給 Unity 專案使用的執行期指令終端、設定檔解析與 Play Mode 編輯器工具，整合了 `VTSMain` 啟動流程、`ConfigManager` / `ISetting` 設定管理、`InputManager` 按鍵與數值綁定、`TerminalProcess` 指令系統與 `PromptUI` 介面。

### 目錄結構

* `VTSMain.cs`：VTS 入口與生命週期協調
* `Editor/`：`VTSTerminalConfigWindow.cs`（Play Mode 用的 Prompt 執行與 Bind 檢視視窗）與 `VTSEditorDefine.asmdef`
* `Scripts/`：`ConfigManager.cs`、`ConfigLineTokenizer.cs`、`InputManager.cs`、`SpawnerProcess.cs`、`TerminalProcess.cs`、`VTSDefine.asmdef`
* `Scripts/Parameters/`：`InterfaceStatus.cs`、`Keybind.cs`、`Valuebind.cs`
* `Scripts/Settings/`：`ISetting.cs`、`InputSetting.cs`、`GraphicSetting.cs`
* `Scripts/UI/`：`PromptUI.cs`、`VInputField.cs`
* `game.config`：預設設定檔（可作為格式參考，或直接複製到 Build 輸出目錄使用）
* `Resources/game.txt`：內建預設備援檔（供 `Resources.Load` 使用，**不建議移除**）
* `Fonts/`、`logo.png`、`VTS.prefab`：字型、品牌圖示與預製件



### 設定檔與預設檔案

* **`VTS/game.config`**：預設設定檔，可直接參考或複製到發佈版 `.exe` 同一層使用。
* **`Resources/game.txt`**：內建預設備援檔（`Resources.Load` 不吃裸 `.config` 副檔名，因此保留為 `.txt`），**不建議移除**，確保找不到外部設定檔時仍有安全預設值。



### 設定檔語法

支援引號感知拆解、`//` 或 `#` 註解與 `\"` 巢狀引號跳脫：

```text
bind "1" "spawn \"Dummy/Cube\""
unbind "1"
sensitivity 2.5
sv_cheats 1

```

* **按鍵還原與綁定**：支援透過 **`bind`** 與 **`unbind`** 指令動態綁定／解除綁定按鍵；存檔還原時，`Keybind` 會將 `KeyCode` 反向映射並跳脫為設定檔格式（例如 `bind "1" "..."`）。


### 外部資源與授權聲明（Fonts）

本專案 `Fonts/` 目錄下的字型為外部取得，非本專案原創：

* **字型名稱**：Conti Neue 2P (v1.0.1)，由 Mptra (`@t0klr`) 製作，基於 Press Start 2P（CodeMan38）與美咲ゴシック第2（horiharah）。


* **授權條款**：SIL Open Font License, Version 1.1（OFL-1.1）；詳細版權聲明、保留字型名稱與完整條款請參閱 `Fonts/ContiNeue2P-otf-1.0.1/README.txt` 與 `Fonts/ContiNeue2P-otf-1.0.1/OFL.txt`。


* **再發佈提醒**：若隨同專案或 Build 再發佈，請務必保留 `OFL.txt` 與授權聲明。


### 使用方式

1. **啟動與 UI**：將 `VTS.prefab` 或 `VTSMain` 納入場景啟動流程；遊戲內可透過 `PromptUI` 輸入指令，並使用 `help`、`clean`、`terminal`、`bind`、`unbind` 等指令。


2. **Play Mode Editor 工具**：在 Unity 開啟 **Tools > VTS > Prompt & Binds**（僅限 Play Mode），輸入 Prompt 直接執行並檢視目前的 KeyBinds / ValueBinds 數量與項目。
3. **Assembly Definition**：`Editor/VTSEditorDefine.asmdef` 需引用 `Scripts/VTSDefine.asmdef` 以存取 `StarlightLab.VTS` 型別。



### 已知注意事項

* 若要將外部 `game.config` 放在 Build 後的 `.exe` 同層，請使用 `AppContext.BaseDirectory` 或 `Application.dataPath` 推導路徑，避免單靠相對路徑 `"game.config"`。


---

## English

**VTS** (`StarlightLab.VTS`) is a Unity runtime command terminal, config parser, and Play Mode editor utility combining `VTSMain` initialization, `ConfigManager` / `ISetting` configuration, `InputManager` bindings, `TerminalProcess` command dispatch, and `PromptUI`.

### Project Layout

* `VTSMain.cs`: Entry point and lifecycle coordinator
* `Editor/`: `VTSTerminalConfigWindow.cs` (Play Mode prompt runner and bind inspector) and `VTSEditorDefine.asmdef`
* `Scripts/`: `ConfigManager.cs`, `ConfigLineTokenizer.cs`, `InputManager.cs`, `SpawnerProcess.cs`, `TerminalProcess.cs`, `VTSDefine.asmdef`
* `Scripts/Parameters/`: `InterfaceStatus.cs`, `Keybind.cs`, `Valuebind.cs`
* `Scripts/Settings/`: `ISetting.cs`, `InputSetting.cs`, `GraphicSetting.cs`
* `Scripts/UI/`: `PromptUI.cs`, `VInputField.cs`
* `game.config`: Default config file (use as a reference or copy directly for deployment)
* `Resources/game.txt`: Built-in fallback asset for `Resources.Load` (**do not remove**)
* `Fonts/`, `logo.png`, `VTS.prefab`: Typography, logo asset, and prefab



### Config Files & Defaults

* **`VTS/game.config`**: Default config file for reference or direct copying next to the built `.exe`.
* **`Resources/game.txt`**: Built-in fallback asset (`Resources.Load` does not support bare `.config` extensions), **recommended to keep** so a safe default exists when no external config is found.



### Config Syntax

Supports quote-aware tokenization, `//` or `#` comments, and `\"` escaped nested quotes:

```text
bind "1" "spawn \"Dummy/Cube\""
unbind "1"
sensitivity 2.5
sv_cheats 1

```

* **Keybind Restoration & Binding**: Use **`bind`** and **`unbind`** commands to bind/unbind keys at runtime. When saving or reverting, `Keybind` maps `KeyCode` back to custom key names and escapes nested quotes into config lines.



### External Assets & Attribution (Fonts)

Fonts under `Fonts/` are third-party / external assets, not created as part of this codebase:

* **Font**: Conti Neue 2P (v1.0.1) by Mptra (`@t0klr`), based on Press Start 2P (CodeMan38) and Misaki Gothic 2nd (horiharah).


* **License**: SIL Open Font License, Version 1.1 (OFL-1.1). See `Fonts/ContiNeue2P-otf-1.0.1/README.txt` and `Fonts/ContiNeue2P-otf-1.0.1/OFL.txt` for copyright notices, reserved font names, and full terms.


* **Redistribution**: Keep `OFL.txt` and attribution notices intact when redistributing with builds or packages.


### Usage

1. **Runtime & UI**: Wire `VTS.prefab` or `VTSMain` into startup; run commands via `PromptUI` (including `help`, `clean`, `terminal`, `bind`, `unbind`).


2. **Play Mode Editor Window**: Open **Tools > VTS > Prompt & Binds** during Play Mode to execute prompts and inspect active KeyBinds / ValueBinds.
3. **Assembly References**: Ensure `Editor/VTSEditorDefine.asmdef` references `Scripts/VTSDefine.asmdef` to access `StarlightLab.VTS` types.



### Notes & Caveats

* To locate `game.config` next to a built `.exe`, resolve from `AppContext.BaseDirectory` or `Application.dataPath` rather than relying on a bare relative path `"game.config"`.


---

## 日本語

**VTS**（`StarlightLab.VTS`）は、Unity 向けのランタイムコマンド端末、設定ファイルパーサー、および Play Mode 用エディタツールです。`VTSMain`、`ConfigManager` / `ISetting`、`InputManager`、`TerminalProcess`、`PromptUI` を統合しています。

### ディレクトリ構成

* `VTSMain.cs`：エントリーポイントとライフサイクル制御
* `Editor/`：`VTSTerminalConfigWindow.cs`（Play Mode 用のプロンプト実行・Bind 確認ウィンドウ）、`VTSEditorDefine.asmdef`
* `Scripts/`：`ConfigManager.cs`、`ConfigLineTokenizer.cs`、`InputManager.cs`、`SpawnerProcess.cs`、`TerminalProcess.cs`、`VTSDefine.asmdef`
* `Scripts/Parameters/`：`InterfaceStatus.cs`、`Keybind.cs`、`Valuebind.cs`
* `Scripts/Settings/`：`ISetting.cs`、`InputSetting.cs`、`GraphicSetting.cs`
* `Scripts/UI/`：`PromptUI.cs`、`VInputField.cs`
* `game.config`：デフォルト設定ファイル（参考用、またはそのままコピーして利用可能）
* `Resources/game.txt`：`Resources.Load` 用の内蔵フォールバック（**削除非推奨**）
* `Fonts/`、`logo.png`、`VTS.prefab`：フォント、ロゴ、プレハブ



### 設定ファイルとデフォルト

* **`VTS/game.config`**：デフォルト設定ファイル。参考用、またはビルド後の `.exe` と同じ階層にそのままコピーして使えます。
* **`Resources/game.txt`**：内蔵フォールバック（`Resources.Load` は `.config` 拡張子を扱えないため `.txt` で保持）。外部設定が見つからない場合に備え、**削除せず残すことを推奨**します。



### 設定ファイル構文

引用符を考慮したトークン分割、`//` / `#` コメント、`\"` によるネスト引用符のエスケープに対応します。

```text
bind "1" "spawn \"Dummy/Cube\""
unbind "1"
sensitivity 2.5
sv_cheats 1

```

* **キーバインドの復元・管理**：**`bind`** と **`unbind`** コマンドで実行時にキーの割り当て・解除を行います。保存・復元時は、`Keybind` が `KeyCode` をカスタムキー名へ逆変換し、エスケープ処理を行って設定行へ戻します。



### 外部アセットとライセンス表記（Fonts）

`Fonts/` 配下のフォントは外部から取得したものであり、本ツール独自の制作物ではありません。

* **フォント**：Conti Neue 2P（v1.0.1）、制作：Mptra（`@t0klr`）、Press Start 2P（CodeMan38）および美咲ゴシック第2（horiharah）ベース。


* **ライセンス**：SIL Open Font License, Version 1.1（OFL-1.1）。著作権表示、予約フォント名、全文は `Fonts/ContiNeue2P-otf-1.0.1/README.txt` および `Fonts/ContiNeue2P-otf-1.0.1/OFL.txt` を参照してください。


* **再配布時の注意**：ビルドやパッケージに同梱して再配布する場合は、`OFL.txt` とライセンス表記を必ず保持してください。


### 使い方

1. **実行時と UI**：`VTS.prefab` または `VTSMain` を起動フローへ組み込み、`PromptUI` から `help`、`clean`、`terminal`、`bind`、`unbind` などのコマンドを実行します。


2. **Play Mode エディタツール**：Play Mode 中に **Tools > VTS > Prompt & Binds** を開き、プロンプト実行と KeyBinds / ValueBinds の確認を行います。
3. **アセンブリ参照**：`Editor/VTSEditorDefine.asmdef` から `Scripts/VTSDefine.asmdef` を参照してください。



### 注意点

* ビルド後の `.exe` と同じ階層に `game.config` を置く場合は、相対パス `"game.config"` ではなく、`AppContext.BaseDirectory` や `Application.dataPath` からパスを解決してください。