// ============================================================================
// RF11 + RF14 - Pantalla de logros: una tarjeta por logro de achievements.json con
// su insignia, nombre, condición y el progreso (por ejemplo "2 / 3" niveles seguidos
// sin error). Los conseguidos se ven en color; los pendientes, apagados.
// Se vuelve a dibujar cada vez que se abre.
// ============================================================================
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Learning;

namespace WordRunner.UI
{
    public class AchievementsScreen : MonoBehaviour
    {
        private static readonly Vector2 CardSize = new Vector2(620f, 104f);
        private RectTransform _grid;
        private TextMeshProUGUI _summary;

        public int UnlockedShown { get; private set; }
        public int TotalShown { get; private set; }

        public static MenuScreen Build(Transform parent, UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, "Logros", "Logros", out var content, spacing: 18f);
            var view = screen.gameObject.AddComponent<AchievementsScreen>();

            var summary = UIKit.CreateRect("Summary", content);
            summary.sizeDelta = new Vector2(1100f, 40f);
            view._summary = UIKit.AddText(summary, "", 30f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);

            view._grid = UIKit.CreateRect("Cards", content);
            var grid = view._grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = CardSize;
            grid.spacing = new Vector2(24f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            var back = MenuButton.Create(content, "Volver", onBack, new Vector2(420f, 84f));
            screen.firstSelected = back;
            screen.Showing = view.Rebuild;
            view.Rebuild();
            return screen;
        }

        private void Rebuild()
        {
            foreach (Transform child in _grid)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            var profile = LearningProfile.Current;
            var defs = AchievementCatalog.Default.achievements;
            int rows = Mathf.Max(1, Mathf.CeilToInt(defs.Count / 2f));
            _grid.sizeDelta = new Vector2(CardSize.x * 2f + 24f, rows * CardSize.y + (rows - 1) * 12f);

            int unlocked = 0;
            foreach (var def in defs)
            {
                bool done = profile.Achievements.IsUnlocked(def.id);
                if (done) unlocked++;
                CreateCard(def, done, profile.Achievements.Progress(def, profile));
            }
            UnlockedShown = unlocked;
            TotalShown = defs.Count;
            _summary.text = $"Conseguidos {unlocked} de {defs.Count}";
        }

        private void CreateCard(AchievementDefinition def, bool done, (float current, float target) progress)
        {
            var font = UITheme.Current.bodyFont;
            var card = UIKit.CreateRect($"Achievement_{def.id}", _grid);
            UIKit.AddImage(card, done ? MenuButton.Focused : new Color(0.12f, 0.14f, 0.19f, 0.9f), 26f);

            var medal = UIKit.CreateRect("Medal", card);
            UIKit.Place(medal, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(76f, 76f));
            UIKit.AddImage(medal, done ? WordRunnerPalette.Pronoun : new Color(1f, 1f, 1f, 0.12f), 38f);
            var icon = UIKit.CreateRect("Icon", medal);
            UIKit.Stretch(icon);
            UIKit.AddText(icon, def.icon ?? "?", 28f, done ? UIKit.ChipText : new Color(1f, 1f, 1f, 0.45f), FontStyles.Bold, TextAlignmentOptions.Center, font);

            var title = UIKit.CreateRect("Title", card);
            UIKit.Place(title, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(104f, -8f), new Vector2(380f, 36f));
            UIKit.AddText(title, def.title, 28f, done ? WordRunnerPalette.Text : new Color(1f, 1f, 1f, 0.6f), FontStyles.Bold, TextAlignmentOptions.Left, font);

            var desc = UIKit.CreateRect("Description", card);
            UIKit.Place(desc, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(104f, -44f), new Vector2(500f, 54f));
            UIKit.AddText(desc, def.description, 18f, new Color(1f, 1f, 1f, done ? 0.8f : 0.5f), FontStyles.Normal, TextAlignmentOptions.TopLeft, font, wrap: true);

            var state = UIKit.CreateRect("State", card);
            UIKit.Place(state, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(150f, 32f));
            string stateText = done ? "Conseguido" : $"{Mathf.FloorToInt(progress.current)} / {Mathf.CeilToInt(progress.target)}";
            UIKit.AddText(state, stateText, 22f, done ? WordRunnerPalette.Correct : WordRunnerPalette.Warning, FontStyles.Bold, TextAlignmentOptions.Right, font);
        }
    }
}
