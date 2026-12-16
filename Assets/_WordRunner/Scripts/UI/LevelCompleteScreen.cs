// ============================================================================
// RF7 - Pantalla de nivel completado. Aparece al recibir LevelCompleted y muestra:
// las estrellas apareciendo una por una (una por cada vida que quedó), el resumen del nivel, la XP y las monedas
// ganadas (con cuenta animada), cómo cambió el nivel de inglés en la partida (RF6)
// y los botones Siguiente nivel / Reintentar / Menú.
//
// PATRÓN OBSERVER: solo escucha LevelCompleted. Las recompensas las calcula con
// RewardCalculator y la misma configuración que usa el ProgressionManager, por lo que
// coinciden con lo que se otorga sin que esta vista conozca al manager.
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Learning;
using WordRunner.Levels;
using WordRunner.Progression;

namespace WordRunner.UI
{
    public class LevelCompleteScreen : MonoBehaviour
    {
        private CanvasGroup _root;
        private RectTransform _panel;
        private readonly RectTransform[] _stars = new RectTransform[3];
        private readonly Image[] _starImages = new Image[3];
        private TextMeshProUGUI _summary, _xpText, _coinsText, _tierLine;

        /// <summary>Texto del cambio de nivel de inglés mostrado (para pruebas).</summary>
        public string TierLine => _tierLine != null ? _tierLine.text : "";
        private Button _next, _retry, _menu;
        private UIConfetti _confetti;
        private Coroutine _routine;
        private bool _shown;

        private void Awake()
        {
            UIKit.EnsureCanvas(gameObject);
            UIEventSystem.Ensure();
            Build();
        }

        private void OnEnable() => GameEvents.LevelCompleted += OnLevelCompleted;
        private void OnDisable() => GameEvents.LevelCompleted -= OnLevelCompleted;
        private void OnDestroy() { if (_shown) InputHub.SetGameplayEnabled(true); }

        // ------------------------------------------------------------------
        private void Build()
        {
            var root = (RectTransform)transform;
            UIKit.Stretch(root);
            _root = gameObject.AddComponent<CanvasGroup>();
            _root.alpha = 0f;
            _root.blocksRaycasts = false;
            _root.interactable = false;

            var dim = UIKit.CreateRect("Dim", root);
            UIKit.Stretch(dim);
            UIKit.AddImage(dim, new Color(0.03f, 0.05f, 0.1f, 0.78f));

            _panel = UIKit.CreateRect("Panel", root);
            UIKit.Place(_panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 860f));
            UIKit.AddImage(_panel, WordRunnerPalette.Panel, 56f);

            var title = UIKit.CreateRect("Title", _panel);
            UIKit.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(940f, 110f));
            UIKit.AddText(title, "¡Nivel completado!", 84f, WordRunnerPalette.Correct, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);

            // Estrellas (aparecen una por una).
            for (int i = 0; i < 3; i++)
            {
                var star = UIKit.CreateRect($"Star{i}", _panel);
                float y = i == 1 ? -170f : -200f;
                UIKit.Place(star, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((i - 1) * 190f, y), new Vector2(170f, 170f));
                _starImages[i] = UIKit.AddImage(star, new Color(1f, 1f, 1f, 0.14f));
                _starImages[i].sprite = UIKit.Star;
                _stars[i] = star;
            }

            var summary = UIKit.CreateRect("Summary", _panel);
            UIKit.Place(summary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(900f, 56f));
            _summary = UIKit.AddText(summary, "", 34f, new Color(WordRunnerPalette.Text.r, WordRunnerPalette.Text.g, WordRunnerPalette.Text.b, 0.85f),
                FontStyles.Normal, TextAlignmentOptions.Center, UITheme.Current.bodyFont);

            // Recompensas.
            _xpText = RewardRow(_panel, "XP", new Vector2(-210f, -490f), WordRunnerPalette.Correct);
            _coinsText = RewardRow(_panel, "Monedas", new Vector2(210f, -490f), WordRunnerPalette.Warning);

            // Nivel de inglés: con qué nivel empezó la partida y con cuál termina.
            var tierRt = UIKit.CreateRect("TierLine", _panel);
            UIKit.Place(tierRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -652f), new Vector2(920f, 56f));
            _tierLine = UIKit.AddText(tierRt, "", 34f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
            _tierLine.richText = true;

            // Botones.
            var buttons = UIKit.CreateRect("Buttons", _panel);
            UIKit.Place(buttons, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(940f, 100f));
            var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var size = new Vector2(290f, 84f);
            _next = MenuButton.Create(buttons, "Siguiente nivel", () =>
            {
                Leave();
                // El nivel que sigue al completado (si se repetía uno inferior, el siguiente a ese).
                var learning = LearningDirector.Instance;
                if (learning != null && learning.Difficulty != null) SceneTransition.ToLevel(learning.NextTier);
                else SceneTransition.ToNextLevel();
            }, size, 34f);
            _retry = MenuButton.Create(buttons, "Reintentar", () => { Leave(); SceneTransition.Restart(); }, size, 34f);
            _menu = MenuButton.Create(buttons, "Menú", () => { Leave(); SceneTransition.ToMainMenu(); }, size, 34f);

            _confetti = UIKit.CreateRect("Confetti", root).gameObject.AddComponent<UIConfetti>();
            UIKit.Stretch((RectTransform)_confetti.transform);

            gameObject.SetActive(true);
        }

        private static TextMeshProUGUI RewardRow(RectTransform parent, string label, Vector2 position, Color color)
        {
            var box = UIKit.CreateRect($"Reward_{label}", parent);
            UIKit.Place(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, new Vector2(380f, 150f));
            UIKit.AddImage(box, new Color(1f, 1f, 1f, 0.07f), 30f);

            var labelRt = UIKit.CreateRect("Label", box);
            UIKit.Place(labelRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(360f, 40f));
            UIKit.AddText(labelRt, label, 28f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);

            var valueRt = UIKit.CreateRect("Value", box);
            UIKit.Place(valueRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(360f, 90f));
            return UIKit.AddText(valueRt, "+0", 70f, color, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);
        }

        private static void Leave() => InputHub.SetGameplayEnabled(true);

        private void Update()
        {
            // Si se hizo clic en el fondo y el foco se perdió, se devuelve al primer botón para
            // que el teclado y el mando sigan funcionando.
            if (!_root.interactable) return;
            var system = UnityEngine.EventSystems.EventSystem.current;
            if (system == null) return;
            var selected = system.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy) return;
            FocusFx.Suppress();
            system.SetSelectedGameObject((_next.gameObject.activeSelf ? _next : _retry).gameObject);
        }

        // ------------------------------------------------------------------
        private void OnLevelCompleted(LevelResult result)
        {
            if (result == null) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Show(result));
        }

        private IEnumerator Show(LevelResult result)
        {
            // Un fotograma de espera: así el LearningDirector ya aplicó la subida de nivel.
            yield return null;
            _shown = true;
            InputHub.SetGameplayEnabled(false); // el salto y el envío no deben actuar detrás de la pantalla

            // Con la dificultad dinámica siempre hay una partida siguiente (se genera al momento).
            var learning = LearningDirector.Instance;
            var catalog = LevelCatalog.Instance;
            bool hasNext = learning != null && learning.Difficulty != null
                || catalog != null && SceneFlow.CurrentLevelIndex + 1 < catalog.Count;
            _tierLine.text = learning != null && learning.Difficulty != null ? DescribeTierChange(learning.LastChange.previousTier, learning.LastChange.newTier) : "";
            _next.gameObject.SetActive(hasNext);
            var selectables = new List<Selectable>();
            if (hasNext) selectables.Add(_next);
            selectables.Add(_retry);
            selectables.Add(_menu);
            MenuNav.Horizontal(selectables);

            for (int i = 0; i < 3; i++)
            {
                _stars[i].localScale = Vector3.one;
                _starImages[i].color = new Color(1f, 1f, 1f, 0.14f);
            }
            var reward = RewardCalculator.ForWholeLevel(ProgressionConfig.Instance, result);
            _xpText.text = "+0";
            _coinsText.text = "+0";
            _summary.text = $"Oraciones {result.sentencesCorrect}/{result.sentencesTotal}   ·   Errores {result.mistakes}   ·   Tiempo {FormatTime(result.timeSeconds)}";

            // Aparece la pantalla.
            _root.blocksRaycasts = true;
            yield return Tween.Run(0.3f, Ease.OutQuad, k => _root.alpha = k, unscaled: true);
            _panel.localScale = Vector3.one;

            // Estrellas, una por una.
            int stars = Mathf.Clamp(result.stars, 0, 3);
            for (int i = 0; i < stars; i++)
            {
                yield return new WaitForSecondsRealtime(0.45f);
                UIAudio.PlayStar(i);
                var image = _starImages[i];
                var rt = _stars[i];
                image.color = WordRunnerPalette.Warning;
                yield return Tween.Run(0.4f, Ease.OutBack, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, k), unscaled: true);
                _confetti.BurstFrom(rt, 14, 700f, 90f);
            }
            if (stars == 3) _confetti.BurstFrom(_panel, 70, 1200f, 80f);

            // Recompensas con cuenta animada.
            yield return new WaitForSecondsRealtime(0.3f);
            StartCoroutine(CountUp(_coinsText, reward.Coins, withSound: true));
            yield return CountUp(_xpText, reward.Xp, withSound: false);

            // Botones habilitados y con foco.
            _root.interactable = true;
            FocusFx.Suppress();
            var first = hasNext ? _next : _retry;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(first.gameObject);
            _routine = null;
        }

        /// <summary>Texto del cambio de nivel de inglés: en verde si sube, en naranja si baja.</summary>
        public static string DescribeTierChange(int from, int to)
        {
            var cfg = DifficultyConfig.Default;
            string a = cfg.Get(from).nameEs, b = cfg.Get(to).nameEs;
            if (to > from) return $"Nivel de inglés: {a}, <color={UIKit.Hex(WordRunnerPalette.Correct)}>¡subes a {b}!</color>";
            if (to < from) return $"Nivel de inglés: {a}, <color={UIKit.Hex(WordRunnerPalette.Warning)}>bajas a {b}</color>";
            if (to == cfg.MaxTier) return $"<color={UIKit.Hex(WordRunnerPalette.Correct)}>¡Superaste el nivel máximo, {b}!</color>";
            return $"Nivel de inglés: te mantienes en <color={UIKit.Hex(WordRunnerPalette.Pronoun)}>{b}</color>";
        }

        private static IEnumerator CountUp(TextMeshProUGUI text, int target, bool withSound)
        {
            if (target <= 0) { text.text = "+0"; yield break; }
            float duration = Mathf.Clamp(target * 0.012f, 0.5f, 1.4f);
            int last = 0;
            yield return Tween.Run(duration, Ease.OutQuad, k =>
            {
                int value = Mathf.RoundToInt(target * k);
                text.text = $"+{value}";
                if (withSound && value / 10 != last / 10) UIAudio.PlayCoin();
                last = value;
            }, unscaled: true);
            text.text = $"+{target}";
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
