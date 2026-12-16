// ============================================================================
// HUD del nivel de inglés y de las VIDAS (arriba a la derecha).
//   - Insignia con el nivel actual ("A1 · Básico") y su MCER.
//   - Tres corazones (pixel art): cada oración enviada mal apaga uno.
//   - RF6: etiqueta "AYUDA" o "DESAFÍO" cuando la dificultad dinámica actúa, con un
//     aviso corto que explica qué cambió (menos distractores, más lento, pista...).
// PATRÓN OBSERVER: escucha LivesChanged y AssistChanged.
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
    public class DifficultyHud : MonoBehaviour
    {
        private RectTransform _badge, _toast;
        private TextMeshProUGUI _tierLabel, _cefrLabel, _assistLabel, _toastText;
        private Image _cefrBox, _assistBox;
        private CanvasGroup _toastGroup;
        private readonly List<Image> _hearts = new();
        private Coroutine _toastRoutine;
        private int _shownTier = -1, _lives = -1, _maxLives = 3, _assist;

        public string TierText => _tierLabel != null ? _tierLabel.text : "";
        public int HeartsShown { get; private set; }
        public string AssistText => _assistBox != null && _assistBox.gameObject.activeSelf ? _assistLabel.text : "";
        public string LastToast { get; private set; } = "";

        public const int MaxHearts = 5;
        private static readonly Color HeartFull = WordRunnerPalette.Error;
        private static readonly Color HeartEmpty = new Color(1f, 1f, 1f, 0.18f);

        private void Awake()
        {
            UIKit.EnsureCanvas(gameObject);
            var root = (RectTransform)transform;
            UIKit.Stretch(root);
            var body = UITheme.Current.bodyFont;

            _badge = UIKit.CreateRect("TierBadge", root);
            UIKit.Place(_badge, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(380f, 132f));
            UIKit.AddImage(_badge, WordRunnerPalette.Panel, 28f);

            var cap = UIKit.CreateRect("Caption", _badge);
            UIKit.Place(cap, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(250f, 24f));
            var capText = UIKit.AddText(cap, "NIVEL DE INGLÉS", 17f, new Color(1f, 1f, 1f, 0.6f), FontStyles.Bold, TextAlignmentOptions.Left, body);
            capText.characterSpacing = 6f;

            var cefr = UIKit.CreateRect("Cefr", _badge);
            UIKit.Place(cefr, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, -8f), new Vector2(80f, 72f));
            _cefrBox = UIKit.AddImage(cefr, WordRunnerPalette.Pronoun, 18f);
            _cefrLabel = UIKit.AddText(UIKit.CreateRect("Text", cefr), "A1", 34f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, body);
            UIKit.Stretch(_cefrLabel.rectTransform);

            var tier = UIKit.CreateRect("Tier", _badge);
            UIKit.Place(tier, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -36f), new Vector2(255f, 40f));
            _tierLabel = UIKit.AddText(tier, "", 30f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Left, body);
            _tierLabel.enableAutoSizing = true;
            _tierLabel.fontSizeMin = 18f;
            _tierLabel.fontSizeMax = 30f;

            // Corazones de vida.
            var hearts = UIKit.CreateRect("Hearts", _badge);
            UIKit.Place(hearts, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(110f, 14f), new Vector2(255f, 40f));
            for (int i = 0; i < MaxHearts; i++) _hearts.Add(CreateHeart(hearts, i));

            // Etiqueta de la ayuda adaptativa (RF6).
            var assist = UIKit.CreateRect("Assist", _badge);
            UIKit.Place(assist, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -8f), new Vector2(96f, 26f));
            _assistBox = UIKit.AddImage(assist, WordRunnerPalette.Correct, 16f);
            _assistLabel = UIKit.AddText(UIKit.CreateRect("Text", assist), "AYUDA", 15f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, body);
            UIKit.Stretch(_assistLabel.rectTransform);
            assist.gameObject.SetActive(false);

            // Aviso corto bajo la insignia.
            _toast = UIKit.CreateRect("Toast", root);
            UIKit.Place(_toast, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -172f), new Vector2(380f, 64f));
            UIKit.AddImage(_toast, new Color(WordRunnerPalette.Panel.r, WordRunnerPalette.Panel.g, WordRunnerPalette.Panel.b, 0.95f), 22f);
            _toastGroup = _toast.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.blocksRaycasts = false;
            _toastText = UIKit.AddText(UIKit.CreateRect("Text", _toast), "", 21f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, body, wrap: true);
            UIKit.Stretch(_toastText.rectTransform, 10f);
            _toastText.richText = true;
            _toast.gameObject.SetActive(false);
        }

        private Image CreateHeart(RectTransform parent, int index)
        {
            var rt = UIKit.CreateRect($"Heart{index}", parent);
            UIKit.Place(rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(index * 50f, 0f), new Vector2(40f, 36f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = HeartSprite;
            img.color = HeartFull;
            img.preserveAspect = true;
            return img;
        }

        private void OnEnable()
        {
            GameEvents.LivesChanged += OnLivesChanged;
            GameEvents.AssistChanged += OnAssistChanged;
        }

        private void OnDisable()
        {
            GameEvents.LivesChanged -= OnLivesChanged;
            GameEvents.AssistChanged -= OnAssistChanged;
        }

        private void Start()
        {
            var gm = WordRunner.Levels.GameManager.Instance;
            if (gm != null && gm.Lives > 0) SetHearts(gm.Lives, gm.MaxLives, animate: false);
            else SetHearts(3, 3, animate: false);
            Refresh();
        }

        private void Update()
        {
            var d = LearningDirector.Instance != null ? LearningDirector.Instance.Difficulty : null;
            if (d != null && d.StageTier != _shownTier) Refresh();
        }

        private void Refresh()
        {
            var director = LearningDirector.Instance;
            int t = director != null && director.Difficulty != null ? director.Difficulty.StageTier : LearningProfile.Current.CurrentTier;
            var tier = DifficultyConfig.Default.Get(t);
            _shownTier = t;
            _tierLabel.text = tier.nameEs;
            _cefrLabel.text = tier.cefr.ToString();
            _cefrBox.color = TierColor(t);
        }

        public static Color TierColor(int tier) => tier switch
        {
            0 => WordRunnerPalette.Pronoun,
            1 => WordRunnerPalette.Correct,
            2 => WordRunnerPalette.Warning,
            3 => WordRunnerPalette.Verb,
            4 => WordRunnerPalette.Noun,
            _ => WordRunnerPalette.Error
        };

        // ------------------------------------------------------------------
        // Vidas
        // ------------------------------------------------------------------
        private void OnLivesChanged(int lives, int max)
        {
            int before = _lives;
            int beforeMax = _maxLives;
            SetHearts(lives, max, animate: before >= 0);
            if (max > 3 && (before < 0 || max != beforeMax))
            {
                ShowToast($"<color={UIKit.Hex(WordRunnerPalette.Correct)}>¡{max} vidas en este intento!</color> Tú puedes");
                return;
            }
            if (before < 0) return;
            if (lives < before && lives > 0)
                ShowToast(lives == 1 ? $"<color={UIKit.Hex(WordRunnerPalette.Error)}>¡Última vida!</color> Con calma: lee la pista" : $"Te quedan {lives} vidas");
            else if (lives > before)
                ShowToast($"<color={UIKit.Hex(WordRunnerPalette.Correct)}>+1 vida</color> ¡Bien hecho, sigue así!");
        }

        private void SetHearts(int lives, int max, bool animate)
        {
            _maxLives = Mathf.Clamp(max, 1, _hearts.Count);
            int previous = _lives;
            _lives = Mathf.Clamp(lives, 0, _maxLives);
            HeartsShown = _lives;
            for (int i = 0; i < _hearts.Count; i++)
            {
                _hearts[i].gameObject.SetActive(i < _maxLives);
                _hearts[i].color = i < _lives ? HeartFull : HeartEmpty;
                if (animate && previous >= 0 && i == _lives && _lives < previous) StartCoroutine(Pop(_hearts[i].rectTransform, shake: true));
                if (animate && previous >= 0 && i == _lives - 1 && _lives > previous) StartCoroutine(Pop(_hearts[i].rectTransform, shake: false));
            }
        }

        private static IEnumerator Pop(RectTransform rt, bool shake)
        {
            Vector2 basePos = rt.anchoredPosition;
            yield return Tween.Run(0.45f, Ease.Linear, k =>
            {
                float bump = Mathf.Sin(k * Mathf.PI);
                rt.localScale = Vector3.one * (1f + (shake ? 0.35f : 0.5f) * bump);
                rt.anchoredPosition = basePos + (shake ? new Vector2(Mathf.Sin(k * 40f) * 6f * (1f - k), 0f) : Vector2.zero);
            }, unscaled: true);
            rt.localScale = Vector3.one;
            rt.anchoredPosition = basePos;
        }

        // ------------------------------------------------------------------
        // Ayuda adaptativa (RF6)
        // ------------------------------------------------------------------
        private void OnAssistChanged(int assist)
        {
            int before = _assist;
            _assist = assist;
            _assistBox.gameObject.SetActive(assist != 0);
            _assistLabel.text = assist < 0 ? "DESAFÍO" : assist >= 2 ? "AYUDA +" : "AYUDA";
            _assistBox.color = assist < 0 ? WordRunnerPalette.Verb : WordRunnerPalette.Correct;
            if (assist == before) return;
            if (assist < 0) ShowToast($"<color={UIKit.Hex(WordRunnerPalette.Verb)}>¡Desafío!</color> Vas muy bien: un distractor más");
            else if (assist > before && assist >= 2) ShowToast("Modo ayuda: oraciones cortas y la primera palabra como pista");
            else if (assist > before) ShowToast("Modo ayuda: menos distractores y más calma");
            else if (assist == 0 && before > 0) ShowToast("¡Mejoras! Volvemos al ritmo normal");
        }

        private void ShowToast(string text)
        {
            LastToast = text;
            _toastText.text = text;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            _toast.gameObject.SetActive(true);
            yield return Tween.Run(0.25f, Ease.OutQuad, k => _toastGroup.alpha = k, unscaled: true);
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Tween.Run(0.3f, Ease.OutQuad, k => _toastGroup.alpha = 1f - k, unscaled: true);
            _toast.gameObject.SetActive(false);
            _toastRoutine = null;
        }

        // ------------------------------------------------------------------
        // Corazón en pixel art (se genera una vez, filtro "point" como el resto del juego)
        // ------------------------------------------------------------------
        private static Sprite _heart;
        public static Sprite HeartSprite => _heart != null ? _heart : (_heart = BuildHeart());

        private static Sprite BuildHeart()
        {
            string[] rows =
            {
                ".oo...oo.",
                "ohho.oxxo",
                "ohxxoxxxo",
                "oxxxxxxxo",
                ".oxxxxxo.",
                "..oxxxo..",
                "...oxo...",
                "....o....",
            };
            int w = rows[0].Length, h = rows.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var outline = new Color(0.05f, 0.08f, 0.16f, 1f);
            for (int r = 0; r < h; r++)
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[r][x];
                    Color c = ch switch { 'o' => outline, 'x' => Color.white, 'h' => new Color(1f, 1f, 1f, 1f), _ => Color.clear };
                    // 'h' (brillo) se pinta un poco más claro tras el tinte: se usa blanco puro y el resto gris claro.
                    if (ch == 'x') c = new Color(0.86f, 0.86f, 0.86f, 1f);
                    tex.SetPixel(x, h - 1 - r, c);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 8f);
        }
    }
}
