using UnityEngine;

namespace StarlightLab.VTS
{
    public class VTSMain : MonoBehaviour
    {
        [SerializeField] private PromptUI _promptUI;
        [SerializeField] private bool _isDefaultActive = true;

        void Awake()
        {
            DontDestroyOnLoad(this);

            TerminalProcess.Init();
            _promptUI.LoadUI();
            _promptUI.gameObject.SetActive(_isDefaultActive);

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
            SpawnerProcess.Instance.Exit();
            ConfigManager.Instance.Exit();
            TerminalProcess.Instance.Exit();
            Destroy(this);
        }
    }
}