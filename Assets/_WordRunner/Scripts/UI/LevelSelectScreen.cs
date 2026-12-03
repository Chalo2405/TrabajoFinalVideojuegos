// ============================================================================
// RF14 - Selección de nivel: una tarjeta por nivel del LevelCatalog con su nombre,
// su nivel MCER y las estrellas obtenidas. Los niveles bloqueados se ven en gris con
// un candado (se desbloquean al completar el anterior). El progreso viene de
// IProgressStore (PlayerPrefs hoy, SQLite después).
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Progression;

namespace WordRunner.UI
{
    public class LevelSelectScreen : MonoBehaviour
    {
        private const int Columns = 4;
        private static readonly Vector2 CardSize = new Vector2(340f, 430f);
        private static readonly Color LockedBody = new Color(0.17f, 0.2f, 0.26f, 0.92f);
        private static readonly Color Gold = WordRunnerPalette.Warning;

        private RectTransform _grid;
        private Button _backButton;
        private Action<int> _onPlay;
        private MenuScreen _screen;

        /// <summary>Índice del primer nivel desbloqueado que aún no se ha completado (para el botón Jugar).</summary>
        public static int FirstPendingLevel()
        {
            var catalog = LevelCatalog.Instance;
            if (catalog == null || catalog.Count == 0) return 0;
            var store = ProgressStore.Current;
            for (int i = 0; i < catalog.Count; i++)
                if (IsUnlocked(catalog, store, i) && store.GetStars(catalog.Get(i).id) == 0) return i;
            return 0;
        }

        public static bool IsUnlocked(LevelCatalog catalog, IProgressStore store, int index) =>
            index <= 0 || store.GetStars(catalog.Get(index - 1).id) > 0;

        public static MenuScreen Build(Transform parent, Action<int> onPlay, UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, "Niveles", "Seleccionar nivel", out var content, spacing: 36f);
            var view = screen.gameObject.AddComponent<LevelSelectScreen>();
            view._screen = screen;
            view._onPlay = onPlay;

            view._grid = UIKit.CreateRect("Cards", content);
            var catalog = LevelCatalog.Instance;
            int count = catalog != null ? catalog.Count : 0;
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)Columns));
            view._grid.sizeDelta = new Vector2(Columns * CardSize.x + (Columns - 1) * 36f, rows * CardSize.y + (rows - 1) * 36f);
            var gridLayout = view._grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = CardSize;
            gridLayout.spacing = new Vector2(36f, 36f);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = Columns;
            gridLayout.childAlignment = TextAnchor.UpperCenter;

            view._backButton = MenuButton.Create(content, "Volver", onBack, new Vector2(420f, 84f));
            screen.Showing = view.Rebuild;
            view.Rebuild();
            return screen;
        }

        /// <summary>Vuelve a crear las tarjetas con el progreso actual (se llama cada vez que se muestra).</summary>
        private void Rebuild()
        {
            foreach (Transform child in _grid)
            {
                child.gameObject.SetActive(false); // el layout ignora los inactivos mientras se destruyen
                Destroy(child.gameObject);
            }

            var catalog = LevelCatalog.Instance;
            var store = ProgressStore.Current;
            var cards = new List<Selectable>();

            if (catalog == null || catalog.Count == 0)
            {
                var empty = UIKit.CreateRect("Empty", _grid);
                UIKit.AddText(empty, "No hay niveles en el catálogo", 40f, WordRunnerPalette.Text, FontStyles.Italic);
            }
            else
            {
                for (int i = 0; i < catalog.Count; i++)
                    cards.Add(CreateCard(catalog.Get(i), i, IsUnlocked(catalog, store, i), store.GetStars(catalog.Get(i).id)));
            }

            // Navegación explícita: izquierda/derecha por filas, arriba/abajo entre filas y hacia "Volver".
            for (int i = 0; i < cards.Count; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                bool firstInRow = i % Columns == 0, lastInRow = i % Columns == Columns - 1;
                nav.selectOnLeft = !firstInRow ? cards[i - 1] : null;
                nav.selectOnRight = !lastInRow && i + 1 < cards.Count ? cards[i + 1] : null;
                nav.selectOnUp = i - Columns >= 0 ? cards[i - Columns] : _backButton;
                nav.selectOnDown = i + Columns < cards.Count ? cards[i + Columns] : _backButton;
                cards[i].navigation = nav;
            }
            var backNav = new Navigation { mode = Navigation.Mode.Explicit };
            if (cards.Count > 0)
            {
                backNav.selectOnUp = cards[cards.Count - 1];
                backNav.selectOnDown = cards[0];
            }
            _backButton.navigation = backNav;

            _screen.firstSelected = cards.Count > 0 ? cards[FirstCardIndex(catalog, store)] : _backButton;
            _screen.LastSelected = null;
        }

        private static int FirstCardIndex(LevelCatalog catalog, IProgressStore store) =>
            Mathf.Clamp(FirstPendingLevel(), 0, Mathf.Max(0, catalog.Count - 1));

        private Selectable CreateCard(LevelData level, int index, bool unlocked, int stars)
        {
            var root = UIKit.CreateRect($"Card_{index + 1}", _grid);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var visual = UIKit.CreateRect("Visual", root);
            UIKit.Stretch(visual);
            var glowRt = UIKit.CreateRect("Glow", visual);
            UIKit.Stretch(glowRt, -10f);
            var glow = UIKit.AddImage(glowRt, new Color(MenuButton.FocusGlow.r, MenuButton.FocusGlow.g, MenuButton.FocusGlow.b, 0f), 44f);
            var bodyRt = UIKit.CreateRect("Body", visual);
            UIKit.Stretch(bodyRt);
            Color normal = unlocked ? MenuButton.Normal : LockedBody;
            Color focused = unlocked ? MenuButton.Focused : new Color(0.24f, 0.28f, 0.35f, 0.95f);
            var body = UIKit.AddImage(bodyRt, normal, 40f);

            Color textColor = unlocked ? WordRunnerPalette.Text : new Color(0.62f, 0.66f, 0.72f, 1f);

            // Número del nivel (grande) y nombre.
            var number = UIKit.CreateRect("Number", visual);
            UIKit.Place(number, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -14f), new Vector2(150f, 130f));
            UIKit.AddText(number, (index + 1).ToString(), 110f, unlocked ? WordRunnerPalette.Pronoun : textColor, FontStyles.Bold,
                TextAlignmentOptions.TopLeft, UITheme.Current.titleFont);

            var name = UIKit.CreateRect("Name", visual);
            UIKit.Place(name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(300f, 100f));
            UIKit.AddText(name, level.displayName, 38f, textColor, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont, wrap: true);

            // Insignia del nivel MCER.
            var cefr = UIKit.CreateRect("Cefr", visual);
            UIKit.Place(cefr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -28f), new Vector2(96f, 52f));
            Color cefrColor = level.cefrLevel == CefrLevel.A1 ? WordRunnerPalette.Correct : WordRunnerPalette.Warning;
            if (!unlocked) cefrColor = new Color(0.4f, 0.44f, 0.5f, 1f);
            UIKit.AddImage(cefr, cefrColor, 22f);
            var cefrText = UIKit.CreateRect("Text", cefr);
            UIKit.Stretch(cefrText);
            UIKit.AddText(cefrText, level.cefrLevel.ToString(), 32f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);

            if (unlocked) AddStars(visual, stars);
            else AddPadlock(visual);

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            int captured = index;
            button.onClick.AddListener(() =>
            {
                if (unlocked) { UIAudio.PlayConfirm(); _onPlay?.Invoke(captured); }
                else { UIAudio.PlayBack(); StartCoroutine(Shake(visual)); }
            });
            root.gameObject.AddComponent<FocusFx>().Setup(visual, glow, body, normal, focused);
            return button;
        }

        private static void AddStars(RectTransform parent, int earned)
        {
            for (int s = 0; s < 3; s++)
            {
                var star = UIKit.CreateRect($"Star{s}", parent);
                UIKit.Place(star, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((s - 1) * 92f, 46f + (s == 1 ? 14f : 0f)), new Vector2(84f, 84f));
                var image = UIKit.AddImage(star, s < earned ? Gold : new Color(1f, 1f, 1f, 0.16f));
                image.sprite = UIKit.Star;
            }
        }

        private static void AddPadlock(RectTransform parent)
        {
            Color metal = new Color(0.62f, 0.66f, 0.72f, 1f);

            // El arco se dibuja primero: el cuerpo tapa su mitad inferior.
            var shackle = UIKit.CreateRect("Shackle", parent);
            UIKit.Place(shackle, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 98f), new Vector2(104f, 104f));
            var shackleImage = UIKit.AddImage(shackle, metal);
            shackleImage.sprite = UIKit.Ring;

            var body = UIKit.CreateRect("LockBody", parent);
            UIKit.Place(body, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(128f, 100f));
            UIKit.AddImage(body, metal, 22f);
            var keyhole = UIKit.CreateRect("Keyhole", body);
            UIKit.Place(keyhole, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
            var keyholeImage = UIKit.AddImage(keyhole, new Color(0.15f, 0.18f, 0.24f, 1f));
            keyholeImage.sprite = UIKit.Circle;
        }

        private static IEnumerator Shake(RectTransform target)
        {
            yield return Tween.Run(0.3f, Ease.Linear, k =>
            {
                if (target != null) target.anchoredPosition = new Vector2(Mathf.Sin(k * 50f) * 14f * (1f - k), 0f);
            }, unscaled: true);
            if (target != null) target.anchoredPosition = Vector2.zero;
        }
    }
}
