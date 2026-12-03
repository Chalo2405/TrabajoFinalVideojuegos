// ============================================================================
// RF14 - Estado de foco visible para cualquier elemento navegable (botón, tarjeta,
// slider...): al recibir el foco (teclado, mando o ratón) crece a 1.08 y muestra un
// borde brillante que "respira". Al perderlo vuelve a su estado normal.
// ============================================================================
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WordRunner.UI
{
    public class FocusFx : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        public const float FocusScale = 1.08f;

        /// <summary>Hasta este instante (tiempo no escalado) no suena el sonido de mover el foco.</summary>
        private static float _muteUntil;

        /// <summary>Silencia el sonido al seleccionar por código (p. ej. el primer botón de una pantalla).</summary>
        public static void Suppress(float seconds = 0.2f) => _muteUntil = Time.unscaledTime + seconds;

        [SerializeField] private RectTransform target;   // lo que crece
        [SerializeField] private Image glow;             // borde brillante
        [SerializeField] private Image body;             // fondo que se aclara
        [SerializeField] private Color bodyColor = Color.white;
        [SerializeField] private Color bodyFocusColor = Color.white;
        [SerializeField] private bool playSound = true;

        private bool _selected;
        private float _k; // 0 = sin foco, 1 = con foco

        public bool IsFocused => _selected;

        public void Setup(RectTransform scaleTarget, Image glowImage, Image bodyImage, Color normal, Color focused, bool sound = true)
        {
            target = scaleTarget;
            glow = glowImage;
            body = bodyImage;
            bodyColor = normal;
            bodyFocusColor = focused;
            playSound = sound;
        }

        /// <summary>Cambia los colores de reposo y de foco del fondo (p. ej. tarjetas bloqueadas).</summary>
        public void SetColors(Color normal, Color focused)
        {
            bodyColor = normal;
            bodyFocusColor = focused;
            if (body != null) body.color = normal;
        }

        private void Update()
        {
            float goal = _selected ? 1f : 0f;
            if (Mathf.Approximately(_k, goal) && !_selected) return;

            _k = Mathf.MoveTowards(_k, goal, Time.unscaledDeltaTime / 0.12f);
            float eased = Mathf.SmoothStep(0f, 1f, _k);
            if (target != null) target.localScale = Vector3.one * Mathf.Lerp(1f, FocusScale, eased);
            if (glow != null)
            {
                var c = glow.color;
                float pulse = _selected ? 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
                c.a = eased * pulse;
                glow.color = c;
            }
            if (body != null) body.color = Color.Lerp(bodyColor, bodyFocusColor, eased);
        }

        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
            // La pantalla recuerda este elemento para devolverle el foco al volver a ella.
            var screen = GetComponentInParent<MenuScreen>();
            if (screen != null) screen.LastSelected = GetComponent<Selectable>();
            if (playSound && Time.unscaledTime > _muteUntil) UIAudio.PlayMove();
        }

        public void OnDeselect(BaseEventData eventData) => _selected = false;

        // El ratón comparte el foco con el teclado y el mando.
        public void OnPointerEnter(PointerEventData eventData)
        {
            var selectable = GetComponent<Selectable>();
            if (selectable != null && selectable.IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        private void OnDisable()
        {
            _selected = false;
            _k = 0f;
            if (target != null) target.localScale = Vector3.one;
            if (glow != null) { var c = glow.color; c.a = 0f; glow.color = c; }
            if (body != null) body.color = bodyColor;
        }
    }
}
