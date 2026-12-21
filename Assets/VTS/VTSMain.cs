using UnityEngine;

namespace StarlightLab.VTS
{
    public class VTSMain : MonoBehaviour
    {
        [SerializeField] private PromptUI _promptUI;

        void Awake()
        {
            DontDestroyOnLoad(this);
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
           this.AddComponent<InputSystemUIInputModule>();
#endif

            TerminalProcess.Init();
            _promptUI.LoadUI();

            ConfigManager.Init();
            SpawnerProcess.Init();
            InputManager.Init();
        }

        void Update()
        {
            InputManager.Instance.Run();
        }

        void OnApplicationQuit()
        {
            _promptUI.ExitUI();
            ConfigManager.Instance.Exit();
            TerminalProcess.Instance.Exit();
            Destroy(this);
        }
    }
}