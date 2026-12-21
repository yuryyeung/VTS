using System.Collections.Specialized;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace StarlightLab.VTS
{
    public class PromptUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private ScrollRect _scrollView;
        [SerializeField] private Text _content;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _enterBtn, _closeBtn;
        [SerializeField] private VInputField _inputField;

        public void LoadUI()
        {
            InterfaceStatus.Current = InterfaceStatus.Status.Pause;
            TerminalProcess.Instance.Logs.CollectionChanged += GetLog;

            TerminalProcess.Instance.Register("clean", _ =>
            {
                _content.text = string.Empty;
            });

            TerminalProcess.Instance.Register("terminal", x => CloseOpenAction(), InterfaceStatus.Status.Pause);

            _inputField.onSelect.AddListener(() => { InterfaceStatus.Current = InterfaceStatus.Status.Typing; });
            _inputField.onDeselect.AddListener(() => { InterfaceStatus.Current = InterfaceStatus.Status.Pause; });
            _enterBtn.onClick.AddListener(() => EnterAction());
            _closeBtn.onClick.AddListener(() => CloseOpenAction());

        }

        public void GetLog(object? sender, NotifyCollectionChangedEventArgs e)
        {
            var valueList = e.NewItems;
            foreach (var text in valueList)
            {
                _content.text += $"{text}\n";
                _scrollView.verticalNormalizedPosition = 0f;
            }
        }

        void Update()
        {
            if (InterfaceStatus.Current != InterfaceStatus.Status.Typing) return;
            if (VTSInput.GetKeyDown(KeyCode.Return))
            {
                EnterAction();
            }
        }

        public void ExitUI()
        {
            TerminalProcess.Instance.Logs.CollectionChanged -= GetLog;
            TerminalProcess.Instance.Unregister("clean");
            TerminalProcess.Instance.Unregister("terminal");
        }

        void EnterAction()
        {
            if (string.IsNullOrEmpty(_inputField.text)) return;
            string[] inputText = _inputField.text.Split(' ');
            if (TerminalProcess.Instance.Contains(inputText[0]))
            {
                TerminalProcess.Instance.Process(_inputField.text, true);
            }
            else
            {
                Debug.Log(_inputField.text);
            }
            _inputField.text = string.Empty;
        }

        void CloseOpenAction()
        {
            if (InterfaceStatus.Current == InterfaceStatus.Status.Typing) return;
            _panel.SetActive(!_panel.activeSelf);
            InterfaceStatus.Current = _panel.activeSelf ? InterfaceStatus.Status.Pause : InterfaceStatus.Status.Running;
        }
    }
}