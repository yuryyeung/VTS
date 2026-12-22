using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System.Text;
using System;

namespace StarlightLab.VTS
{
    public class InputSetting : ISetting
    {
        public string Category => "Input";

        public string FilePath { get; set; }

        public float Sensitivity { get; set; } = 1.0f;

        private List<Keybind> _keybinds = new List<Keybind>();
        public List<Keybind> KeyBinds { get { return _keybinds; } }

        public InputSetting()
        {
            Load();
            TerminalProcess.Instance.Register("bind", (x) =>
            {
                if (x.Length < 3)
                {
                    Debug.LogWarning("bind {keycode} {action}    // Bind Key to do specific action");
                }
                else
                {
                    TryApply(x);
                    Save();
                }
            }, helpLog: "bind {keycode} {action}    // Bind Key to do specific action");

            TerminalProcess.Instance.Register("unbind", (x) =>
            {
                if (x.Length < 2)
                {
                    Debug.LogWarning("unbind {keycode}    // Unbind keycode");
                    return;
                }
                var key = (KeyCode)System.Enum.Parse(typeof(KeyCode), Keybind.MapCustomKeyName(x[1]), true); ;
                var keybinded = _keybinds.FirstOrDefault(x => x.key == key);
                if (keybinded != null)
                {
                    _keybinds.Remove(keybinded);
                    Save();
                }
            }, helpLog: "unbind {keycode}    // Unbind keycode");

            TerminalProcess.Instance.Register("sensitivity", (x) =>
            {
                if (float.TryParse(x[1], out _))
                {
                    TryApply(x);
                    Save();
                }
                else
                {
                    Debug.LogWarning("sensitivity {Sensitivity Value (float)}    // Sensitivity Setting");
                }
            }, helpLog: "sensitivity {Sensitivity Value (float)}    // Sensitivity Setting");
        }

        public void Load()
        {
            FilePath = Path.Combine(Application.absoluteURL, "game.config");

            if (string.IsNullOrWhiteSpace(FilePath) || !File.Exists(FilePath))
            {
                var defaultConfig = Resources.Load<TextAsset>("game");
                string[] text = defaultConfig.text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                foreach (string data in text)
                {
                    string[] parts = ConfigLineTokenizer.Tokenize(data);
                    TryApply(parts);
                }

                StringBuilder errorLog = new StringBuilder();
                errorLog.AppendLine($"[InputSetting] File Not Found: {FilePath}");
                errorLog.AppendLine($"Please put game.config to specific path: {GetExeDirectoryConfigPath()}");
                Debug.LogError(errorLog.ToString());
                return;
            }

            string[] readText = File.ReadAllLines(FilePath);
            foreach (string data in readText)
            {
                string[] parts = ConfigLineTokenizer.Tokenize(data);
                TryApply(parts);
            }
        }

        string GetExeDirectoryConfigPath()
        {
#if UNITY_EDITOR
            string baseDir = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
#else
    string baseDir = AppContext.BaseDirectory;
    if (string.IsNullOrWhiteSpace(baseDir))
    {
        baseDir = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
    }
#endif
            return Path.Combine(baseDir, "game.config");
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(FilePath)) return;
            var lines = new List<string>()
            {
                $"sensitivity {Sensitivity}"
            };

            foreach (var bind in _keybinds)
            {
                lines.Add(bind.ToConfigLine());
            }

            string dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllLines(FilePath, lines);
        }

        public bool TryApply(string[] parts)
        {
            if (parts == null || parts.Length == 0) return false;
            if (parts[0].Equals("bind"))
            {
                var key = new Keybind(parts);
                var checker = _keybinds.FirstOrDefault(x => key.key == x.key);
                if (checker != null) _keybinds[_keybinds.IndexOf(checker)] = key;
                else _keybinds.Add(new Keybind(parts));
                return true;
            }
            else if (parts[0].Equals("sensitivity"))
            {
                Sensitivity = float.Parse(parts[1].Replace("\"", ""));
                return true;
            }
            return false;
        }

        public void Dispose()
        {
            TerminalProcess.Instance.Unregister("bind");
            TerminalProcess.Instance.Unregister("unbind");
        }
    }
}