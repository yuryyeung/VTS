using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StarlightLab.VTS.Editor
{
    public class VTSSetupChecker : EditorWindow
    {
        private const string VtsAsmdefPath = "Assets/VTS/Scripts/VTSDefine.asmdef";
        private const string InputSystemAsmRef = "Unity.InputSystem";
        private const string InputSystemDefineSymbol = "VTS_INPUT_SYSTEM";

        private Vector2 _scroll;

        [MenuItem("Tools/VTS/Setup Checker")]
        public static void Open()
        {
            GetWindow<VTSSetupChecker>("VTS Setup Checker");
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("VTS Cross-Project Setup Checker", EditorStyles.boldLabel);
            EditorGUILayout.Space(6);

            DrawInputBackendSection();
            EditorGUILayout.Space(8);

            DrawAsmdefSection();
            EditorGUILayout.Space(8);

            DrawEventSystemSection();
            EditorGUILayout.Space(8);

            DrawConfigFilesSection();

            EditorGUILayout.EndScrollView();
        }

        private void DrawInputBackendSection()
        {
            EditorGUILayout.LabelField("1. Input Backend", EditorStyles.boldLabel);

#if ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
            string mode = "Both (Input System + Legacy)";
#elif ENABLE_INPUT_SYSTEM
            string mode = "Input System Package (New)";
#elif ENABLE_LEGACY_INPUT_MANAGER
            string mode = "Input Manager (Old)";
#else
            string mode = "None / Unknown";
#endif
            EditorGUILayout.HelpBox($"Active Input Defines: {mode}", MessageType.Info);

            if (GUILayout.Button("Open Player Settings (Active Input Handling)"))
            {
                SettingsService.OpenProjectSettings("Project/Player");
            }
        }

        private void DrawAsmdefSection()
        {
            EditorGUILayout.LabelField("2. Assembly Definition References", EditorStyles.boldLabel);

            if (!File.Exists(VtsAsmdefPath))
            {
                EditorGUILayout.HelpBox($"Could not find {VtsAsmdefPath}.", MessageType.Warning);
                return;
            }

            string json = File.ReadAllText(VtsAsmdefPath);
            bool hasInputSystemRef = HasAsmdefReference(json, InputSystemAsmRef);
            bool hasDefineSymbol = HasScriptingDefineSymbol(InputSystemDefineSymbol);

#if ENABLE_INPUT_SYSTEM
            if (!hasInputSystemRef)
            {
                EditorGUILayout.HelpBox(
                    "Input System is enabled, but VTSDefine.asmdef does not reference Unity.InputSystem yet (this may cause CS0234 or runtime errors).",
                    MessageType.Warning);

                if (GUILayout.Button("Add Unity.InputSystem Reference to VTSDefine.asmdef"))
                {
                    TryAddAsmdefReference(VtsAsmdefPath, InputSystemAsmRef);
                    TryAddScriptingDefineSymbol(InputSystemDefineSymbol);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("VTSDefine.asmdef already references Unity.InputSystem.", MessageType.Info);

                EditorGUI.BeginDisabledGroup(true);
                GUILayout.Button("Unity.InputSystem Already Added");
                EditorGUI.EndDisabledGroup();
                if (!hasDefineSymbol && GUILayout.Button($"Add {InputSystemDefineSymbol} Symbol"))
                {
                    TryAddScriptingDefineSymbol(InputSystemDefineSymbol);
                }
            }
#else
            EditorGUILayout.HelpBox(
                hasInputSystemRef
                    ? "Input System is not enabled, but asmdef still references Unity.InputSystem. Remove it if the package is absent in this project."
                    : "Input System is not enabled; asmdef references look good.",
                hasInputSystemRef ? MessageType.Warning : MessageType.Info);

            if (hasInputSystemRef && GUILayout.Button("Remove Unity.InputSystem Reference"))
            {
                TryRemoveAsmdefReference(VtsAsmdefPath, InputSystemAsmRef);
            }
#endif
        }

        private static bool HasAsmdefReference(string json, string referenceName)
        {
            if (string.IsNullOrWhiteSpace(json) || string.IsNullOrWhiteSpace(referenceName))
                return false;

            var match = Regex.Match(json, "\"references\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline);
            if (!match.Success) return false;

            return Regex.Matches(match.Groups[1].Value, "\"([^\"]+)\"")
                .Cast<Match>()
                .Any(m => string.Equals(m.Groups[1].Value.Trim(), referenceName, StringComparison.OrdinalIgnoreCase));
        }

        private static void TryAddAsmdefReference(string path, string referenceName)
        {
            string json = File.ReadAllText(path);
            if (HasAsmdefReference(json, referenceName))
            {
                RepaintOrNotify($"'{referenceName}' is already in references.");
                return;
            }

            var match = Regex.Match(json, "(\"references\"\\s*:\\s*\\[)(.*?)(\\])", RegexOptions.Singleline);
            string updatedJson;

            if (match.Success)
            {
                string inner = match.Groups[2].Value.Trim();
                string newInner = string.IsNullOrEmpty(inner)
                    ? $"\n    \"{referenceName}\"\n  "
                    : $"{match.Groups[2].Value.TrimEnd()},\n    \"{referenceName}\"\n  ";

                updatedJson = json.Remove(match.Index, match.Length)
                    .Insert(match.Index, $"{match.Groups[1].Value}{newInner}{match.Groups[3].Value}");
            }
            else
            {
                int lastBrace = json.LastIndexOf('}');
                if (lastBrace < 0) return;
                updatedJson = json.Insert(lastBrace, $",\n  \"references\": [\n    \"{referenceName}\"\n  ]\n");
            }

            File.WriteAllText(path, updatedJson);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        private static NamedBuildTarget GetCurrentNamedBuildTarget()
        {
            BuildTarget activeTarget = EditorUserBuildSettings.activeBuildTarget;
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(activeTarget);
            return NamedBuildTarget.FromBuildTargetGroup(group);
        }

        private static bool HasScriptingDefineSymbol(string symbol)
        {
            NamedBuildTarget target = GetCurrentNamedBuildTarget();
            string defines = PlayerSettings.GetScriptingDefineSymbols(target);
            return defines
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Any(s => string.Equals(s, symbol, StringComparison.Ordinal));
        }

        private static void TryAddScriptingDefineSymbol(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol)) return;

            NamedBuildTarget target = GetCurrentNamedBuildTarget();
            var symbols = PlayerSettings.GetScriptingDefineSymbols(target)
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (symbols.Contains(symbol, StringComparer.Ordinal))
            {
                Debug.Log($"[VTSSetupChecker] Symbol '{symbol}' already exists.");
                return;
            }

            symbols.Add(symbol);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", symbols));
            Debug.Log($"[VTSSetupChecker] Added symbol '{symbol}' to {target.TargetName}.");
        }

        private static void TryRemoveAsmdefReference(string path, string referenceName)
        {
            string json = File.ReadAllText(path);
            if (!HasAsmdefReference(json, referenceName)) return;

            var match = Regex.Match(json, "(\"references\"\\s*:\\s*\\[)(.*?)(\\])", RegexOptions.Singleline);
            if (!match.Success) return;

            var kept = Regex.Matches(match.Groups[2].Value, "\"([^\"]+)\"")
                .Cast<Match>()
                .Select(m => m.Groups[1].Value.Trim())
                .Where(r => !string.Equals(r, referenceName, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string newInner = kept.Count == 0
                ? ""
                : "\n    " + string.Join(",\n    ", kept.Select(r => $"\"{r}\"")) + "\n  ";

            string updatedJson = json.Remove(match.Index, match.Length)
                .Insert(match.Index, $"{match.Groups[1].Value}{newInner}{match.Groups[3].Value}");

            File.WriteAllText(path, updatedJson);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        private static void RepaintOrNotify(string message)
        {
            Debug.Log($"[VTSSetupChecker] {message}");
        }

        private void DrawEventSystemSection()
        {
            EditorGUILayout.LabelField("3. Scene EventSystem & UI Module", EditorStyles.boldLabel);

            var eventSystems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            if (eventSystems.Length == 0)
            {
                EditorGUILayout.HelpBox("No EventSystem found in the active scene. UI buttons will not respond to clicks.", MessageType.Error);
                if (GUILayout.Button("Create EventSystem"))
                {
                    var go = new GameObject("EventSystem");
                    go.AddComponent<EventSystem>();
                    EnsureInputModule(go);
                    EditorSceneManager.MarkSceneDirty(go.scene);
                }
                return;
            }

            if (eventSystems.Length > 1)
            {
                EditorGUILayout.HelpBox($"Found {eventSystems.Length} EventSystems in the scene; they may compete for input focus.", MessageType.Warning);
            }

            var es = eventSystems[0];
            var standalone = es.GetComponent<StandaloneInputModule>();
            var uiModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            var inputSystemModule = uiModuleType != null ? es.GetComponent(uiModuleType) : null;

#if ENABLE_INPUT_SYSTEM
            if (inputSystemModule == null)
            {
                EditorGUILayout.HelpBox("Missing InputSystemUIInputModule. UI clicks may fail under the new Input System.", MessageType.Warning);
                if (GUILayout.Button("Fix EventSystem for Input System"))
                {
                    if (standalone != null) DestroyImmediate(standalone);
                    if (uiModuleType != null && es.GetComponent(uiModuleType) == null)
                        es.gameObject.AddComponent(uiModuleType);
                    EditorSceneManager.MarkSceneDirty(es.gameObject.scene);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("EventSystem has InputSystemUIInputModule attached.", MessageType.Info);
            }
#else
            if (standalone == null)
            {
                EditorGUILayout.HelpBox("Missing StandaloneInputModule.", MessageType.Warning);
                if (GUILayout.Button("Add StandaloneInputModule"))
                {
                    es.gameObject.AddComponent<StandaloneInputModule>();
                    EditorSceneManager.MarkSceneDirty(es.gameObject.scene);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("EventSystem has StandaloneInputModule attached.", MessageType.Info);
            }
#endif
        }

        private void DrawConfigFilesSection()
        {
            EditorGUILayout.LabelField("4. Config & Fallback Files", EditorStyles.boldLabel);

            string vtsConfig = "Assets/VTS/game.config";
            string fallbackTxt = "Assets/VTS/Resources/game.txt";

            EditorGUILayout.LabelField($"VTS/game.config: {(File.Exists(vtsConfig) ? "OK" : "Missing")}");
            EditorGUILayout.LabelField($"Resources/game.txt (fallback): {(File.Exists(fallbackTxt) ? "OK" : "Missing (recommended to keep)")}");
        }

        private static void EnsureInputModule(GameObject go)
        {
#if ENABLE_INPUT_SYSTEM
            var uiModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (uiModuleType != null && go.GetComponent(uiModuleType) == null)
                go.AddComponent(uiModuleType);
#else
            if (go.GetComponent<StandaloneInputModule>() == null)
                go.AddComponent<StandaloneInputModule>();
#endif
        }

        private static void AddAsmdefReference(string path, string referenceName)
        {
            var data = JsonUtility.FromJson<AsmdefData>(File.ReadAllText(path));
            data.references ??= Array.Empty<string>();
            if (!data.references.Contains(referenceName))
            {
                data.references = data.references.Append(referenceName).ToArray();
                File.WriteAllText(path, JsonUtility.ToJson(data, true));
                AssetDatabase.ImportAsset(path);
            }
        }

        private static void RemoveAsmdefReference(string path, string referenceName)
        {
            var data = JsonUtility.FromJson<AsmdefData>(File.ReadAllText(path));
            if (data.references == null) return;
            data.references = data.references.Where(r => r != referenceName).ToArray();
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            AssetDatabase.ImportAsset(path);
        }

        [Serializable]
        private class AsmdefData
        {
            public string name;
            public string rootNamespace;
            public string[] references;
            public string[] includePlatforms;
            public string[] excludePlatforms;
            public bool allowUnsafeCode;
            public bool overrideReferences;
            public string[] precompiledReferences;
            public bool autoReferenced = true;
            public string[] defineConstraints;
            public string[] versionDefines;
            public bool noEngineReferences;
        }
    }
}