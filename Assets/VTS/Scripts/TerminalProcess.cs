using System;
using System.Text;
using UnityEngine;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StarlightLab.VTS
{
    public class TerminalProcess
    {
        public static TerminalProcess Instance;

        private StringBuilder builder = new StringBuilder();
        private bool useTimeStamp = true;
        private bool coloredByLogType = true;

        private string[] ignore = new string[] { "[OVR" };

        public ObservableCollection<string> Logs = new ObservableCollection<string>();
        private List<TerminalCommand> _commands = new List<TerminalCommand>();
        private (string, DateTime)? _previousLog;

        public static void Init()
        {
            if (Instance != null)
            {
                return;
            }

            Instance = new TerminalProcess();

            Application.logMessageReceived += Instance.HandleLog;
            Instance.Register("help", _ => HelpLog());
            Instance.Register("/help", _ => HelpLog());
            Instance.Register("/h", _ => HelpLog());
        }

        public static void HelpLog()
        {
            var helpText = new StringBuilder();
            helpText.AppendLine();
            foreach (var cmd in Instance._commands)
            {
                if (!string.IsNullOrEmpty(cmd.description))
                    helpText.AppendLine(cmd.description);
            }

            if (ConfigManager.Instance.GetSetting("Input", out ISetting setting))
            {
                helpText.AppendLine("===================================");
                var inputSetting = setting as InputSetting;
                foreach (var binded in inputSetting.KeyBinds)
                {
                    helpText.AppendLine($"{binded.key}-------------{binded.act}");
                }
            }
            helpText.AppendLine("===================================");
            Debug.Log(helpText.ToString());
        }

        public bool Contains(string cmd)
        {
            var parts = cmd.Split(' ');
            return _commands.Any(x => x.command.Equals(parts[0]));
        }

        public void Process(string command, bool isPrompt = false)
        {
            string[] cmdPart = ConfigLineTokenizer.Tokenize(command);
            var cmd = _commands.FirstOrDefault(x => x.command.Equals(cmdPart[0]));

            if (cmd != null)
            {
                if (InterfaceStatus.Current <= cmd.status || isPrompt)
                {
                    cmd.process?.Invoke(cmdPart);
                }
            }
            else
            {
                builder.Clear();
                builder.Append(string.Format("[{0}:{1:D3}] ", DateTime.Now.ToLongTimeString(), DateTime.Now.Millisecond));
                builder.Append(command);
                Instance.Logs.Add(builder.ToString());
            }
        }

        public void Register(string key, Action<string[]> callback, InterfaceStatus.Status status = InterfaceStatus.Status.Running, string helpLog = null)
        {
            if (!string.IsNullOrEmpty(key))
            {
                if (!Contains(key))
                {
                    _commands.Add(new TerminalCommand { command = key, process = callback, status = status, description = helpLog });
                }
                else
                {
                    Debug.LogWarning($"[Terminal] Command '{key}' had already exists");
                }
            }
        }

        public void Unregister(string key)
        {
            if (!string.IsNullOrEmpty(key))
            {
                var cmd = _commands.FirstOrDefault(x => x.command.Equals(key));
                if (cmd != null)
                {
                    _commands.Remove(cmd);
                }
            }
        }

        public void Exit()
        {
            Instance.Unregister("help");
            Instance.Unregister("/help");
            Instance.Unregister("/h");
            Instance.Logs.Clear();
            Instance = null;
        }

        #region UnityLog
        public void HandleLog(string logText, string stackTrace, LogType logType)
        {
            builder.Clear();

            if (0 < ignore.Length)
            {
                for (int i = 0; i < ignore.Length; i++)
                {
                    if (ignore[i] != string.Empty && logText.Contains(ignore[i]))
                        return;
                }
            }

            if (useTimeStamp)
                builder.Append(string.Format("[{0}:{1:D3}] ", DateTime.Now.ToLongTimeString(), DateTime.Now.Millisecond));

            if (coloredByLogType)
            {
                switch (logType)
                {
                    case LogType.Assert:
                    case LogType.Warning:
                        logText = GetColoredString(logText, "yellow");
                        break;
                    case LogType.Error:
                    case LogType.Exception:
                        logText = GetColoredString(logText, "red");
                        break;
                    default:
                        break;
                }
            }

            builder.Append(logText);
            if (Instance == null) return;
            if (Instance._previousLog == null || (DateTime.Now - Instance._previousLog?.Item2)?.TotalMilliseconds > 5)
            {
                Instance.Logs.Add(builder.ToString());
                Instance._previousLog = (logText, DateTime.Now);
            }
        }

        private string GetColoredString(string src, string color)
        {
            return string.Format("<color={0}>{1}</color>", color, src);
        }
        #endregion
    }

    public record TerminalCommand
    {
        public string command;
        public Action<string[]> process;
        public InterfaceStatus.Status status;
        public string description;
    }
}