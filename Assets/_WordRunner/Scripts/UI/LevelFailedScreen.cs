// ============================================================================
// Pantalla "¡Sin vidas!": aparece al perder las 3 vidas del nivel (LevelFailed).
//   - En A1 · Inicial se reintenta el mismo nivel (no hay uno anterior).
//   - Si era el nivel más alto desbloqueado, se vuelve al anterior y este se bloquea
//     hasta superar otra vez el anterior. Tras varias derrotas, el siguiente intento
//     tiene 5 vidas.
//   - RF6: avisa de que el siguiente intento empezará con ayuda (menos distractores,
//     oraciones más cortas) para que perder nunca llegue a ser frustrante.
// Botones: Intentar de nuevo (nueva partida, con oraciones distintas) y Volver al menú.
// PATRÓN OBSERVER: solo escucha LevelFailed.
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Learning;

namespace WordRunner.UI
{
    public class LevelFailedScreen : MonoBehaviour
    {
        private CanvasGroup _root;
        private RectTransform _panel;
        private TextMeshProUGUI _tierLine, _summary, _tip;
        private Button _retry, _menu;
        private bool _shown;

        public string TierLine => _tierLine != null ? _tierLine.text : "";
        public bool Visible => _root != null && _root.alpha > 0.5f;

        private void Awake()
        {
            UIKit.EnsureCanvas(gameObject).sortingOrder = 40;
            UIEventSystem.Ensure();
            Build();
        }

        private void OnEnable() => GameEvents.LevelFailed += OnLevelFailed;
        private void OnDisable() => GameEvents.LevelFailed -= OnLevelFailed;
        private void OnDestroy() { if (_shown) InputHub.SetGameplayEnabled(true); }

        private void Build()
        {
            var root = (RectTransform)transform;
            UIKit.Stretch(root);
            _root = gameObject.AddComponent<CanvasGroup>();
            _root.alpha = 0f;
            _root.blocksRaycasts = false;
            _root.interactable = false;
            var body = UITheme.Current.bodyFont;

            var dim = UIKit.CreateRect("Dim", root);
            UIKit.Stretch(dim);
            UIKit.AddImage(dim, new Color(0.03f, 0.05f, 0.1f, 0.8f));

            _panel = UIKit.CreateRect("Panel", root);
            UIKit.Place(_panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 700f));
            UIKit.AddImage(_panel, WordRunnerPalette.Panel, 56f);

            var title = UIKit.CreateRect("Title", _panel);
            UIKit.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(940f, 110f));
            UIKit.AddText(title, "¡Sin vidas!", 88f, WordRunnerPalette.Error, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);

            // Tres corazones apagados.
            var hearts = UIKit.CreateRect("Hearts", _panel);
            UIKit.Place(hearts, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(300f, 80f));
            for (int i = 0; i < 3; i++)
            {
                var h = UIKit.CreateRect($"Heart{i}", hearts);
                UIKit.Place(h, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 96f, 0f), new Vector2(80f, 72f));
                var img = h.gameObject.AddComponent<Image>();
                img.sprite = DifficultyHud.HeartSprite;
                img.preserveAspect = true;
                img.color = new Color(1f, 1f, 1f, 0.2f);
            }

            _tierLine = Line("TierLine", -270f, 40f, WordRunnerPalette.Text, FontStyles.Bold, body);
            _summary = Line("Summary", -335f, 30f, new Color(1f, 1f, 1f, 0.8f), FontStyles.Normal, body);
            _tip = Line("Tip", -405f, 26f, WordRunnerPalette.Correct, FontStyles.Bold, body);
            _tip.enableWordWrapping = true;
            _tip.rectTransform.sizeDelta = new Vector2(860f, 80f);

            var buttons = UIKit.CreateRect("Buttons", _panel);
            UIKit.Place(buttons, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(940f, 100f));
            var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 26f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var size = new Vector2(330f, 84f);
            _retry = MenuButton.Create(buttons, "Intentar de nuevo", () =>
            {
                Leave();
                var learning = LearningDirector.Instance;
                if (learning != null && learning.Difficulty != null) SceneTransition.ToLevel(learning.NextTier);
                else SceneTransition.ToNextLevel();
            }, size, 34f);
            _menu = MenuButton.Create(buttons, "Volver al menú", () => { Leave(); SceneTransition.ToMainMenu(); }, size, 34f);
            MenuNav.Horizontal(new List<Selectable> { _retry, _menu });
        }

        private TextMeshProUGUI Line(string name, float y, float size, Color color, FontStyles style, TMP_FontAsset font)
        {
            var rt = UIKit.CreateRect(name, _panel);
            UIKit.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(920f, 56f));
            var t = UIKit.AddText(rt, "", size, color, style, TextAlignmentOptions.Center, font);
            t.richText = true;
            return t;
        }

        private static void Leave() => InputHub.SetGameplayEnabled(true);

        private void Update()
        {
            if (!_root.interactable) return;
            var system = UnityEngine.EventSystems.EventSystem.current;
            if (system == null) return;
            var selected = system.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy) return;
            FocusFx.Suppress();
            system.SetSelectedGameObject(_retry.gameObject);
        }

        private void OnLevelFailed(LevelResult result)
        {
            if (result == null) return;
            StopAllCoroutines();
            StartCoroutine(Show(result));
        }

        /// <summary>Texto según el cambio de nivel: bajar uno o reintentar el primero.</summary>
        public static string DescribeFailure(int from, int to)
        {
            var cfg = DifficultyConfig.Default;
            if (to < from)
                return $"Vuelves a <color={UIKit.Hex(WordRunnerPalette.Warning)}>{cfg.Get(to).nameEs}</color>: supéralo para desbloquear otra vez {cfg.Get(from).nameEs}";
            return $"Inténtalo otra vez en <color={UIKit.Hex(WordRunnerPalette.Pronoun)}>{cfg.Get(to).nameEs}</color>";
        }

        private IEnumerator Show(LevelResult result)
        {
            _shown = true;
            InputHub.SetGameplayEnabled(false);
            // Se espera un instante para que se vea el último corazón apagarse.
            yield return new WaitForSecondsRealtime(0.6f);

            var learning = LearningDirector.Instance;
            var change = learning != null ? learning.LastChange : default;
            _tierLine.text = learning != null ? DescribeFailure(change.previousTier, change.newTier) : "Inténtalo otra vez";
            _summary.text = $"Oraciones {result.sentencesCorrect}/{result.sentencesTotal}   ·   Errores {result.mistakes}";
            bool extra = learning != null && learning.Difficulty != null && learning.Difficulty.LivesForStage > learning.Difficulty.Rules.lives;
            _tip.text = extra
                ? $"¡Ánimo! El siguiente intento tendrá {learning.Difficulty.LivesForStage} vidas, menos distractores y oraciones más cortas."
                : "El siguiente intento empieza con ayuda: menos distractores, oraciones más cortas y otras oraciones nuevas.";

            _root.blocksRaycasts = true;
            yield return Tween.Run(0.3f, Ease.OutQuad, k => _root.alpha = k, unscaled: true);
            yield return Tween.Run(0.35f, Ease.OutBack, k => _panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, k), unscaled: true);
            _panel.localScale = Vector3.one;
            _root.interactable = true;
            FocusFx.Suppress();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(_retry.gameObject);
        }
    }
}
