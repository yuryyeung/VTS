#if UNITY_EDITOR
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace StarlightLab.VTS.Editor
{
    [InitializeOnLoad]
    public static class VTSImportPopup
    {
        private const string PackageVersion = "1.0.0";
        private const string SessionKey = "StarlightLab.VTS.PopupCheckedThisSession";
        private const string RequiredAssetPath = "Assets/VTS/Scripts/VTSDefine.asmdef";

        private static string PrefsKey => $"StarlightLab.VTS.Imported.{GetProjectHash()}.{PackageVersion}";

        static VTSImportPopup()
        {
            EditorApplication.delayCall += TryShowOnce;
        }

        private static void TryShowOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryShowOnce;
                return;
            }

            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);

            if (EditorPrefs.GetBool(PrefsKey, false)) return;
            if (!File.Exists(Path.GetFullPath(RequiredAssetPath))) return;

            EditorPrefs.SetBool(PrefsKey, true);
            VTSSetupChecker.Open();
        }

        [MenuItem("Tools/VTS/Reset Import Popup Flag")]
        public static void ResetPopupFlag()
        {
            SessionState.SetBool(SessionKey, false);
            EditorPrefs.DeleteKey(PrefsKey);
            Debug.Log("[VTS] Import popup flag reset.");
        }

        private static string GetProjectHash()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(projectRoot));
            var sb = new StringBuilder(16);
            for (int i = 0; i < 8; i++)
                sb.Append(hash[i].ToString("x2"));
            return sb.ToString();
        }
    }
}
#endif