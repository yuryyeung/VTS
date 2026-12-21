using UnityEngine;
using System.Collections.Generic;

namespace StarlightLab.VTS
{
    public class InputManager
    {
        public static InputManager Instance;
        private List<Keybind> _keybinds = new List<Keybind>();
        private float _sensitivity;
        private List<ActParam> _currentInputs = new List<ActParam>();
        public List<ActParam> CurrentInputs { get { return _currentInputs; } }

        public float sensitivity { get { return _sensitivity; } }

        public static void Init()
        {
            if (Instance != null)
            {
                return;
            }

            Instance = new InputManager();
            if (ConfigManager.Instance.GetSetting("Input", out ISetting setting))
            {
                InputSetting inputSetting = setting as InputSetting;
                Instance._keybinds = inputSetting.KeyBinds;
                Instance._sensitivity = inputSetting.Sensitivity;
            }
        }

        public void Run()
        {
            foreach (Keybind bind in Instance._keybinds)
            {
                var inputIndex = _currentInputs.FindIndex(x => x.act.Equals(bind.act));
                if (inputIndex != -1)
                {
                    if (_currentInputs[inputIndex].parse == InputParse.Up)
                    {
                        _currentInputs[inputIndex].parse = InputParse.None;
                    }
                    else if (VTSInput.GetKey(bind.key))
                    {
                        switch (_currentInputs[inputIndex].parse)
                        {
                            case InputParse.None:
                                _currentInputs[inputIndex].parse = InputParse.Down;
                                if (TerminalProcess.Instance.Contains(_currentInputs[inputIndex].act))
                                {
                                    TerminalProcess.Instance.Process(_currentInputs[inputIndex].act);
                                }
                                break;
                            case InputParse.Down:
                                _currentInputs[inputIndex].parse = InputParse.Hold;
                                break;

                        }
                    }
                    else if (VTSInput.GetKeyUp(bind.key))
                    {
                        if (inputIndex != -1)
                        {
                            _currentInputs[inputIndex].parse = InputParse.Up;
                        }
                    }
                }
                else
                {
                    if (VTSInput.GetKey(bind.key))
                    {
                        var currentInput = new ActParam { act = bind.act, parse = InputParse.Down, value = bind.value };
                        _currentInputs.Add(currentInput);
                        if (TerminalProcess.Instance.Contains(currentInput.act))
                        {
                            TerminalProcess.Instance.Process(currentInput.act);
                        }
                    }
                    else if (VTSInput.GetKeyUp(bind.key))
                    {
                        if (inputIndex != -1)
                        {
                            _currentInputs[inputIndex].parse = InputParse.Up;
                        }
                    }
                }
            }
        }
    }

    public record ActParam
    {
        public string act;
        public InputParse parse;
        public float value;

        public string Output()
        {
            return $"act: {act}, parse: {parse}, value: {value}";
        }
    }

    public enum InputParse
    {
        None, Down, Hold, Up
    }
}
