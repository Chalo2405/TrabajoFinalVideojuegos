// ============================================================================
// RF14 - Selector de lista para las opciones (resolución): izquierda/derecha cambian
// el valor, confirmar o hacer clic pasa al siguiente.
// ============================================================================
using System;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WordRunner.UI
{
    /// <summary>Selector de lista: izquierda/derecha (o confirmar) cambian la opción.</summary>
    public class MenuSpinner : Selectable, ISubmitHandler, IPointerClickHandler
    {
        private string[] _options = new string[0];
        private TextMeshProUGUI _value;
        private int _index;

        public event Action<int> Changed;
        public int Index => _index;

        /// <summary>Quita los suscriptores (al reutilizar un prefab).</summary>
        public void ClearListeners() => Changed = null;

        public void Init(TextMeshProUGUI valueLabel, string[] options, int index)
        {
            _value = valueLabel;
            _options = options ?? new string[0];
            SetIndex(index, notify: false);
        }

        public void SetIndex(int index, bool notify = true)
        {
            if (_options.Length == 0) return;
            _index = ((index % _options.Length) + _options.Length) % _options.Length;
            if (_value != null) _value.text = $"<  {_options[_index]}  >";
            if (notify) Changed?.Invoke(_index);
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) { SetIndex(_index - 1); UIAudio.PlayMove(); eventData.Use(); }
            else if (eventData.moveDir == MoveDirection.Right) { SetIndex(_index + 1); UIAudio.PlayMove(); eventData.Use(); }
            else base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData) { SetIndex(_index + 1); UIAudio.PlayConfirm(); }
        public void OnPointerClick(PointerEventData eventData) { SetIndex(_index + 1); UIAudio.PlayConfirm(); }
    }
}
