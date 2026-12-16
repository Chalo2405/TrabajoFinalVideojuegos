// ============================================================================
// RF9 - Retroalimentación multimodal (visual + sonora) al analizar una oración.
// Escucha SentenceAnalyzed y distingue cada tipo de resultado:
//
//   Correcta    : los chips brillan en #2EC4B6, confeti, sonido de acierto y "Great job!".
//   WrongOrder  : los chips mal ubicados tiemblan en rojo y una flecha indica dónde
//                 deberían ir. Sonido "swap".
//   MissingWord : casilla fantasma parpadeando en el hueco que falta, con el color de la
//                 categoría esperada. Sonido grave.
//   ExtraWord   : el chip que sobra se tacha y se desvanece. Sonido "pop".
//
// Encima de los chips aparece un mensaje con el hintEs de cada error, que se retira
// a los ~3 s. Cada categoría de sonido tiene su propio AudioSource, listo para
// enrutarse a un Audio Mixer (Output) más adelante.
//
// Patrón Observer: este componente solo escucha el bus GameEvents; los demás sistemas
// no lo llaman. Usa el SentenceHUD únicamente para ubicar los chips en pantalla.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    /// <summary>Una categoría de sonido: su propio AudioSource, su clip, volumen y tono.</summary>
    [Serializable]
    public class SfxChannel
    {
        [Tooltip("Se crea automáticamente si se deja vacío. Asignar aquí otro con Output a un Audio Mixer Group.")]
        public AudioSource source;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.9f;
        [Range(0.3f, 2f)] public float pitch = 1f;

        public void Play()
        {
            if (source == null || clip == null) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }
    }

    public class FeedbackManager : MonoBehaviour
    {
        [SerializeField] private SentenceHUD hud;
        [Tooltip("Fuente TMP (Nunito ExtraBold cuando esté importada). Vacío = la del HUD o la de TMP.")]
        [SerializeField] private TMP_FontAsset font;

        [Header("Sonidos (Kenney: Interface Sounds / Impact Sounds)")]
        [SerializeField] private SfxChannel success = new SfxChannel { volume = 0.9f };
        [SerializeField] private SfxChannel swap = new SfxChannel { volume = 0.8f, pitch = 1.15f };
        [SerializeField] private SfxChannel missing = new SfxChannel { volume = 1f, pitch = 0.55f };   // grave
        [SerializeField] private SfxChannel extra = new SfxChannel { volume = 0.85f, pitch = 1.4f };   // pop

        [Header("Tiempos")]
        [Tooltip("Segundos que se muestra el mensaje con las pistas de los errores.")]
        [SerializeField] private float errorMessageSeconds = 3f;
        [Tooltip("Segundos que se mantienen los chips brillando antes de pasar a la siguiente oración.")]
        [SerializeField] private float correctHoldSeconds = 1.1f;
        [SerializeField] private int confettiCount = 70;

        private const int MaxHintLines = 3;

        private RectTransform _messageBox;
        private CanvasGroup _messageGroup;
        private TextMeshProUGUI _messageText;
        private UIConfetti _confetti;
        private Coroutine _effects, _message;

        // ------------------------------------------------------------------
        // Ciclo de vida
        // ------------------------------------------------------------------
        private void Awake()
        {
            UIKit.EnsureCanvas(gameObject);
            if (hud == null) hud = SentenceHUD.Instance != null ? SentenceHUD.Instance : FindFirstObjectByType<SentenceHUD>();
            if (font == null && hud != null) font = hud.Font;
            BuildUi();
            EnsureAudioSources();
        }

        private void OnEnable()
        {
            GameEvents.SentenceAnalyzed += OnSentenceAnalyzed;
            if (hud != null) hud.ResultReleased += OnResultReleased;
        }

        private void OnDisable()
        {
            GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;
            if (hud != null) hud.ResultReleased -= OnResultReleased;
        }

        private void BuildUi()
        {
            var root = (RectTransform)transform;
            UIKit.Stretch(root);

            _confetti = UIKit.CreateRect("Confetti", root).gameObject.AddComponent<UIConfetti>();
            UIKit.Stretch((RectTransform)_confetti.transform);

            // Mensaje de pistas, encima de la fila de chips. Su alto se ajusta al texto.
            _messageBox = UIKit.CreateRect("Message", root);
            UIKit.Place(_messageBox, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 214f), new Vector2(1240f, 80f));
            UIKit.AddImage(_messageBox, WordRunnerPalette.Panel, 26f);
            _messageGroup = _messageBox.gameObject.AddComponent<CanvasGroup>();
            var layout = _messageBox.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 14, 14);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = _messageBox.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var textRt = UIKit.CreateRect("Text", _messageBox);
            _messageText = UIKit.AddText(textRt, "", 34f, WordRunnerPalette.Text, FontStyles.Bold,
                TextAlignmentOptions.Center, font, wrap: true);
            _messageText.lineSpacing = 10f;
            _messageGroup.alpha = 0f;
            _messageBox.gameObject.SetActive(false);
        }

        /// <summary>Un AudioSource por categoría (cada uno podrá ir a su grupo del Audio Mixer).</summary>
        private void EnsureAudioSources()
        {
            Ensure(success, "Sfx_Success");
            Ensure(swap, "Sfx_Swap");
            Ensure(missing, "Sfx_Missing");
            Ensure(extra, "Sfx_Extra");
        }

        private void Ensure(SfxChannel channel, string objectName)
        {
            if (channel.source != null) return;
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            channel.source = go.AddComponent<AudioSource>();
            channel.source.playOnAwake = false;
            channel.source.spatialBlend = 0f;
            go.AddComponent<AudioVolumeBinder>().Category = AudioCategory.Sfx; // volumen de efectos de las opciones
        }

        // ------------------------------------------------------------------
        // Eventos
        // ------------------------------------------------------------------
        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            if (result == null) return;
            StopEffects();
            _effects = StartCoroutine(result.isCorrect ? PlayCorrect(result) : PlayErrors(result));
        }

        /// <summary>El HUD retiró los chips (nuevo intento): se cancelan los efectos que dependían de ellos.</summary>
        private void OnResultReleased()
        {
            if (_effects != null) { StopCoroutine(_effects); _effects = null; }
        }

        private void StopEffects()
        {
            if (_effects != null) { StopCoroutine(_effects); _effects = null; }
        }

        // ------------------------------------------------------------------
        // Oración correcta
        // ------------------------------------------------------------------
        private IEnumerator PlayCorrect(SentenceAnalysisResult result)
        {
            var chips = hud != null ? hud.FreezeChips() : (IReadOnlyList<WordChip>)Array.Empty<WordChip>();

            success.Play();
            for (int i = 0; i < chips.Count; i++)
                if (chips[i] != null) chips[i].PlayCorrect(i * 0.07f);

            if (_confetti != null)
            {
                RectTransform origin = hud != null ? hud.ChipRow : (RectTransform)transform;
                _confetti.BurstFrom(origin, confettiCount);
            }

            ShowMessage($"<color={UIKit.Hex(WordRunnerPalette.Correct)}>Great job!</color>", 46f, 2.2f);

            yield return new WaitForSecondsRealtime(correctHoldSeconds);
            // RF10: los chips siguen en pantalla mientras la voz lee la oración (se resaltan al sonar).
            float waited = 0f;
            while (WordRunner.Speech.TtsSpeaker.IsSpeaking && waited < 5f) { waited += Time.unscaledDeltaTime; yield return null; }
            if (hud != null) hud.ReleaseResult(0.3f);
            _effects = null;
        }

        // ------------------------------------------------------------------
        // Oración con errores
        // ------------------------------------------------------------------
        private IEnumerator PlayErrors(SentenceAnalysisResult result)
        {
            var chips = hud != null ? hud.FreezeChips() : (IReadOnlyList<WordChip>)Array.Empty<WordChip>();
            var errors = result.errors ?? new List<SentenceError>();

            // 1) Ordenar el trabajo por tipo de error.
            var moves = new List<ErrorPlacement.Move>();
            var ghostSlots = new List<(int slot, PartOfSpeech? pos)>();
            bool anyWrong = false, anyMissing = false, anyExtra = false;

            foreach (var e in errors)
            {
                switch (e.type)
                {
                    case SentenceErrorType.WrongOrder:
                    {
                        anyWrong = true;
                        var move = ErrorPlacement.ResolveWrongOrder(result, e);
                        if (!move.IsValid) break;
                        moves.Add(move);
                        PlayWrong(chips, move.Misplaced);
                        if (move.IsSwap) PlayWrong(chips, move.Destination); // el vecino también quedó mal ubicado
                        break;
                    }
                    case SentenceErrorType.ExtraWord:
                    {
                        anyExtra = true;
                        int index = ErrorPlacement.ResolveExtra(result, e);
                        if (index >= 0 && index < chips.Count && chips[index] != null) chips[index].PlayExtra();
                        break;
                    }
                    case SentenceErrorType.MissingWord:
                        anyMissing = true;
                        ghostSlots.Add((ErrorPlacement.ResolveMissingSlot(result, e), e.expected));
                        break;
                }
            }

            // 2) Casillas fantasma (de derecha a izquierda para no desplazar los índices pendientes).
            if (hud != null)
            {
                foreach (var g in ghostSlots.OrderByDescending(x => x.slot))
                {
                    PartOfSpeech pos = g.pos ?? PartOfSpeech.Noun;
                    Color color = g.pos.HasValue ? WordRunnerPalette.ForPos(pos) : WordRunnerPalette.Warning;
                    string label = g.pos.HasValue ? WordRunnerPalette.NameEs(pos) : "?";
                    hud.InsertGhost(g.slot, color, label);
                }
            }

            // 3) Sonidos, uno por tipo de error presente, escalonados para que se distingan.
            StartCoroutine(PlaySounds(anyWrong, anyMissing, anyExtra));

            // 4) Mensaje con las pistas.
            ShowMessage(BuildHintText(errors), 34f, errorMessageSeconds);

            // 5) Flechas: se dibujan cuando el layout ya recolocó los chips (por los fantasmas).
            if (hud != null && moves.Count > 0)
            {
                yield return null;
                LayoutRebuilder.ForceRebuildLayoutImmediate(hud.ChipRow);
                foreach (var move in moves)
                    if (move.HasDestination) DrawArrow(chips, move);
            }

            yield return new WaitForSecondsRealtime(errorMessageSeconds + 0.2f);
            if (hud != null) hud.ReleaseResult(0.3f);
            _effects = null;
        }

        private static void PlayWrong(IReadOnlyList<WordChip> chips, int index)
        {
            if (index >= 0 && index < chips.Count && chips[index] != null) chips[index].PlayWrongOrder();
        }

        private IEnumerator PlaySounds(bool wrong, bool missingWord, bool extraWord)
        {
            if (wrong) { swap.Play(); yield return new WaitForSecondsRealtime(0.16f); }
            if (missingWord) { missing.Play(); yield return new WaitForSecondsRealtime(0.16f); }
            if (extraWord) extra.Play();
        }

        /// <summary>Texto del mensaje: una línea por error, con una etiqueta de color según el tipo.</summary>
        private static string BuildHintText(List<SentenceError> errors)
        {
            if (errors.Count == 0) return "Revisa el orden de las palabras";

            var lines = new List<string>();
            foreach (var e in errors.Take(MaxHintLines))
            {
                // La viñeta indica el tipo de error por su color: naranja = orden, azul = falta, rojo = sobra.
                Color tagColor = e.type == SentenceErrorType.WrongOrder ? WordRunnerPalette.Warning
                               : e.type == SentenceErrorType.MissingWord ? WordRunnerPalette.Noun
                               : WordRunnerPalette.Error;
                string hint = string.IsNullOrEmpty(e.hintEs) ? "Revisa esta palabra" : e.hintEs;
                lines.Add($"<color={UIKit.Hex(tagColor)}><size=130%>•</size></color>  {hint}");
            }
            if (errors.Count > MaxHintLines) lines.Add($"<size=26>y {errors.Count - MaxHintLines} más…</size>");
            return string.Join("\n", lines);
        }

        // ------------------------------------------------------------------
        // Flecha "va aquí" (WrongOrder)
        // ------------------------------------------------------------------
        private void DrawArrow(IReadOnlyList<WordChip> chips, ErrorPlacement.Move move)
        {
            if (move.Misplaced >= chips.Count || chips[move.Misplaced] == null) return;

            // El destino puede caer sobre un chip real o, si la oración es más corta, sobre el último.
            int destIndex = Mathf.Clamp(move.Destination, 0, chips.Count - 1);
            if (destIndex >= chips.Count || chips[destIndex] == null || destIndex == move.Misplaced) return;

            // Los chips cuelgan de la fila (HorizontalLayoutGroup): sus posiciones locales son fiables
            // una vez recolocado el layout. La flecha cuelga de un contenedor que ignora el layout.
            var container = UIKit.CreateRect("Arrow", hud.ChipRow);
            container.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            container.anchorMin = container.anchorMax = new Vector2(0.5f, 0f);
            container.sizeDelta = Vector2.zero;
            container.anchoredPosition = Vector2.zero;
            hud.AddResultObject(container.gameObject);

            float from = chips[move.Misplaced].Rect.localPosition.x;
            float to = chips[destIndex].Rect.localPosition.x;
            float chipTop = chips[move.Misplaced].Rect.localPosition.y + WordChip.Height * 0.5f;
            float barY = chipTop + 30f;
            Color color = WordRunnerPalette.Error;

            // Trazo: sube desde el chip mal ubicado, cruza y baja con una punta sobre el destino.
            var stemFrom = MakeBar(container, "StemFrom", new Vector2(from, chipTop + 14f), new Vector2(8f, 32f), color);
            var bar = MakeBar(container, "Bar", new Vector2(from, barY), new Vector2(0f, 8f), color);
            bar.pivot = new Vector2(from < to ? 0f : 1f, 0.5f);
            var head = UIKit.CreateRect("Head", container);
            head.sizeDelta = new Vector2(34f, 26f);
            head.localPosition = new Vector3(to, barY - 14f, 0f);
            var headImage = UIKit.AddImage(head, color);
            headImage.sprite = UIKit.TriangleDown;
            head.localScale = Vector3.zero;

            StartCoroutine(AnimateArrow(stemFrom, bar, head, Mathf.Abs(to - from)));
        }

        private static RectTransform MakeBar(RectTransform parent, string name, Vector2 localPosition, Vector2 size, Color color)
        {
            var rt = UIKit.CreateRect(name, parent);
            rt.sizeDelta = size;
            rt.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            UIKit.AddImage(rt, color, 4f);
            return rt;
        }

        private IEnumerator AnimateArrow(RectTransform stem, RectTransform bar, RectTransform head, float length)
        {
            stem.localScale = new Vector3(1f, 0f, 1f);
            yield return Tween.Run(0.12f, Ease.OutQuad, k => { if (stem != null) stem.localScale = new Vector3(1f, k, 1f); }, unscaled: true);
            yield return Tween.Run(0.28f, Ease.OutQuad, k => { if (bar != null) bar.sizeDelta = new Vector2(length * k, 8f); }, unscaled: true);
            yield return Tween.Run(0.25f, Ease.OutBack, k => { if (head != null) head.localScale = Vector3.one * k; }, unscaled: true);
        }

        // ------------------------------------------------------------------
        // Mensaje sobre los chips
        // ------------------------------------------------------------------
        private void ShowMessage(string richText, float fontSize, float seconds)
        {
            if (_message != null) StopCoroutine(_message);
            _message = StartCoroutine(MessageRoutine(richText, fontSize, seconds));
        }

        private IEnumerator MessageRoutine(string richText, float fontSize, float seconds)
        {
            _messageText.text = richText;
            _messageText.fontSize = fontSize;
            _messageBox.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_messageBox);

            yield return Tween.Run(0.22f, Ease.OutBack, k =>
            {
                _messageGroup.alpha = Mathf.Clamp01(k * 1.6f);
                _messageBox.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, k);
            }, unscaled: true);
            _messageBox.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(Mathf.Max(0f, seconds - 0.22f - 0.35f));
            yield return Tween.Run(0.35f, Ease.OutQuad, k => _messageGroup.alpha = 1f - k, unscaled: true);
            _messageBox.gameObject.SetActive(false);
            _message = null;
        }
    }
}
