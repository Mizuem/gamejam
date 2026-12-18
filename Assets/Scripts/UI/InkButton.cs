using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UIGame
{
    /// <summary>
    /// A handwritten word that works as a button. While it is pointed at or selected a pencil loop is
    /// drawn round it (the Button's target graphic) and the word grows a little; it fades when it can't be used.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class InkButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public Text label;

        private Button _button;
        private Color _ink;
        private bool _pointed, _selected;
        private float _t;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _ink = label.color;
        }

        public void OnPointerEnter(PointerEventData e) => _pointed = true;
        public void OnPointerExit(PointerEventData e) => _pointed = false;
        public void OnSelect(BaseEventData e) => _selected = true;
        public void OnDeselect(BaseEventData e) => _selected = false;

        private void OnDisable()
        {
            _pointed = _selected = false;
            _t = 0f;
            label.rectTransform.localScale = Vector3.one;
        }

        private void Update()
        {
            bool on = _button.interactable && (_pointed || _selected);
            _t = Mathf.MoveTowards(_t, on ? 1f : 0f, Time.unscaledDeltaTime / 0.12f);
            label.rectTransform.localScale = Vector3.one * (1f + 0.08f * _t);
            var c = _ink;
            c.a = _button.interactable ? _ink.a : _ink.a * 0.35f;
            label.color = c;
        }
    }
}
