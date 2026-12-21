using System.Collections.Generic;
using UnityEngine;
using System.Linq;

namespace StarlightLab.VTS
{
    public class ConfigManager
    {
        public static ConfigManager Instance;
        private InputSetting _inputSetting;

        public InputSetting InputSetting { get { return _inputSetting; } }
        public GraphicSetting GraphicSetting;
        private List<ISetting> _settings = new List<ISetting>();

        public static void Init()
        {
            if (Instance != null)
            {
                return;
            }

            Instance = new ConfigManager();
            Instance._settings.Add(new InputSetting());
        }

        public bool GetSetting(string category, out ISetting settting)
        {
            settting = _settings.FirstOrDefault(x => x.Category.Equals(category));
            if (settting == null)
            {
                Debug.LogError("Setting Not Found");
                return false;
            }
            else
            {
                return true;
            }
        }

        public void Mapping(string[] parts, ISetting setting)
        {
            setting.TryApply(parts);
        }

        public void Exit()
        {
            foreach (var setting in _settings)
            {
                setting.Dispose();
            }
            Instance = null;
        }
    }
}