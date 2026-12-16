// ============================================================================
// RF14 - Una pantalla de menú: un CanvasGroup que se muestra/oculta con fundido y
// recuerda cuál es su elemento inicial (firstSelected) y el último que tuvo el foco.
// ============================================================================
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WordRunner.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class MenuScreen : MonoBehaviour
    {
        public Selectable firstSelected;

        public CanvasGroup Group { get; private set; }
        public Selectable LastSelected { get; set; }

        /// <summary>Se ejecuta justo antes de mostrarse (p. ej. para refrescar estrellas).</summary>
        public System.Action Showing;
        /// <summary>Si devuelve true, Esc / B lo gestiona la pantalla y el menú no vuelve atrás.</summary>
        public System.Func<bool> ConsumeCancel;

        private void Awake() => Group = GetComponent<CanvasGroup>();

        public CanvasGroup EnsureGroup() => Group != null ? Group : (Group = GetComponent<CanvasGroup>());

        /// <summary>Da el foco al último elemento usado (o al inicial) sin sonido.</summary>
        public void SelectDefault()
        {
            var target = LastSelected != null && LastSelected.gameObject.activeInHierarchy ? LastSelected : firstSelected;
            if (target == null || EventSystem.current == null) return;
            FocusFx.Suppress();
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        private void Update()
        {
            // Recuerda dónde estaba el foco para volver ahí al regresar a esta pantalla.
            if (EventSystem.current == null || !Group.interactable) return;
            var current = EventSystem.current.currentSelectedGameObject;
            if (current != null && current.transform.IsChildOf(transform))
            {
                var selectable = current.GetComponent<Selectable>();
                if (selectable != null) LastSelected = selectable;
            }
        }
    }
}
