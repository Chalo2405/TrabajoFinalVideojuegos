// ============================================================================
// RF14 - Maquetación común de las pantallas de menú: panel central con título y una
// columna de contenido. Se crean por código y arrancan ocultas.
// ============================================================================
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class MenuLayout
    {
        /// <summary>Pantalla vacía (oculta) con título y una columna vertical centrada llamada 'content'.</summary>
        public static MenuScreen CreateScreen(Transform parent, string name, string title, out RectTransform content, float spacing = 18f)
        {
            var root = UIKit.CreateRect($"Screen_{name}", parent);
            UIKit.Stretch(root);
            var screen = root.gameObject.AddComponent<MenuScreen>();
            root.gameObject.GetComponent<CanvasGroup>().alpha = 0f;

            var titleRt = UIKit.CreateRect("Title", root);
            UIKit.Place(titleRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1400f, 120f));
            UIKit.AddText(titleRt, title, 84f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);

            content = UIKit.CreateRect("Content", root);
            UIKit.Place(content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1100f, 760f));
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            root.gameObject.SetActive(false);
            return screen;
        }
    }
}
