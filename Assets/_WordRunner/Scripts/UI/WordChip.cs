// ============================================================================
// "Chip" redondeado de una palabra recogida (HUD de la oración).
//
// Estructura (el layout solo mueve la raíz; las animaciones usan 'Body' para
// que el layout no las pise):
//   Chip (LayoutElement, WordChip)
//    ├─ Glow  : halo detrás del chip (brillo verde o rojo)
//    └─ Body  : se anima (escala, temblor, fundido)
//         ├─ Bg     : fondo con el color de la categoría
//         ├─ Label  : la palabra
//         └─ Strike : línea roja de "tachado"
// Todas las animaciones usan tiempo no escalado (funcionan también en pausa).
// ============================================================================
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public class WordChip : MonoBehaviour
    {
        public const float Height = 88f;
        private const float HorizontalPadding = 56f;

        public WordEntry Word { get; private set; }
        public bool IsGhost { get; private set; }
        public RectTransform Rect => (RectTransform)transform;
        public RectTransform Body => _body;

        // Referencias a la jerarquía: se serializan para que funcionen al instanciar el prefab.
        [SerializeField] private RectTransform _body, _strike;
        [SerializeField] private Image _bg, _glow, _strikeImage;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private LayoutElement _layout;
        private Color _baseColor;
        private Coroutine _pulse;

        // ------------------------------------------------------------------
        // Creación
        // ------------------------------------------------------------------

        /// <summary>Chip con el color oficial de la categoría de la palabra.</summary>
        public static WordChip Create(RectTransform parent, WordEntry word, TMP_FontAsset font = null)
        {
            var chip = Make(parent, word.text, WordRunnerPalette.ForPos(word.pos), font, ghost: false);
            chip.Word = word;
            return chip;
        }

        /// <summary>Casilla fantasma: contorno translúcido con el color de la categoría esperada.</summary>
        public static WordChip CreateGhost(RectTransform parent, Color categoryColor, string label, TMP_FontAsset font = null)
        {
            return Make(parent, label, categoryColor, font, ghost: true);
        }

        /// <summary>Instancia el prefab del UITheme (o construye la jerarquía por código) y lo configura.</summary>
        private static WordChip Make(RectTransform parent, string text, Color color, TMP_FontAsset font, bool ghost)
        {
            var prefab = UITheme.Current.wordChipPrefab;
            WordChip chip;
            if (prefab != null)
            {
                chip = Object.Instantiate(prefab, parent).GetComponent<WordChip>();
            }
            else
            {
                chip = BuildHierarchy(parent);
            }
            chip.name = ghost ? "GhostChip" : $"Chip_{text}";
            chip.Bind(text, color, font != null ? font : UITheme.Current.bodyFont, ghost);
            return chip;
        }

        /// <summary>Jerarquía de un chip (la usa Make y el guardado del prefab).</summary>
        public static WordChip BuildHierarchy(Transform parent)
        {
            var root = UIKit.CreateRect("Chip", parent);
            var chip = root.gameObject.AddComponent<WordChip>();

            // Halo (detrás) y cuerpo.
            var glowRt = UIKit.CreateRect("Glow", root);
            UIKit.Stretch(glowRt, -12f);
            chip._glow = UIKit.AddImage(glowRt, new Color(1f, 1f, 1f, 0f), 36f);

            chip._body = UIKit.CreateRect("Body", root);
            UIKit.Stretch(chip._body);
            chip._group = chip._body.gameObject.AddComponent<CanvasGroup>();

            var bgRt = UIKit.CreateRect("Bg", chip._body);
            UIKit.Stretch(bgRt);
            chip._bg = UIKit.AddImage(bgRt, Color.white, 32f);

            var labelRt = UIKit.CreateRect("Label", chip._body);
            UIKit.Stretch(labelRt);
            chip._label = UIKit.AddText(labelRt, "palabra", 46f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center);

            var strikeRt = UIKit.CreateRect("Strike", chip._body);
            strikeRt.anchorMin = new Vector2(0f, 0.5f);
            strikeRt.anchorMax = new Vector2(1f, 0.5f);
            strikeRt.pivot = new Vector2(0f, 0.5f);
            strikeRt.offsetMin = new Vector2(10f, -4f);
            strikeRt.offsetMax = new Vector2(-10f, 4f);
            chip._strikeImage = UIKit.AddImage(strikeRt, WordRunnerPalette.Error, 4f);
            chip._strike = strikeRt;
            strikeRt.localScale = new Vector3(0f, 1f, 1f);
            strikeRt.gameObject.SetActive(false);

            chip._layout = root.gameObject.AddComponent<LayoutElement>();
            chip._layout.preferredHeight = Height;
            chip._layout.preferredWidth = 110f;
            return chip;
        }

        /// <summary>Texto, colores y ancho del chip (o de la casilla fantasma).</summary>
        private void Bind(string text, Color color, TMP_FontAsset font, bool ghost)
        {
            IsGhost = ghost;
            _baseColor = color;
            if (font != null) _label.font = font;
            _label.text = text;
            _label.fontSize = ghost ? 30f : 46f;
            _label.color = ghost ? color : UIKit.ChipText;
            _glow.color = new Color(color.r, color.g, color.b, 0f);
            _bg.color = ghost ? new Color(color.r, color.g, color.b, 0.22f) : color;
            _strike.localScale = new Vector3(0f, 1f, 1f);
            _strike.gameObject.SetActive(false);
            _body.localScale = Vector3.one;
            _group.alpha = 1f;

            // Ancho según el texto; el HorizontalLayoutGroup del HUD lo respeta.
            float textWidth = _label.GetPreferredValues(text, 2000f, 200f).x;
            _layout.preferredHeight = Height;
            _layout.preferredWidth = Mathf.Clamp(textWidth + HorizontalPadding, ghost ? 150f : 110f, 420f);
        }

        // ------------------------------------------------------------------
        // Animaciones de entrada y salida
        // ------------------------------------------------------------------

        /// <summary>Entra con un "pop": escala de 0 a 1 con ease out back.</summary>
        public Coroutine PopIn(float duration = 0.32f)
        {
            _body.localScale = Vector3.zero;
            return StartCoroutine(Tween.Run(duration, Ease.OutBack, k => _body.localScale = Vector3.one * k, unscaled: true));
        }

        /// <summary>Se desvanece, cede su espacio a los vecinos y se destruye.</summary>
        public Coroutine FadeOutAndDestroy(float duration = 0.25f)
        {
            return StartCoroutine(FadeRoutine(duration));
        }

        private IEnumerator FadeRoutine(float duration)
        {
            float startWidth = _layout.preferredWidth;
            yield return Tween.Run(duration, Ease.OutQuad, k =>
            {
                if (_group == null) return;
                _group.alpha = 1f - k;
                _body.localScale = Vector3.one * Mathf.Lerp(1f, 0.8f, k);
                _layout.preferredWidth = Mathf.Lerp(startWidth, 0f, k);
            }, unscaled: true);
            Destroy(gameObject);
        }

        // ------------------------------------------------------------------
        // Estados de feedback
        // ------------------------------------------------------------------

        /// <summary>Correcto: brilla en #2EC4B6 y da un saltito (con retardo para hacer la "ola").</summary>
        public Coroutine PlayCorrect(float delay)
        {
            return StartCoroutine(CorrectRoutine(delay));
        }

        private IEnumerator CorrectRoutine(float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            Color good = WordRunnerPalette.Correct;
            yield return Tween.Run(0.28f, Ease.OutBack, k =>
            {
                float pulse = 1f + 0.18f * Mathf.Sin(k * Mathf.PI);
                _body.localScale = Vector3.one * pulse;
                _glow.color = new Color(good.r, good.g, good.b, 0.9f * k);
                _bg.color = Color.Lerp(_baseColor, Color.Lerp(_baseColor, good, 0.35f), k);
            }, unscaled: true);
            _body.localScale = Vector3.one;
            _pulse = StartCoroutine(PulseGlow(good, 0.55f, 0.95f, 5f));
        }

        /// <summary>RF10: la palabra está sonando (TTS): crece un momento y el texto se ilumina.</summary>
        public Coroutine PlaySpoken(float duration = 0.38f)
        {
            if (!isActiveAndEnabled) return null;
            return StartCoroutine(SpokenRoutine(duration));
        }

        private IEnumerator SpokenRoutine(float duration)
        {
            Color baseText = IsGhost ? _baseColor : UIKit.ChipText;
            Color lit = WordRunnerPalette.Warning;
            yield return Tween.Run(duration, Ease.Linear, k =>
            {
                float bump = Mathf.Sin(k * Mathf.PI);
                _body.localScale = Vector3.one * (1f + 0.2f * bump);
                _label.color = Color.Lerp(baseText, lit, bump);
            }, unscaled: true);
            _body.localScale = Vector3.one;
            _label.color = baseText;
        }

        /// <summary>
        /// Modo editor: la palabra seleccionada brilla en amarillo y crece; agarrada, además se
        /// levanta y brilla en turquesa (se mueve con A / D).
        /// </summary>
        public void SetEditState(bool selected, bool grabbed)
        {
            EditSelected = selected;
            EditGrabbed = selected && grabbed;
            if (_pulse != null) { StopCoroutine(_pulse); _pulse = null; }
            Color c = EditGrabbed ? WordRunnerPalette.Correct : WordRunnerPalette.Warning;
            _glow.color = selected ? new Color(c.r, c.g, c.b, 0.95f) : new Color(_baseColor.r, _baseColor.g, _baseColor.b, 0f);
            _body.localScale = Vector3.one * (selected ? 1.1f : 1f);
            _body.anchoredPosition = new Vector2(0f, EditGrabbed ? 22f : 0f);
            _group.alpha = selected || !EditAny ? 1f : 0.75f;
        }

        public bool EditSelected { get; private set; }
        public bool EditGrabbed { get; private set; }
        /// <summary>Hay un modo editor activo (las no seleccionadas se atenúan un poco).</summary>
        public static bool EditAny { get; set; }

        /// <summary>Error de orden: tiembla y se tiñe de rojo.</summary>
        public Coroutine PlayWrongOrder(float duration = 0.95f, float magnitude = 12f)
        {
            return StartCoroutine(WrongOrderRoutine(duration, magnitude));
        }

        private IEnumerator WrongOrderRoutine(float duration, float magnitude)
        {
            Color bad = WordRunnerPalette.Error;
            _glow.color = new Color(bad.r, bad.g, bad.b, 0.85f);
            yield return Tween.Run(duration, Ease.Linear, k =>
            {
                float fade = 1f - k;                       // el temblor se apaga poco a poco
                float x = Mathf.Sin(k * 60f) * magnitude * fade;
                _body.anchoredPosition = new Vector2(x, 0f);
                _bg.color = Color.Lerp(_baseColor, bad, Mathf.Clamp01(k * 4f) * 0.6f);
            }, unscaled: true);
            _body.anchoredPosition = Vector2.zero;
            _pulse = StartCoroutine(PulseGlow(bad, 0.35f, 0.85f, 4f));
        }

        /// <summary>Palabra que sobra: se tacha con una línea roja y se desvanece (sin salir del layout).</summary>
        public Coroutine PlayExtra(float strikeDuration = 0.3f, float fadeDelay = 0.25f, float finalAlpha = 0.35f)
        {
            return StartCoroutine(ExtraRoutine(strikeDuration, fadeDelay, finalAlpha));
        }

        private IEnumerator ExtraRoutine(float strikeDuration, float fadeDelay, float finalAlpha)
        {
            _strike.gameObject.SetActive(true);
            yield return Tween.Run(strikeDuration, Ease.OutQuad, k => _strike.localScale = new Vector3(k, 1f, 1f), unscaled: true);
            yield return new WaitForSecondsRealtime(fadeDelay);
            yield return Tween.Run(0.45f, Ease.OutQuad, k => _group.alpha = Mathf.Lerp(1f, finalAlpha, k), unscaled: true);
        }

        /// <summary>Halo que "respira" (se usa en las casillas fantasma y tras el feedback).</summary>
        public void StartGhostBlink(float speed = 6f)
        {
            if (_pulse != null) StopCoroutine(_pulse);
            _pulse = StartCoroutine(PulseGlow(_baseColor, 0.1f, 0.95f, speed));
        }

        private IEnumerator PulseGlow(Color color, float minAlpha, float maxAlpha, float speed)
        {
            float t = 0f;
            while (true)
            {
                t += Time.unscaledDeltaTime;
                float k = 0.5f + 0.5f * Mathf.Sin(t * speed);
                _glow.color = new Color(color.r, color.g, color.b, Mathf.Lerp(minAlpha, maxAlpha, k));
                if (IsGhost) _bg.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.08f, 0.3f, k));
                yield return null;
            }
        }
    }
}
