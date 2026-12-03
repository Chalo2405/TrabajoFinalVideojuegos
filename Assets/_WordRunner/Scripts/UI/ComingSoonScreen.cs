// ============================================================================
// RF14 - Pantallas "Perfil" y "Logros": diseño final (marco, cabecera y filas vacías)
// con el contenido marcado como "Próximamente". Se completan en la entrega final.
// ============================================================================
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class ComingSoonScreen
    {
        public static MenuScreen Build(Transform parent, string name, string title, string description, UnityEngine.Events.UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, name, title, out var content, spacing: 24f);

            // Tarjeta con el diseño del contenido futuro.
            var card = UIKit.CreateRect("Card", content);
            card.sizeDelta = new Vector2(1000f, 460f);
            UIKit.AddImage(card, WordRunnerPalette.Panel, 36f);

            var header = UIKit.CreateRect("Description", card);
            UIKit.Place(header, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(900f, 60f));
            UIKit.AddText(header, description, 30f, new Color(WordRunnerPalette.Text.r, WordRunnerPalette.Text.g, WordRunnerPalette.Text.b, 0.8f),
                FontStyles.Normal, TextAlignmentOptions.Center, UITheme.Current.bodyFont);

            // Filas "esqueleto": icono + dos barras, para mostrar cómo se verá.
            for (int i = 0; i < 3; i++)
            {
                float y = -120f - i * 82f;
                var row = UIKit.CreateRect($"SkeletonRow{i}", card);
                UIKit.Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(860f, 66f));
                UIKit.AddImage(row, new Color(1f, 1f, 1f, 0.06f), 24f);

                var icon = UIKit.CreateRect("Icon", row);
                UIKit.Place(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(42f, 42f));
                var iconImage = UIKit.AddImage(icon, new Color(1f, 1f, 1f, 0.15f));
                iconImage.sprite = UIKit.Circle;

                var bar1 = UIKit.CreateRect("Bar1", row);
                UIKit.Place(bar1, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(84f, 10f), new Vector2(380f - i * 50f, 14f));
                UIKit.AddImage(bar1, new Color(1f, 1f, 1f, 0.16f), 7f);
                var bar2 = UIKit.CreateRect("Bar2", row);
                UIKit.Place(bar2, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(84f, -12f), new Vector2(240f, 10f));
                UIKit.AddImage(bar2, new Color(1f, 1f, 1f, 0.09f), 5f);
            }

            // Sello "Próximamente" encima.
            var badge = UIKit.CreateRect("Badge", card);
            UIKit.Place(badge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(520f, 110f));
            badge.localRotation = Quaternion.Euler(0f, 0f, -4f);
            UIKit.AddImage(badge, new Color(WordRunnerPalette.Warning.r, WordRunnerPalette.Warning.g, WordRunnerPalette.Warning.b, 0.96f), 30f);
            var badgeText = UIKit.CreateRect("Text", badge);
            UIKit.Stretch(badgeText);
            UIKit.AddText(badgeText, "Próximamente", 62f, MenuButton.Normal, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);

            var back = MenuButton.Create(content, "Volver", onBack, new Vector2(420f, 84f));
            screen.firstSelected = back;
            MenuNav.Vertical(new System.Collections.Generic.List<Selectable> { back });
            return screen;
        }
    }
}
