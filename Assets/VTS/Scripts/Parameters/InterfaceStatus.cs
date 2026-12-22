using UnityEngine;

namespace StarlightLab.VTS
{
    public class InterfaceStatus
    {
        public enum Status
        {
            Running,
            Pause,
            Typing
        }

        private static Status _current = Status.Running;
        public static Status Current
        {
            get { return _current; }
            set
            {
                _current = value;
                // Cursor.lockState = _current == Status.Running ? CursorLockMode.Locked : CursorLockMode.None;
            }
        }
    }
}