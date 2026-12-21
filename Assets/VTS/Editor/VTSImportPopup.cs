using UnityEditor;

namespace StarlightLab.VTS.Editor
{
    [InitializeOnLoad]
    public static class VTSImportPopup
    {
        private const string ShownKey = "StarlightLab.VTS.SetupPopupShown";

        static VTSImportPopup()
        {
            EditorApplication.delayCall += TryShowOnce;
        }

        private static void TryShowOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(ShownKey, false)) return;

            SessionState.SetBool(ShownKey, true);
            VTSSetupChecker.Open();
        }
    }
}