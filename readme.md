<p align="center">
  <img src="Assets/VTS/logo.png" width="96" alt="VTS Logo" />
</p>

# VTS — Unity Terminal & Config System

**VTS** (`StarlightLab.VTS`) is a lightweight runtime command terminal, config parser, input-binding layer, and Play Mode editor utility for Unity.

It was inspired by the built-in developer consoles found in classic **Valve** titles and **Doom**. Having a fast, reliable way to inspect logs, tweak values, bind actions, and spawn test objects at runtime is invaluable during development — VTS was built for that purpose and is currently used in my **Backrooms** project.

> **Language:** **English** | [繁體中文](README.zh-TW.md) | [日本語](README.ja.md)

---

## Table of Contents

- [Project Structure](#project-structure)
- [Getting Started](#getting-started)
- [InputManager (`bind` & `unbind`)](#inputmanager-bind--unbind)
- [VTS Terminal](#vts-terminal)
- [ConfigManager & Adding New Settings](#configmanager--adding-new-settings)
- [Editor Utilities](#editor-utilities)
- [Known Notes & Caveats](#known-notes--caveats)
- [Third-Party Assets & Attribution](#third-party-assets--attribution)
- [Documentation Credit](#documentation-credit)

---

## Project Structure

```text
Assets/VTS/
├── VTS.prefab                        # Drop-in prefab with VTSMain & PromptUI
├── VTSMain.cs                        # Entry point and lifecycle coordinator
├── logo.png                          # VTS logo
├── game.config                       # Default config template (copy next to your build .exe)
├── Resources/
│   └── game.txt                      # Built-in fallback config for Resources.Load (do not remove)
├── Fonts/
│   └── ContiNeue2P-otf-1.0.1/        # Third-party bitmap font + OFL-1.1 license
├── Editor/
│   ├── VTSEditorDefine.asmdef        # Editor assembly definition (StarlightLab.VTS.Editor)
│   ├── VTSImportPopup.cs             # One-time setup checker popup on import
│   ├── VTSSetupChecker.cs            # Input backend, asmdef, EventSystem & config validator
│   └── VTSTerminalConfigWindow.cs    # Play Mode prompt runner & bind inspector
└── Scripts/
    ├── VTSDefine.asmdef              # Runtime assembly definition (StarlightLab.VTS)
    ├── ConfigManager.cs              # Manages ISetting categories and lifecycle
    ├── ConfigLineTokenizer.cs        # Quote-aware parser with comment & escape support
    ├── InputManager.cs               # Polls keybinds, tracks InputParse states, triggers commands
    ├── VTSInput.cs                   # Abstraction over Legacy & New Input System
    ├── TerminalProcess.cs            # Command registry, dispatcher & Unity log capture
    ├── SpawnerProcess.cs             # Built-in `spawn` command for primitives & Resources prefabs
    ├── Parameters/
    │   ├── InterfaceStatus.cs        # UI/cursor mode state (Running / Pause / Typing)
    │   ├── Keybind.cs                # Key name mapping, escaping & config serialization
    │   └── Valuebind.cs              # Float parameter record & config serialization
    ├── Settings/
    │   ├── ISetting.cs               # Interface for pluggable config categories
    │   ├── InputSetting.cs           # Keybinds & mouse sensitivity (`game.config`)
    │   └── GraphicSetting.cs         # WIP scaffold for graphics settings (`graphics.config`)
    └── UI/
        ├── PromptUI.cs               # In-game terminal panel & log viewer
        └── VInputField.cs            # InputField subclass emitting onSelect / onDeselect
```

---

## Getting Started

1. **Add `VTS.prefab` to your startup scene** (or attach `VTSMain` and assign its `PromptUI` reference). `VTSMain` marks itself `DontDestroyOnLoad` and initializes everything in `Awake()` in this order:
   1. `TerminalProcess.Init()`
   2. `_promptUI.LoadUI()` (and sets active state from `_isDefaultActive`)
   3. `ConfigManager.Init()`
   4. `SpawnerProcess.Init()`
   5. `InputManager.Init()`
2. **Run the Setup Checker** (`Tools > VTS > Setup Checker`). It also opens once automatically after import and helps verify:
   - Active Input Backend (Legacy Input Manager, new Input System Package, or Both).
   - `Unity.InputSystem` reference in `VTSDefine.asmdef` and the `VTS_INPUT_SYSTEM` scripting define symbol (when the new Input System is enabled).
   - Scene `EventSystem` and its matching UI input module (`InputSystemUIInputModule` or `StandaloneInputModule`).
   - Presence of `Assets/VTS/game.config` and `Assets/VTS/Resources/game.txt`.
3. **Configure defaults** in `game.config` (and keep `Assets/VTS/Resources/game.txt` as the safe fallback).
4. **Press `` ` `` (backtick)** in Play Mode (with the default config) to toggle the terminal UI.

> **Assembly Definitions:** If you call VTS from your own asmdef, add a reference to `StarlightLab.VTS` (`Assets/VTS/Scripts/VTSDefine.asmdef`).

---

## InputManager (`bind` & `unbind`)

`InputManager` bridges config-driven keybinds with both gameplay code and terminal commands.

### How It Works

- On `InputManager.Init()`, it fetches the `"Input"` setting (`InputSetting`) from `ConfigManager.Instance` and caches the reference to `inputSetting.KeyBinds` and `inputSetting.Sensitivity`.
- Every frame, `VTSMain.Update()` calls `InputManager.Instance.Run()`.
- Key polling goes through `VTSInput`, which supports:
  - **Legacy Input Manager** (`ENABLE_LEGACY_INPUT_MANAGER`)
  - **New Input System** (`ENABLE_INPUT_SYSTEM && VTS_INPUT_SYSTEM`)
  - **Both** simultaneously
- Each active action is stored in `InputManager.Instance.CurrentInputs` (`List<ActParam>`) with:
  - `act` (`string`): The bound action or command name.
  - `parse` (`InputParse`): `None`, `Down`, `Hold`, or `Up`.
  - `value` (`float`): Optional value carried from the `Keybind`.
- When a bound key transitions to `InputParse.Down`, `InputManager` checks `TerminalProcess.Instance.Contains(act)` — if a matching command exists, it executes it automatically (for example, pressing `` ` `` invokes `terminal`, or pressing `1` invokes `spawn Cube`).

### Reading Input in Gameplay Code

```csharp
using System.Linq;
using UnityEngine;
using StarlightLab.VTS;

public class PlayerInputExample : MonoBehaviour
{
    void Update()
    {
        if (InputManager.Instance == null) return;

        // Read mouse/look sensitivity from game.config
        float sens = InputManager.Instance.sensitivity;

        // Query an action bound via `bind "w" "forward"`
        var forward = InputManager.Instance.CurrentInputs
            .FirstOrDefault(x => x.act == "forward");

        bool isHoldingForward = forward != null &&
            (forward.parse == InputParse.Down || forward.parse == InputParse.Hold);

        if (isHoldingForward)
        {
            // Move forward...
        }
    }
}
```

### `bind` and `unbind` Usage

Both commands are registered by `InputSetting` and can be used in **`game.config`** or directly inside the **VTS Terminal** at runtime. Calling either command in the terminal immediately saves the updated config.

**Syntax:**

```text
bind "<key>" "<action or command>"
unbind "<key>"
```

**Examples:**

```text
// Movement & interaction
bind "w" "forward"
bind "a" "left"
bind "s" "backward"
bind "d" "right"
bind "e" "use"

// Toggle the VTS terminal
bind "`" "terminal"

// Bind a command with arguments (use \" for nested quotes)
bind "1" "spawn Cube"
bind "2" "spawn \"Dummy/Cube\""

// Mouse button
bind "mouse1" "fire"

// Rebinding the same key overwrites its previous action
bind "1" "spawn Sphere"

// Remove a key binding
unbind "1"
```

### Supported Key Aliases (`Keybind.cs`)

In addition to standard Unity `KeyCode` names (case-insensitive, e.g., `a`–`z`, `Space`, `F1`–`F12`), `Keybind` maps common Console-style aliases:

| Category | Accepted Aliases |
|---|---|
| Navigation & Control | `esc`/`escape`, `space`, `enter`/`return`, `tab`, `backspace`/`bs`, `del`/`delete`, `ins`/`insert`, `home`, `end`, `pgup`/`pageup`, `pgdn`/`pagedown`, `capslock`, `numlock`, `scrolllock`, `print`, `pause` |
| Arrows | `up`/`uparrow`, `down`/`downarrow`, `left`/`leftarrow`, `right`/`rightarrow` |
| Modifiers | `shift`/`lshift`/`leftshift`, `rshift`/`rightshift`, `ctrl`/`control`/`lctrl`/`leftctrl`, `rctrl`/`rightctrl`, `alt`/`lalt`/`leftalt`, `ralt`/`rightalt` |
| Number Row & Function | `0`–`9`, `f1`–`f12` |
| Numpad | `kp0`–`kp9` / `keypad0`–`keypad9`, `kp_enter`, `kp_plus`, `kp_minus`, `kp_multiply`, `kp_divide`, `kp_period` |
| Symbols | `` ` ``/`~`/`backquote`/`tilde`, `-`, `=`, `[`, `]`, `\`, `;`, `'`, `,`, `.`, `/` (and word forms) |
| Mouse | `mouse1` (Left), `mouse2` (Right), `mouse3` (Middle) |

When saving back to `game.config`, `Keybind.ToConfigLine()` converts `KeyCode` values back into short aliases (e.g., `Alpha1` → `1`, `BackQuote` → `` ` ``) and escapes nested quotes with `\"`.

---

## VTS Terminal

The terminal combines `TerminalProcess` (command dispatch and Unity log capture) with `PromptUI` (in-game overlay) and `InterfaceStatus` (cursor & input state gating).

### Features

- **In-Game Overlay (`PromptUI`)**: Scrollable log output, input box, Enter & Close buttons, and Return-key submission while focused.
- **Unity Log Mirroring**: Subscribes to `Application.logMessageReceived` to display `Debug.Log`, warnings, errors, and exceptions directly inside the console.
  - Timestamps formatted as `[HH:mm:ss:fff]`.
  - Color-coded by log type (yellow for warnings/asserts, red for errors/exceptions).
  - Prefix ignore filter (defaults to ignoring `"[OVR"`).
  - Simple 5 ms throttle to avoid flooding identical back-to-back log bursts.
- **Quote-Aware Tokenizer (`ConfigLineTokenizer`)**: Supports quoted strings containing spaces, `\"` escaped nested quotes, and inline `//` or `#` comments.
- **State & Cursor Management (`InterfaceStatus.Current`)**:
  - `Running`: Cursor is **locked** (`CursorLockMode.Locked`). Only commands with `status == Running` trigger from keybinds.
  - `Pause`: Cursor is **unlocked** (`CursorLockMode.None`). Commands up to `Pause` (such as `terminal`) can run from keybinds.
  - `Typing`: Cursor is **unlocked**. Triggered when the prompt input field is selected; prevents `terminal` from closing the UI mid-sentence, and lets Return submit the command.
  - Running a command directly from the prompt (`isPrompt = true`) bypasses the status gate.
- **Dynamic Command Registration**: Any script can register or unregister custom commands at runtime.

### Built-In Commands

| Command | Min Status | Registered By | Description |
|---|---|---|---|
| `help` / `/help` / `/h` | `Running` | `TerminalProcess` | Lists commands that define a `helpLog` description, plus all active keybinds. |
| `clean` | `Running` | `PromptUI` | Clears the visible log text in `PromptUI`. |
| `terminal` | `Pause` | `PromptUI` | Toggles the terminal panel open/closed (ignored while `Typing`). |
| `spawn <Primitive \| ResourcesPath>` | `Running` | `SpawnerProcess` | Spawns a Unity `PrimitiveType` (case-insensitive) or a prefab loaded via `Resources.Load<GameObject>(path)`. Places it at a 5 m forward raycast hit (offset by `hit.normal * 0.5f`), or 5 m ahead of `Camera.main`. |
| `bind <key> <action>` | `Running` | `InputSetting` | Binds a key to an action/command and saves `game.config`. |
| `unbind <key>` | `Running` | `InputSetting` | Removes a key binding and saves `game.config`. |
| `sensitivity <float>` | `Running` | `InputSetting` | Sets input sensitivity and saves `game.config`. |
| `fov` / `fps_max` | `Running` | `GraphicSetting` | WIP placeholders (not registered until `GraphicSetting` is wired into `ConfigManager`). |

### Registering Custom Commands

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
            helpLog: "echo {message}    // Print a message to the console"
        );
    }

    void OnDisable()
    {
        TerminalProcess.Instance?.Unregister("echo");
    }
}
```

> Always pass a `helpLog` string if you want the command to show up in `help`, and unregister it when the owning object or system shuts down.

---

## ConfigManager & Adding New Settings

`ConfigManager` holds all active `ISetting` categories and coordinates lookup, line mapping, and disposal.

### How It Works

- `ConfigManager.Init()` creates the singleton and adds setting modules to `_settings` (currently `new InputSetting()`).
- `ConfigManager.Instance.GetSetting(string category, out ISetting setting)` retrieves a module by its `Category` string (e.g., `"Input"`).
- `ConfigManager.Instance.Mapping(string[] parts, ISetting setting)` forwards tokenized config lines to `setting.TryApply(parts)`.
- `ConfigManager.Instance.Exit()` (called in `VTSMain.OnApplicationQuit()`) calls `Dispose()` on every registered setting and clears `Instance`.

### Config Files & Fallback Behavior

- **`game.config`**: Default configuration file intended to sit next to your built `.exe` (or at the project root during development).
- **`Assets/VTS/Resources/game.txt`**: Built-in fallback loaded with `Resources.Load<TextAsset>("game")` when the external `game.config` is missing. It uses a `.txt` extension because Unity's `Resources.Load` does not import bare `.config` files as `TextAsset`. **Keep this file.**

**Example `game.config`:**

```text
// Comments with // or # are supported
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

### Checklist: Adding a New Setting Category

When expanding VTS with new config groups (e.g., `AudioSetting`, `GameplaySetting`, or finishing `GraphicSetting`), follow these points:

1. **Implement `ISetting`** (`Assets/VTS/Scripts/Settings/ISetting.cs`):
   - `Category` — unique string ID used by `ConfigManager.GetSetting(...)`.
   - `FilePath` — target config file path on disk.
   - `Load()` — read lines, run `ConfigLineTokenizer.Tokenize(line)`, and pass to `TryApply(parts)`.
   - `TryApply(string[] parts)` — validate and apply one parsed command line; return `true` if handled.
   - `Save()` — serialize current values cleanly (ensure the parent directory exists before writing).
   - `Dispose()` — unregister every terminal command registered by this setting.
2. **Register it in `ConfigManager.Init()`**:
   ```csharp
   Instance._settings.Add(new AudioSetting());
   ```
   *(If you expose a typed property on `ConfigManager`, assign it here as well.)*
3. **Resolve `FilePath` reliably**: Avoid relying on a bare relative path or `Application.absoluteURL`. Derive the directory from `AppContext.BaseDirectory` (falling back to `Directory.GetParent(Application.dataPath)?.FullName`), `Application.persistentDataPath` for writable user settings, or the project root under `#if UNITY_EDITOR`.
4. **Provide safe defaults**: Fall back to a `Resources.Load<TextAsset>` file (`.txt`) or sensible default values if the external config file doesn't exist yet.
5. **Validate & parse defensively**: Check `parts.Length` before indexing, use `float.TryParse` (ideally with `CultureInfo.InvariantCulture` for cross-locale `.` decimal separators), and log clear warnings on invalid arguments.
6. **Register matching terminal commands** in the constructor with `helpLog` descriptions, call `TryApply(args)` + `Save()` when changed at runtime, and **unregister every registered command in `Dispose()`**.
7. **Reuse `ConfigLineTokenizer`, `Keybind`, and `Valuebind`**: Keeping config syntax consistent lets every setting support quoted arguments, `\"` escapes, and `//`/`#` comments out of the box.
8. **Optional Editor inspection**: Update `VTSTerminalConfigWindow.RefreshBinds()` if you want your new setting's `ValueBinds` displayed in **Tools > VTS > Prompt & Binds**.

---

## Editor Utilities

All editor windows live under the `Tools > VTS` menu:

- **`Tools > VTS > Prompt & Binds`**: Play Mode–only window to run commands (with a `Prompt` toggle controlling `isPrompt`) and inspect active `KeyBinds` / `ValueBinds`.
- **`Tools > VTS > Setup Checker`**: Verifies Input Backend defines, `VTSDefine.asmdef` references & `VTS_INPUT_SYSTEM` symbol, scene `EventSystem` UI module, and config/fallback files.
- **`Tools > VTS > Reset Import Popup Flag`**: Resets the one-time import flag so the Setup Checker opens again on the next editor refresh.

---

## Known Notes & Caveats

A few current implementation details to be aware of when working with this codebase:

- **Config file path resolution**: `InputSetting.Load()` and `GraphicSetting.Load()` currently build `FilePath` with `Path.Combine(Application.absoluteURL, ...)`. On desktop builds and in the Editor, `Application.absoluteURL` is typically empty, yielding a bare relative path. `InputSetting` already contains a `GetExeDirectoryConfigPath()` helper showing the intended `AppContext.BaseDirectory` / `Application.dataPath` approach.
- **`GraphicSetting` is currently WIP**: It is not yet added inside `ConfigManager.Init()`, and its `TryApply` checks `parts[1]` instead of `parts[0]` when looking up the parameter name.
- **`InputSetting.Dispose()`**: Currently unregisters `bind` and `unbind`, but not `sensitivity`.
- **`unbind` validation**: Parses the key name with `Enum.Parse` directly; passing an unknown key name will throw an exception.
- **Mouse wheel aliases**: `mwheelup` and `mwheeldown` map to `KeyCode.None` and are not yet polled by `VTSInput`.
- **Two `game.config` files in this repo**: The project root `game.config` includes `sensitivity 1` and `bind "2" "spawn Sphere"`, while `Assets/VTS/game.config` matches `Assets/VTS/Resources/game.txt`.

---

## Third-Party Assets & Attribution

The font included under `Assets/VTS/Fonts/` is a **third-party asset** and was not created as part of VTS:

- **Font:** **Conti Neue 2P** (version 1.0.1)
  - **Author:** Mptra (`t0kri` / `@t0klr`) — [l.t0kri.com](https://l.t0kri.com/) · [x.com/t0klr](https://x.com/t0klr)
  - **Copyright:** © 2025, Mptra (`t0kri`), with Reserved Font Name `"Conti Neue"`
  - **Based on:**
    - **Press Start 2P** — © 2012, CodeMan38 ([Google Fonts](https://fonts.google.com/specimen/Press+Start+2P))
    - **Misaki Gothic Dai 2 (美咲ゴシック第2)** — © 2002–2021, horiharah ([littlelimit.net](http://littlelimit.net/misaki.htm))
  - **License:** [SIL Open Font License, Version 1.1 (OFL-1.1)](http://scripts.sil.org/OFL)
  - **License & Notes:** See [`OFL.txt`](Assets/VTS/Fonts/ContiNeue2P-otf-1.0.1/OFL.txt) and [`README.txt`](Assets/VTS/Fonts/ContiNeue2P-otf-1.0.1/README.txt).
  - **Redistribution:** If you redistribute VTS or ship a build containing this font, keep `OFL.txt` and the copyright/attribution notices intact.

---

## Documentation Credit

This README was drafted with assistance from **Gemini** (via Antigravity).
