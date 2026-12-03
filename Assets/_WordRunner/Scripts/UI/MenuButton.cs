// ============================================================================
// RF14 - Botón de menú redondeado con foco visible (escala 1.08 + borde brillante)
// y sonido al confirmar. MenuButton.Create instancia el prefab guardado en el UITheme
// (Prefabs/UI/MenuButton) y, si no existe, construye la misma jerarquía por código.
// ============================================================================
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class MenuButton
    {
        public static readonly Color Normal = new Color(0.051f, 0.106f, 0.165f, 0.92f);
        public static readonly Color Focused = new Color(0.12f, 0.2f, 0.3f, 0.98f);
        public static readonly Color FocusGlow = WordRunnerPalette.Pronoun;

        /// <summary>Crea un botón con texto. 'onClick' se ejecuta tras el sonido de confirmar.</summary>
        public static Button Create(Transform parent, string label, UnityAction onClick, Vector2 size, float fontSize = 40f)
        {
            var prefab = UITheme.Current.menuButtonPrefab;
            var root = prefab != null
                ? Object.Instantiate(prefab, parent).GetComponent<RectTransform>()
                : BuildHierarchy(parent);
            root.name = $"Button_{label}";
            root.sizeDelta = size;

            var text = root.GetComponentInChildren<TextMeshProUGUI>(true);
            text.text = label;
            text.fontSize = fontSize;
            if (UITheme.Current.bodyFont != null) text.font = UITheme.Current.bodyFont;

            var button = root.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(UIAudio.PlayConfirm);
            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>Jerarquía del botón (la usa Create y el guardado del prefab).</summary>
        public static RectTransform BuildHierarchy(Transform parent)
        {
            var root = UIKit.CreateRect("Button", parent);
            root.sizeDelta = new Vector2(520f, 84f);

            // Raíz transparente que recibe los clics; el contenido crece sobre ella.
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var visual = UIKit.CreateRect("Visual", root);
            UIKit.Stretch(visual);

            var glowRt = UIKit.CreateRect("Glow", visual);
            UIKit.Stretch(glowRt, -8f);
            var glow = UIKit.AddImage(glowRt, new Color(FocusGlow.r, FocusGlow.g, FocusGlow.b, 0f), 34f);

            var bodyRt = UIKit.CreateRect("Body", visual);
            UIKit.Stretch(bodyRt);
            var body = UIKit.AddImage(bodyRt, Normal, 28f);

            var labelRt = UIKit.CreateRect("Label", visual);
            UIKit.Stretch(labelRt, 12f);
            UIKit.AddText(labelRt, "Botón", 40f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center);

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;

            root.gameObject.AddComponent<FocusFx>().Setup(visual, glow, body, Normal, Focused);
            return root;
        }
    }
}
