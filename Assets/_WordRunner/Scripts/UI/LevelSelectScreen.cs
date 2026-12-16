// ============================================================================
// RF14 + RF6 - Selección de nivel. Con la dificultad dinámica los niveles son
// NIVELES DE INGLÉS (A1 · Inicial ... A2 · Avanzado), no mapas fijos. Cada tarjeta
// muestra su número, su nombre, su MCER, qué cambia en ese nivel (oraciones,
// distractores, velocidad) y las mejores estrellas conseguidas jugando en él.
// Se desbloquean al completar el anterior y se vuelven a bloquear si se pierde en ellos.
// Elegir uno empieza una partida nueva (generada al azar) en ese nivel; desde ahí
// la dificultad sigue subiendo o bajando según el desempeño.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Learning;
using WordRunner.Levels;
using WordRunner.Progression;

namespace WordRunner.UI
{
    public class LevelSelectScreen : MonoBehaviour
    {
        private const int Columns = 3;
        private static readonly Vector2 CardSize = new Vector2(340f, 262f);
        private static readonly Color LockedBody = new Color(0.17f, 0.2f, 0.26f, 0.92f);
        private static readonly Color Gold = WordRunnerPalette.Warning;

        private RectTransform _grid;
        private TextMeshProUGUI _current;
        private Button _backButton;
        private Action<int> _onPlay;
        private MenuScreen _screen;

        /// <summary>Id con el que se guardan las estrellas de un nivel de inglés.</summary>
        public static string StageId(int tier) => $"tier_{tier}";

        /// <summary>Nivel de inglés actual del jugador (el botón Jugar continúa desde aquí).</summary>
        public static int FirstPendingLevel() => LearningProfile.Current.CurrentTier;

        /// <summary>
        /// Desbloqueados: hasta el nivel actual del jugador. Si pierde en su nivel más alto baja uno
        /// y ese nivel vuelve a bloquearse hasta que supere el anterior.
        /// </summary>
        public static bool IsUnlocked(int tier) => tier <= LearningProfile.Current.CurrentTier;

        public static MenuScreen Build(Transform parent, Action<int> onPlay, UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, "Niveles", "Seleccionar nivel", out var content, spacing: 30f);
            var view = screen.gameObject.AddComponent<LevelSelectScreen>();
            view._screen = screen;
            view._onPlay = onPlay;

            var current = UIKit.CreateRect("Current", content);
            current.sizeDelta = new Vector2(1100f, 44f);
            view._current = UIKit.AddText(current, "", 32f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
            view._current.richText = true;

            view._grid = UIKit.CreateRect("Cards", content);
            int count = DifficultyConfig.Default.TierCount;
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)Columns));
            view._grid.sizeDelta = new Vector2(Columns * CardSize.x + (Columns - 1) * 30f, rows * CardSize.y + (rows - 1) * 30f);
            var gridLayout = view._grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = CardSize;
            gridLayout.spacing = new Vector2(30f, 30f);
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

            var config = DifficultyConfig.Default;
            var store = ProgressStore.Current;
            var profile = LearningProfile.Current;
            _current.text = $"Tu nivel actual: <color={UIKit.Hex(WordRunnerPalette.Pronoun)}>{profile.CurrentTierInfo.nameEs}</color>" +
                            "   ·   3 vidas por nivel: complétalo para subir";

            var cards = new List<Selectable>();
            for (int i = 0; i < config.TierCount; i++)
                cards.Add(CreateCard(config.Get(i), i, IsUnlocked(i), store.GetStars(StageId(i)), i == profile.CurrentTier));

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

            _screen.firstSelected = cards.Count > 0 ? cards[Mathf.Clamp(profile.CurrentTier, 0, cards.Count - 1)] : _backButton;
            _screen.LastSelected = null;
        }

        /// <summary>«Nivel 1 · Pradera del atardecer» se muestra como «Pradera del atardecer».</summary>
        public static string CardTitle(LevelData level)
        {
            string title = level.displayName ?? "";
            int separator = title.IndexOf('·');
            return separator >= 0 ? title.Substring(separator + 1).Trim() : title;
        }

        /// <summary>Jerarquía de una tarjeta de nivel de inglés.</summary>
        public static RectTransform BuildCardHierarchy(Transform parent)
        {
            var root = UIKit.CreateRect("Card", parent);
            root.sizeDelta = CardSize;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var visual = UIKit.CreateRect("Visual", root);
            UIKit.Stretch(visual);
            var glowRt = UIKit.CreateRect("Glow", visual);
            UIKit.Stretch(glowRt, -10f);
            var glow = UIKit.AddImage(glowRt, new Color(MenuButton.FocusGlow.r, MenuButton.FocusGlow.g, MenuButton.FocusGlow.b, 0f), 40f);
            var bodyRt = UIKit.CreateRect("Body", visual);
            UIKit.Stretch(bodyRt);
            var body = UIKit.AddImage(bodyRt, MenuButton.Normal, 36f);

            var number = UIKit.CreateRect("Number", visual);
            UIKit.Place(number, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -8f), new Vector2(100f, 90f));
            UIKit.AddText(number, "1", 76f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.TopLeft);

            var cefr = UIKit.CreateRect("Cefr", visual);
            UIKit.Place(cefr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(86f, 46f));
            UIKit.AddImage(cefr, WordRunnerPalette.Correct, 20f);
            var cefrText = UIKit.CreateRect("Text", cefr);
            UIKit.Stretch(cefrText);
            UIKit.AddText(cefrText, "A1", 28f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center);

            var name = UIKit.CreateRect("Name", visual);
            UIKit.Place(name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(310f, 44f));
            UIKit.AddText(name, "Nivel", 34f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center);

            var info = UIKit.CreateRect("Info", visual);
            UIKit.Place(info, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(310f, 30f));
            UIKit.AddText(info, "", 21f, new Color(1f, 1f, 1f, 0.7f), FontStyles.Normal, TextAlignmentOptions.Center);

            var stars = UIKit.CreateRect("Stars", visual);
            UIKit.Stretch(stars);
            for (int s = 0; s < 3; s++)
            {
                var star = UIKit.CreateRect($"Star{s}", stars);
                UIKit.Place(star, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((s - 1) * 66f, 18f + (s == 1 ? 8f : 0f)), new Vector2(58f, 58f));
                UIKit.AddImage(star, new Color(1f, 1f, 1f, 0.16f)).sprite = UIKit.Star;
            }

            var current = UIKit.CreateRect("CurrentTag", visual);
            UIKit.Place(current, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(150f, 34f));
            UIKit.AddImage(current, WordRunnerPalette.Pronoun, 16f);
            var currentText = UIKit.CreateRect("Text", current);
            UIKit.Stretch(currentText);
            UIKit.AddText(currentText, "TU NIVEL", 20f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center);
            current.gameObject.SetActive(false);

            var padlock = UIKit.CreateRect("Padlock", visual);
            UIKit.Stretch(padlock);
            Color metal = new Color(0.62f, 0.66f, 0.72f, 1f);
            var shackle = UIKit.CreateRect("Shackle", padlock);
            UIKit.Place(shackle, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(60f, 60f));
            UIKit.AddImage(shackle, metal).sprite = UIKit.Ring;
            var lockBody = UIKit.CreateRect("LockBody", padlock);
            UIKit.Place(lockBody, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(78f, 58f));
            UIKit.AddImage(lockBody, metal, 16f);
            padlock.gameObject.SetActive(false);

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            root.gameObject.AddComponent<FocusFx>().Setup(visual, glow, body, MenuButton.Normal, MenuButton.Focused);
            return root;
        }

        private Selectable CreateCard(DifficultyTier tier, int index, bool unlocked, int stars, bool isCurrent)
        {
            var root = BuildCardHierarchy(_grid);
            root.name = $"Card_{index + 1}";
            var visual = (RectTransform)root.Find("Visual");
            var bodyFont = UITheme.Current.bodyFont;
            var titleFont = UITheme.Current.titleFont;

            Color normal = unlocked ? MenuButton.Normal : LockedBody;
            Color focused = unlocked ? MenuButton.Focused : new Color(0.24f, 0.28f, 0.35f, 0.95f);
            Color textColor = unlocked ? WordRunnerPalette.Text : new Color(0.62f, 0.66f, 0.72f, 1f);

            var number = visual.Find("Number").GetComponent<TextMeshProUGUI>();
            number.text = (index + 1).ToString();
            number.color = unlocked ? DifficultyHud.TierColor(index) : textColor;
            if (titleFont != null) number.font = titleFont;

            var name = visual.Find("Name").GetComponent<TextMeshProUGUI>();
            name.text = tier.nameEs;
            name.color = textColor;
            if (bodyFont != null) name.font = bodyFont;

            var info = visual.Find("Info").GetComponent<TextMeshProUGUI>();
            // Cada nivel de inglés tiene su propio mapa: se muestra su nombre.
            var map = LevelCatalog.Instance != null ? LevelCatalog.Instance.Get(index) : null;
            info.text = map != null ? CardTitle(map) : $"{tier.sentencesPerStage} oraciones · {tier.distractors} distractores";
            if (bodyFont != null) info.font = bodyFont;

            var cefr = visual.Find("Cefr");
            Color cefrColor = tier.cefr == CefrLevel.A1 ? WordRunnerPalette.Correct : WordRunnerPalette.Warning;
            cefr.GetComponent<Image>().color = unlocked ? cefrColor : new Color(0.4f, 0.44f, 0.5f, 1f);
            var cefrText = cefr.Find("Text").GetComponent<TextMeshProUGUI>();
            cefrText.text = tier.cefr.ToString();
            if (bodyFont != null) cefrText.font = bodyFont;

            var starsGroup = visual.Find("Stars");
            starsGroup.gameObject.SetActive(unlocked);
            for (int s = 0; s < 3; s++)
                starsGroup.Find($"Star{s}").GetComponent<Image>().color = s < stars ? Gold : new Color(1f, 1f, 1f, 0.16f);
            visual.Find("Padlock").gameObject.SetActive(!unlocked);
            visual.Find("CurrentTag").gameObject.SetActive(isCurrent);

            root.GetComponent<FocusFx>().SetColors(normal, focused);

            var button = root.GetComponent<Button>();
            int captured = index;
            button.onClick.AddListener(() =>
            {
                if (unlocked) { UIAudio.PlayConfirm(); _onPlay?.Invoke(captured); }
                else { UIAudio.PlayBack(); StartCoroutine(Shake(visual)); }
            });
            return button;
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
