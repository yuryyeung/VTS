<p align="center">
  <img src="Assets/VTS/logo.png" width="96" alt="VTS Logo" />
</p>

# VTS — Unity Terminal & Config System

**VTS**（`StarlightLab.VTS`）は、Unity 向けの軽量なランタイムコマンド端末、設定ファイルパーサー、入力バインド層、および Play Mode 用エディタツールです。

**Valve** のゲーム作品や **Doom** などに内蔵されている開発者コンソール（Developer Console）に着想を得て制作しました。開発中のデバッグでは、ログ確認・値の調整・キーバインド変更・テスト用オブジェクトの生成を手早く行えることが非常に重要なため自作したもので、現在は制作中の **Backrooms** プロジェクトで使用しています。

> **言語:** [English](readme.md) | [繁體中文](README.zh-TW.md) | **日本語**

---

## 目次

- [ディレクトリ構成](#ディレクトリ構成)
- [はじめに](#はじめに)
- [InputManager（`bind` / `unbind`）](#inputmanagerbind--unbind)
- [VTS Terminal](#vts-terminal)
- [ConfigManager と新しい Setting の追加ポイント](#configmanager-と新しい-setting-の追加ポイント)
- [Editor ツール](#editor-ツール)
- [既知の注意点](#既知の注意点)
- [外部アセットとライセンス表記（Fonts）](#外部アセットとライセンス表記fonts)
- [ドキュメント謝辞](#ドキュメント謝辞)

---

## ディレクトリ構成

```text
Assets/VTS/
├── VTS.prefab                        # VTSMain と PromptUI を含むそのまま使えるプレハブ
├── VTSMain.cs                        # エントリーポイントとライフサイクル制御
├── logo.png                          # VTS ロゴ
├── game.config                       # デフォルト設定ファイル（ビルド後の .exe 同階層に配置可能）
├── Resources/
│   └── game.txt                      # Resources.Load 用の内蔵フォールバック（削除非推奨）
├── Fonts/
│   └── ContiNeue2P-otf-1.0.1/        # サードパーティ製ビットマップフォントと OFL-1.1 ライセンス
├── Editor/
│   ├── VTSEditorDefine.asmdef        # Editor アセンブリ定義 (StarlightLab.VTS.Editor)
│   ├── VTSImportPopup.cs             # インポート後に一度だけ Setup Checker を開く処理
│   ├── VTSSetupChecker.cs            # Input バックエンド・asmdef・EventSystem・設定確認ウィンドウ
│   └── VTSTerminalConfigWindow.cs    # Play Mode 用プロンプト実行・Bind 確認ウィンドウ
└── Scripts/
    ├── VTSDefine.asmdef              # Runtime アセンブリ定義 (StarlightLab.VTS)
    ├── ConfigManager.cs              # ISetting カテゴリ管理とライフサイクル制御
    ├── ConfigLineTokenizer.cs        # 引用符・コメント・エスケープ対応トークナイザ
    ├── InputManager.cs               # キーバインド監視・InputParse 追跡・コマンド実行
    ├── VTSInput.cs                   # 旧 Input Manager / 新 Input System 抽象化層
    ├── TerminalProcess.cs            # コマンド登録・実行・Unity ログ取得
    ├── SpawnerProcess.cs             # 組み込み `spawn` コマンド（Primitive / Resources プレハブ）
    ├── Parameters/
    │   ├── InterfaceStatus.cs        # UI / カーソル状態管理 (Running / Pause / Typing)
    │   ├── Keybind.cs                # キー名マッピング・エスケープ・設定行変換
    │   └── Valuebind.cs              # float パラメータレコード・設定行変換
    ├── Settings/
    │   ├── ISetting.cs               # 拡張可能な設定カテゴリ用インターフェース
    │   ├── InputSetting.cs           # キーバインドと感度設定（`game.config`）
    │   └── GraphicSetting.cs         # グラフィック設定用の開発中雛形（`graphics.config`）
    └── UI/
        ├── PromptUI.cs               # ゲーム内端末パネル・ログビューア
        └── VInputField.cs            # onSelect / onDeselect を通知する InputField 拡張
```

---

## はじめに

1. **起動シーンに `VTS.prefab` を配置**します（または `VTSMain` をアタッチし、`PromptUI` を割り当ててください）。`VTSMain` は `DontDestroyOnLoad` を適用し、`Awake()` で次の順に初期化します。
   1. `TerminalProcess.Init()`
   2. `_promptUI.LoadUI()`（`_isDefaultActive` に応じて表示状態を設定）
   3. `ConfigManager.Init()`
   4. `SpawnerProcess.Init()`
   5. `InputManager.Init()`
2. **Setup Checker を実行**します（**Tools > VTS > Setup Checker**）。初回インポート時にも自動で一度開き、以下を確認できます。
   - 有効な Input Backend（旧 Input Manager、新 Input System Package、または両方）
   - `VTSDefine.asmdef` の `Unity.InputSystem` 参照と `VTS_INPUT_SYSTEM` シンボル（新 Input System 有効時）
   - シーン内の `EventSystem` と対応する UI 入力モジュール（`InputSystemUIInputModule` / `StandaloneInputModule`）
   - `Assets/VTS/game.config` と `Assets/VTS/Resources/game.txt` の存在確認
3. **`game.config` を編集**してデフォルト設定を調整します（`Assets/VTS/Resources/game.txt` はフォールバックとして残してください）。
4. **Play Mode で `` ` ``（バッククォート）を押す**と、デフォルト設定では端末 UI を開閉できます。

> **Assembly Definition:** 自作の `.asmdef` から VTS を利用する場合は、`StarlightLab.VTS`（`Assets/VTS/Scripts/VTSDefine.asmdef`）への参照を追加してください。

---

## InputManager（`bind` / `unbind`）

`InputManager` は、設定ファイルのキーバインドとゲームプレイ処理・端末コマンドを接続します。

### 仕組み

- `InputManager.Init()` は `ConfigManager.Instance` から `"Input"` カテゴリ（`InputSetting`）を取得し、`inputSetting.KeyBinds` と `inputSetting.Sensitivity` の参照を保持します。
- 毎フレーム、`VTSMain.Update()` から `InputManager.Instance.Run()` が呼ばれます。
- 入力取得は `VTSInput` 経由で行われ、以下に対応します。
  - **旧 Input Manager**（`ENABLE_LEGACY_INPUT_MANAGER`）
  - **新 Input System**（`ENABLE_INPUT_SYSTEM && VTS_INPUT_SYSTEM`）
  - **両方同時有効**
- 各アクションの状態は `InputManager.Instance.CurrentInputs`（`List<ActParam>`）に保持されます。
  - `act`（`string`）：割り当てられたアクション名／コマンド名
  - `parse`（`InputParse`）：`None` / `Down` / `Hold` / `Up`
  - `value`（`float`）：`Keybind` から引き継がれる任意値
- 割り当てキーが `InputParse.Down` になった際、`TerminalProcess.Instance.Contains(act)` が `true` ならそのコマンドを自動実行します（例：`` ` `` で `terminal`、`1` で `spawn Cube`）。

### ゲームコードから入力を読む例

```csharp
using System.Linq;
using UnityEngine;
using StarlightLab.VTS;

public class PlayerInputExample : MonoBehaviour
{
    void Update()
    {
        if (InputManager.Instance == null) return;

        // game.config の感度値を取得
        float sens = InputManager.Instance.sensitivity;

        // `bind "w" "forward"` で割り当てたアクションを取得
        var forward = InputManager.Instance.CurrentInputs
            .FirstOrDefault(x => x.act == "forward");

        bool isHoldingForward = forward != null &&
            (forward.parse == InputParse.Down || forward.parse == InputParse.Hold);

        if (isHoldingForward)
        {
            // 前進処理...
        }
    }
}
```

### `bind` と `unbind` の使い方

どちらのコマンドも `InputSetting` が登録しており、**`game.config`** 内での記述と、実行中の **VTS Terminal** からの直接入力の両方に対応します。端末から実行した場合は即座に `Save()` が呼ばれます。

**構文:**

```text
bind "<key>" "<action or command>"
unbind "<key>"
```

**使用例:**

```text
// 移動・インタラクト
bind "w" "forward"
bind "a" "left"
bind "s" "backward"
bind "d" "right"
bind "e" "use"

// VTS 端末の開閉
bind "`" "terminal"

// 引数付きコマンド（ネストした引用符は \" でエスケープ）
bind "1" "spawn Cube"
bind "2" "spawn \"Dummy/Cube\""

// マウスボタン
bind "mouse1" "fire"

// 同じキーへ再バインドすると既存の割り当てを上書き
bind "1" "spawn Sphere"

// キーバインド解除
unbind "1"
```

### 対応キー別名（`Keybind.cs`）

通常の Unity `KeyCode` 名（大文字・小文字を区別しない：`a`–`z`、`Space`、`F1`–`F12` など）に加え、コンソール風の別名にも対応しています。

| カテゴリ | 対応別名 |
|---|---|
| ナビゲーション・制御 | `esc`/`escape`, `space`, `enter`/`return`, `tab`, `backspace`/`bs`, `del`/`delete`, `ins`/`insert`, `home`, `end`, `pgup`/`pageup`, `pgdn`/`pagedown`, `capslock`, `numlock`, `scrolllock`, `print`, `pause` |
| 矢印キー | `up`/`uparrow`, `down`/`downarrow`, `left`/`leftarrow`, `right`/`rightarrow` |
| 修飾キー | `shift`/`lshift`/`leftshift`, `rshift`/`rightshift`, `ctrl`/`control`/`lctrl`/`leftctrl`, `rctrl`/`rightctrl`, `alt`/`lalt`/`leftalt`, `ralt`/`rightalt` |
| 数字・ファンクション | `0`–`9`, `f1`–`f12` |
| テンキー | `kp0`–`kp9` / `keypad0`–`keypad9`, `kp_enter`, `kp_plus`, `kp_minus`, `kp_multiply`, `kp_divide`, `kp_period` |
| 記号 | `` ` ``/`~`/`backquote`/`tilde`, `-`, `=`, `[`, `]`, `\`, `;`, `'`, `,`, `.`, `/`（英単語名も対応） |
| マウス | `mouse1`（左）, `mouse2`（右）, `mouse3`（中） |

保存時は、`Keybind.ToConfigLine()` が `KeyCode` を短い別名（例：`Alpha1` → `1`、`BackQuote` → `` ` ``）へ逆変換し、内部の引用符を `\"` にエスケープします。

---

## VTS Terminal

端末機能は `TerminalProcess`（コマンド実行・Unity ログ取得）、`PromptUI`（ゲーム内オーバーレイ）、`InterfaceStatus`（カーソル・入力状態制御）で構成されています。

### 主な機能

- **ゲーム内オーバーレイ（`PromptUI`）**：スクロール可能なログ出力、入力欄、Enter／Close ボタンを備え、フォーカス中は Return キーで送信できます。
- **Unity ログミラーリング**：`Application.logMessageReceived` を購読し、`Debug.Log`・Warning・Error・Exception を端末上に表示します。
  - タイムスタンプ `[HH:mm:ss:fff]` 付与
  - ログ種別ごとの色分け（Warning／Assert は黄、Error／Exception は赤）
  - 先頭文字列による無視フィルタ（初期値は `"[OVR"`）
  - 連続ログのフラッドを防ぐ 5 ms の簡易スロットル
- **引用符対応トークナイザ（`ConfigLineTokenizer`）**：空白を含む引用符文字列、`\"` エスケープ、`//` および `#` コメントに対応します。
- **状態・カーソル管理（`InterfaceStatus.Current`）**：
  - `Running`：カーソルを**ロック**（`CursorLockMode.Locked`）。`status == Running` のコマンドのみキーバインドから実行可能。
  - `Pause`：カーソルを**アンロック**（`CursorLockMode.None`）。`terminal` など `Pause` レベルまでのコマンドをキーバインドから実行可能。
  - `Typing`：カーソルを**アンロック**。入力欄選択時に遷移し、入力中に `terminal` が閉じてしまうのを防ぎます。Return でコマンド送信できます。
  - プロンプトから直接送信した場合（`isPrompt = true`）は状態制限をバイパスします。
- **動的コマンド登録**：任意のスクリプトから実行時にコマンドを追加／解除できます。

### 組み込みコマンド一覧

| コマンド | 最低状態 | 登録元 | 説明 |
|---|---|---|---|
| `help` / `/help` / `/h` | `Running` | `TerminalProcess` | `helpLog` が設定されたコマンド一覧と現在のキーバインドを表示します。 |
| `clean` | `Running` | `PromptUI` | `PromptUI` 上のログ表示を消去します。 |
| `terminal` | `Pause` | `PromptUI` | 端末パネルを開閉します（`Typing` 中は無視）。 |
| `spawn <Primitive \| ResourcesPath>` | `Running` | `SpawnerProcess` | Unity の `PrimitiveType`（大小文字不問）または `Resources.Load<GameObject>(path)` のプレハブを生成します。`Camera.main` 正面 5 m のレイキャスト結果（`hit.point + hit.normal * 0.5f`）、当たらない場合は前方 5 m に配置します。 |
| `bind <key> <action>` | `Running` | `InputSetting` | キーをアクション／コマンドに割り当てて `game.config` に保存します。 |
| `unbind <key>` | `Running` | `InputSetting` | キーバインドを解除して `game.config` に保存します。 |
| `sensitivity <float>` | `Running` | `InputSetting` | 入力感度を変更して `game.config` に保存します。 |
| `fov` / `fps_max` | `Running` | `GraphicSetting` | 開発中の仮コマンド（`GraphicSetting` を `ConfigManager` に登録するまで無効）。 |

### カスタムコマンド登録の例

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
            helpLog: "echo {message}    // コンソールにメッセージを表示"
        );
    }

    void OnDisable()
    {
        TerminalProcess.Instance?.Unregister("echo");
    }
}
```

> `help` に表示させたい場合は `helpLog` を指定し、オブジェクト無効化・終了時には必ず `Unregister` してください。

---

## ConfigManager と新しい Setting の追加ポイント

`ConfigManager` はすべての `ISetting` カテゴリを管理し、検索・設定行マッピング・破棄を統括します。

### 仕組み

- `ConfigManager.Init()` でシングルトンを生成し、各設定モジュールを `_settings` に登録します（現在は `new InputSetting()` のみ）。
- `ConfigManager.Instance.GetSetting(string category, out ISetting setting)` で `Category` 名（例：`"Input"`）から取得できます。
- `ConfigManager.Instance.Mapping(string[] parts, ISetting setting)` はトークン分割済みの行を `setting.TryApply(parts)` へ渡します。
- `ConfigManager.Instance.Exit()`（`VTSMain.OnApplicationQuit()` から呼び出し）は全設定の `Dispose()` を呼び、`Instance` をクリアします。

### 設定ファイルとフォールバック

- **`game.config`**：ビルド後の `.exe` と同じ階層に配置する想定のデフォルト設定ファイルです（開発時はプロジェクトルートに配置可）。
- **`Assets/VTS/Resources/game.txt`**：外部 `game.config` が見つからない場合に `Resources.Load<TextAsset>("game")` で読み込む内蔵フォールバックです。Unity の `Resources.Load` は裸の `.config` 拡張子を `TextAsset` として扱えないため `.txt` 形式で保持しています。**削除しないことを推奨します。**

**`game.config` の例:**

```text
// // や # でコメントが書けます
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

### 新しい Setting を追加するときのチェックリスト

今後 `AudioSetting`・`GameplaySetting` の追加や `GraphicSetting` の完成を行う際は、以下のポイントを押さえてください。

1. **`ISetting` を実装**（`Assets/VTS/Scripts/Settings/ISetting.cs`）：
   - `Category`：`ConfigManager.GetSetting(...)` 用の固有カテゴリ名
   - `FilePath`：対象の設定ファイルパス
   - `Load()`：ファイルを行ごとに読み込み、`ConfigLineTokenizer.Tokenize(line)` してから `TryApply(parts)` に渡す
   - `TryApply(string[] parts)`：検証と適用を行い、処理できたら `true` を返す
   - `Save()`：現在値を保存（書き込み前に親ディレクトリの存在を確認）
   - `Dispose()`：この設定が登録した全コマンドを `Unregister`
2. **`ConfigManager.Init()` に登録**：
   ```csharp
   Instance._settings.Add(new AudioSetting());
   ```
   *（型付きプロパティを公開する場合はここでも代入します）*
3. **`FilePath` を安全に解決**：相対パスや `Application.absoluteURL` に依存せず、`AppContext.BaseDirectory`（または `Directory.GetParent(Application.dataPath)?.FullName`）、ユーザー書き込み用なら `Application.persistentDataPath`、Editor 下ではプロジェクトルートから算出してください。
4. **フォールバックを用意**：外部設定ファイルがない場合でも安全に動くよう、`Resources.Load<TextAsset>`（`.txt`）や既定値を用意します。
5. **入力検証とパースを丁寧に行う**：インデックス参照前に `parts.Length` を確認し、数値変換には `float.TryParse`（ロケール対策に `CultureInfo.InvariantCulture` 推奨）を使用し、不正時は警告ログを出します。
6. **対応コマンドの登録と解除**：コンストラクタで `helpLog` 付きでコマンド登録し、実行時変更後に `TryApply(args)` と `Save()` を呼び出し、**`Dispose()` ですべて `Unregister`** します。
7. **既存ヘルパーを再利用**：`ConfigLineTokenizer`、`Keybind`、`Valuebind` を使えば、引用符・エスケープ・コメント対応の構文を統一できます。
8. **（任意）Editor ウィンドウ対応**：新しい設定の `ValueBinds` を **Tools > VTS > Prompt & Binds** に表示したい場合は `VTSTerminalConfigWindow.RefreshBinds()` を更新してください。

---

## Editor ツール

すべてのエディタウィンドウは **Tools > VTS** メニューにあります。

- **`Tools > VTS > Prompt & Binds`**：Play Mode 専用。プロンプト実行（`Prompt` トグルで `isPrompt` 切替）と現在の `KeyBinds` / `ValueBinds` 確認ができます。
- **`Tools > VTS > Setup Checker`**：Input Backend 定義、`VTSDefine.asmdef` 参照と `VTS_INPUT_SYSTEM` シンボル、シーンの `EventSystem` UI モジュール、設定・フォールバックファイルを確認します。
- **`Tools > VTS > Reset Import Popup Flag`**：初回インポート時のポップアップ表示フラグをリセットします。

---

## 既知の注意点

現在のコードベースを扱う際に把握しておきたい点です。

- **設定ファイルパス解決**：`InputSetting.Load()` と `GraphicSetting.Load()` は現在 `Path.Combine(Application.absoluteURL, ...)` でパスを生成しています。デスクトップビルドや Editor では通常空文字のため、裸の相対パスになります。`InputSetting` 内に `AppContext.BaseDirectory` / `Application.dataPath` を使う `GetExeDirectoryConfigPath()` ヘルパーが実装済みです。
- **`GraphicSetting` は開発中（WIP）**：`ConfigManager.Init()` にまだ登録されておらず、`TryApply` 内のパラメータ検索も現在 `parts[0]` ではなく `parts[1]` を参照しています。
- **`InputSetting.Dispose()`**：現在 `bind` と `unbind` のみ解除しており、`sensitivity` の解除が抜けています。
- **`unbind` の検証**：`Enum.Parse` を直接呼んでいるため、存在しないキー名を渡すと例外が発生します。
- **マウスホイール別名**：`mwheelup` / `mwheeldown` は `KeyCode.None` にマップされており、`VTSInput` では未対応です。
- **リポジトリ内の2つの `game.config`**：プロジェクトルートの `game.config` には `sensitivity 1` と `bind "2" "spawn Sphere"` が含まれており、`Assets/VTS/game.config` は `Assets/VTS/Resources/game.txt` と同内容です。

---

## 外部アセットとライセンス表記（Fonts）

`Assets/VTS/Fonts/` 配下のフォントは**サードパーティ製の外部アセット**であり、本プロジェクトのオリジナル制作物ではありません。

- **フォント名:** **Conti Neue 2P**（version 1.0.1）
  - **制作:** Mptra（`t0kri` / `@t0klr`）— [l.t0kri.com](https://l.t0kri.com/) · [x.com/t0klr](https://x.com/t0klr)
  - **著作権:** © 2025, Mptra (`t0kri`), 予約フォント名（Reserved Font Name）：`"Conti Neue"`
  - **ベースフォント:**
    - **Press Start 2P** — © 2012, CodeMan38（[Google Fonts](https://fonts.google.com/specimen/Press+Start+2P)）
    - **美咲ゴシック第2（Misaki Gothic Dai 2）** — © 2002–2021, horiharah（[littlelimit.net](http://littlelimit.net/misaki.htm)）
  - **ライセンス:** [SIL Open Font License, Version 1.1（OFL-1.1）](http://scripts.sil.org/OFL)
  - **詳細・全文:** [`OFL.txt`](Assets/VTS/Fonts/ContiNeue2P-otf-1.0.1/OFL.txt) および [`README.txt`](Assets/VTS/Fonts/ContiNeue2P-otf-1.0.1/README.txt) をご覧ください。
  - **再配布時の注意:** 本フォントをプロジェクトやビルドに同梱して再配布する場合は、`OFL.txt` と著作権・ライセンス表記を必ず保持してください。

---

## ドキュメント謝辞

本 README は **Gemini**（Antigravity 経由）の協力を得て作成しました。
