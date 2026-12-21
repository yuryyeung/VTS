using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using StarlightLab.VTS;

#if UNITY_EDITOR
namespace StarlightLab.VTS.Editor
{
    public class VTSTerminalConfigWindow : EditorWindow
    {
        private string _prompt = "help";
        private bool _isPrompt = true;
        private Vector2 _scroll;
        private IReadOnlyList<Keybind> _keybinds;
        private IReadOnlyList<Valuebind> _valuebinds;

        [MenuItem("Tools/VTS/Prompt & Binds")]
        public static void Open() => GetWindow<VTSTerminalConfigWindow>("VTS Prompt");

        private void OnEnable() => RefreshBinds();

        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            Texture2D logoTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VTS/logo.png");
            GUILayout.Label(logoTexture, GUILayout.Width(32), GUILayout.Height(32));

            GUIStyle verticalCenterBold = new GUIStyle(EditorStyles.boldLabel);
            verticalCenterBold.alignment = TextAnchor.MiddleLeft;

            GUILayout.Label("VTS Prompt by Starlight Lab.", verticalCenterBold, GUILayout.Height(32));

            EditorGUILayout.EndHorizontal();
        
            
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Play Mode only.", MessageType.Info);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            _prompt = EditorGUILayout.TextField(_prompt);
            _isPrompt = EditorGUILayout.ToggleLeft("Prompt", _isPrompt, GUILayout.Width(68));

            if (GUILayout.Button("Run", GUILayout.Width(56)))
            {
                TerminalProcess.Instance?.Process(_prompt, _isPrompt);
                RefreshBinds();
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Refresh Binds", EditorStyles.miniButton))
                RefreshBinds();

            var cfg = ConfigManager.Instance;
            if (cfg == null)
            {
                EditorGUILayout.LabelField("ConfigManager not ready.");
                return;
            }

            int kCount = _keybinds?.Count ?? 0;
            int vCount = _valuebinds?.Count ?? 0;
            EditorGUILayout.LabelField($"KeyBinds: {kCount}  |  ValueBinds: {vCount}", EditorStyles.boldLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (_keybinds != null)
            {
                foreach (var k in _keybinds)
                    EditorGUILayout.LabelField($"[Key] {k.key} -> {k.act}");
            }
            if (_valuebinds != null)
            {
                foreach (var v in _valuebinds)
                    EditorGUILayout.LabelField($"[Val] {v.parameter} = {v.value}");
            }
            EditorGUILayout.EndScrollView();
        }

        private void RefreshBinds()
        {
            _keybinds = null;
            var cfg = ConfigManager.Instance;
            if (cfg == null) return;

            if (cfg.GetSetting("Input", out ISetting setting) && setting is InputSetting inputSetting)
            {
                _keybinds = inputSetting.KeyBinds;
            }
            ;
        }
    }
}
#endif