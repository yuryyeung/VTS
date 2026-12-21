using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.IO;

namespace StarlightLab.VTS
{
    public class GraphicSetting : ISetting
    {
        public string Category => "Graphic";

        private List<Valuebind> _valuebinds = new List<Valuebind>();
        public List<Valuebind> ValueBinds { get { return _valuebinds; } }

        public string FilePath { get; set; }

        public GraphicSetting()
        {
            Load();
            TerminalProcess.Instance.Register("fov", (x) => TryApply(x));
            TerminalProcess.Instance.Register("fps_max", (x) => TryApply(x));
        }

        public void Load()
        {
            FilePath = Path.Combine(Application.absoluteURL, "graphics.config");
            if (string.IsNullOrWhiteSpace(FilePath) || !File.Exists(FilePath))
            {
                Debug.LogError($"[InputSetting] File Not Found: {FilePath}");
                return;
            }

            string[] readText = File.ReadAllLines(FilePath);
            foreach (string data in readText)
            {
                string[] parts = ConfigLineTokenizer.Tokenize(data);
                TryApply(parts);
            }
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(FilePath)) return;
            var lines = new List<string>();
            foreach (var bind in ValueBinds)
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
            var valueBind = _valuebinds.FirstOrDefault(x => x.parameter.Equals(parts[1]));
            if (valueBind != null)
            {
                if (float.TryParse(parts[1], out float value))
                {
                    valueBind.value = value;
                }
                else
                {
                    Debug.LogError($"Value: {parts[1]} not valid!");
                    return false;
                }
                var index = _valuebinds.IndexOf(valueBind);
                _valuebinds[index] = valueBind;
                Save();
            }
            return true;
        }

        public void Dispose()
        {
            TerminalProcess.Instance.Unregister("fov");
            TerminalProcess.Instance.Unregister("fps_max");
        }
    }
}