using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace StarlightLab.VTS
{
    public class VInputField : UnityEngine.UI.InputField
    {
        private UnityEvent _onSelect = new UnityEvent();
        private UnityEvent _onDeselect = new UnityEvent();
        public UnityEvent onSelect { get { return _onSelect; } }
        public UnityEvent onDeselect { get { return _onDeselect; } }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            _onSelect.Invoke();
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            _onDeselect.Invoke();
        }
    }
}