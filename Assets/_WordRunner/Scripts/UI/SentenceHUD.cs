// ============================================================================
// RF9 - HUD de la oración.
//   Abajo al centro : un "chip" redondeado por cada palabra recogida, con el color
//                     de su categoría. Entra con un pop (ease out back) y sale con
//                     un fundido al descartarla.
//   Arriba al centro: panel con la pista de la oración objetivo (translationEs) y
//                     la cantidad de casillas.
//
// Solo escucha GameEvents (patrón Observer): WordCollected, WordDiscarded,
// TargetSentenceChanged y SentenceAnalyzed. No conoce al SentenceBuilder.
//
// Al analizar una oración el SentenceBuilder vacía sus palabras, pero los chips se
// quedan en pantalla ("congelados") mientras el FeedbackManager muestra el
// resultado. Se liberan cuando el feedback termina, al recoger otra palabra o al
// cambiar la oración objetivo, lo que ocurra primero.
//
// La interfaz se construye por código al iniciar (no hace falta un prefab), así que
// basta con añadir el componente a un objeto con RectTransform dentro de un Canvas.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Speech;

namespace WordRunner.UI
{
    public class SentenceHUD : MonoBehaviour
    {
        /// <summary>HUD activo (lo consulta el FeedbackManager para ubicar chips).</summary>
        public static SentenceHUD Instance { get; private set; }

        [Tooltip("Fuente TMP (Nunito ExtraBold cuando esté importada). Vacío = la fuente por defecto de TMP.")]
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("Si nadie libera los chips tras analizar la oración, se liberan solos pasado este tiempo.")]
        [SerializeField] private float fallbackReleaseSeconds = 4f;

        public TMP_FontAsset Font => font;
        public RectTransform ChipRow => _chipRow;
        public SentenceEntry Target => _target;
        public IReadOnlyList<WordChip> LiveChips => _live;
        public IReadOnlyList<WordChip> ResultChips => _result;

        /// <summary>Se lanza cuando los chips del último resultado se retiran.</summary>
        public event Action ResultReleased;

        private RectTransform _targetPanel, _chipRow, _slotsRow;
        private CanvasGroup _panelGroup;
        private TextMeshProUGUI _title, _hint, _count, _placeholder, _editText, _fullText;
        private RectTransform _editBanner, _fullBanner;
        /// <summary>El aviso del modo editor está visible (para pruebas).</summary>
        public bool EditBannerVisible => _editBanner != null && _editBanner.gameObject.activeSelf;
        public bool FullHintVisible => _fullBanner != null && _fullBanner.gameObject.activeSelf;
        private readonly List<Image> _dots = new();

        private readonly List<WordChip> _live = new();          // palabras que se están armando
        private readonly List<WordChip> _result = new();        // chips del último análisis
        private readonly List<GameObject> _resultObjects = new(); // fantasmas, flechas... del feedback
        private SentenceEntry _target;
        private Coroutine _fallback, _panelPop;

        // ------------------------------------------------------------------
        // Ciclo de vida
        // ------------------------------------------------------------------
        private void Awake()
        {
            Instance = this;
            UIKit.EnsureCanvas(gameObject);
            Build();
            _targetPanel.gameObject.SetActive(false); // aparece con la primera oración objetivo
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            GameEvents.WordCollected += OnWordCollected;
            GameEvents.WordDiscarded += OnWordDiscarded;
            GameEvents.TargetSentenceChanged += OnTargetSentenceChanged;
            GameEvents.SentenceAnalyzed += OnSentenceAnalyzed;
            TtsSpeaker.WordSpoken += OnWordSpoken;
            GameEvents.AssistChanged += OnAssistChanged;
            GameEvents.EditModeChanged += OnEditModeChanged;
            GameEvents.EditCursorChanged += OnEditCursorChanged;
            GameEvents.WordsReordered += OnWordsReordered;
        }

        private void OnDisable()
        {
            GameEvents.WordCollected -= OnWordCollected;
            GameEvents.WordDiscarded -= OnWordDiscarded;
            GameEvents.TargetSentenceChanged -= OnTargetSentenceChanged;
            GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;
            TtsSpeaker.WordSpoken -= OnWordSpoken;
            GameEvents.AssistChanged -= OnAssistChanged;
            GameEvents.EditModeChanged -= OnEditModeChanged;
            GameEvents.EditCursorChanged -= OnEditCursorChanged;
            GameEvents.WordsReordered -= OnWordsReordered;
        }

        // ------------------------------------------------------------------
        // Modo editor
        // ------------------------------------------------------------------
        private void OnEditModeChanged(bool on)
        {
            WordChip.EditAny = on;
            _editBanner.gameObject.SetActive(on);
            if (!on) foreach (var chip in _live) if (chip != null) chip.SetEditState(false, false);
            Refresh();
        }

        private void OnEditCursorChanged(int index, bool grabbed)
        {
            for (int i = 0; i < _live.Count; i++)
                if (_live[i] != null) _live[i].SetEditState(i == index, grabbed);
            _editText.text = grabbed
                ? "<b>MODO EDITOR</b>   ·   A / D (o flechas) mover la palabra   ·   Espacio / Cruz soltarla"
                : "<b>MODO EDITOR</b>   ·   A / D elegir   ·   Espacio / Cruz agarrar   ·   Retroceso / Cuadrado quitar   ·   Enter / Triángulo enviar   ·   Tab / R1 salir";
        }

        /// <summary>Mueve el chip igual que el armador movió la palabra.</summary>
        private void OnWordsReordered(int from, int to)
        {
            if (from < 0 || from >= _live.Count || to < 0 || to >= _live.Count) return;
            int baseIndex = int.MaxValue;
            foreach (var c in _live) if (c != null) baseIndex = Mathf.Min(baseIndex, c.transform.GetSiblingIndex());
            var chip = _live[from];
            _live.RemoveAt(from);
            _live.Insert(to, chip);
            for (int i = 0; i < _live.Count; i++) if (_live[i] != null) _live[i].transform.SetSiblingIndex(baseIndex + i);
            Refresh();
        }

        /// <summary>RF6: con mucha ayuda el título revela la primera palabra de la oración.</summary>
        private void OnAssistChanged(int _) { if (_target != null) UpdateTitle(); }

        /// <summary>Pista mostrada ahora (null si no hay). Para pruebas.</summary>
        public string HintShown { get; private set; }

        private void UpdateTitle()
        {
            HintShown = _target != null ? WordRunner.Learning.LearningDirector.Instance?.HintFor(_target) : null;
            _title.text = _target == null ? "SALIDA ABIERTA"
                : HintShown != null ? $"ORACIÓN OBJETIVO   ·   <color={UIKit.Hex(WordRunnerPalette.Warning)}>EMPIEZA CON \"{HintShown}\"</color>"
                : "ORACIÓN OBJETIVO";
        }

        // ------------------------------------------------------------------
        // Construcción de la interfaz
        // ------------------------------------------------------------------
        private void Build()
        {
            var root = (RectTransform)transform;
            UIKit.Stretch(root);

            // --- Panel superior: pista de la oración objetivo ---
            _targetPanel = UIKit.CreateRect("TargetPanel", root);
            UIKit.Place(_targetPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(800f, 138f));
            UIKit.AddImage(_targetPanel, WordRunnerPalette.Panel, 28f);
            _panelGroup = _targetPanel.gameObject.AddComponent<CanvasGroup>();

            var titleRt = UIKit.CreateRect("Title", _targetPanel);
            TopStretch(titleRt, -10f, 26f, 0f);
            _title = UIKit.AddText(titleRt, "", 20f, FadeColor(WordRunnerPalette.Text, 0.6f), FontStyles.Bold, TextAlignmentOptions.Center, font);
            _title.characterSpacing = 6f;

            var hintRt = UIKit.CreateRect("Hint", _targetPanel);
            TopStretch(hintRt, -36f, 58f, -48f);
            _hint = UIKit.AddText(hintRt, "", 42f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, font);
            _hint.enableAutoSizing = true;
            _hint.fontSizeMin = 24f;
            _hint.fontSizeMax = 42f;

            _slotsRow = UIKit.CreateRect("Slots", _targetPanel);
            _slotsRow.anchorMin = new Vector2(0f, 0f);
            _slotsRow.anchorMax = new Vector2(1f, 0f);
            _slotsRow.pivot = new Vector2(0.5f, 0f);
            _slotsRow.anchoredPosition = new Vector2(0f, 12f);
            _slotsRow.sizeDelta = new Vector2(0f, 34f);
            var slotsLayout = _slotsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            slotsLayout.spacing = 8f;
            slotsLayout.childAlignment = TextAnchor.MiddleCenter;
            slotsLayout.childControlWidth = true;
            slotsLayout.childControlHeight = true;
            slotsLayout.childForceExpandWidth = false;
            slotsLayout.childForceExpandHeight = false;

            var countRt = UIKit.CreateRect("Count", _slotsRow);
            _count = UIKit.AddText(countRt, "", 24f, FadeColor(WordRunnerPalette.Text, 0.85f), FontStyles.Bold, TextAlignmentOptions.Center, font);
            var countLayout = countRt.gameObject.AddComponent<LayoutElement>();
            countLayout.preferredHeight = 30f;
            countLayout.minWidth = 120f;

            // --- Bandeja y fila de chips (abajo al centro) ---
            var tray = UIKit.CreateRect("ChipTray", root);
            UIKit.Place(tray, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1800f, 136f));
            UIKit.AddImage(tray, FadeColor(WordRunnerPalette.Panel, 0.5f), 40f);

            var placeholderRt = UIKit.CreateRect("Placeholder", tray);
            UIKit.Stretch(placeholderRt);
            _placeholder = UIKit.AddText(placeholderRt, "Recoge palabras para armar la oración", 30f,
                FadeColor(WordRunnerPalette.Text, 0.4f), FontStyles.Italic, TextAlignmentOptions.Center, font);
            _placeholder.gameObject.SetActive(false);

            // Aviso del modo editor (encima de la bandeja).
            _editBanner = UIKit.CreateRect("EditBanner", root);
            UIKit.Place(_editBanner, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(1500f, 54f));
            UIKit.AddImage(_editBanner, new Color(WordRunnerPalette.Warning.r, WordRunnerPalette.Warning.g, WordRunnerPalette.Warning.b, 0.95f), 27f);
            _editText = UIKit.AddText(UIKit.CreateRect("Text", _editBanner), "", 24f, UIKit.ChipText, FontStyles.Normal, TextAlignmentOptions.Center, font);
            UIKit.Stretch(_editText.rectTransform, 8f);
            _editText.richText = true;
            _editBanner.gameObject.SetActive(false);

            // Aviso de oración completa (cupo lleno).
            _fullBanner = UIKit.CreateRect("FullBanner", root);
            UIKit.Place(_fullBanner, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(980f, 48f));
            UIKit.AddImage(_fullBanner, FadeColor(WordRunnerPalette.Panel, 0.92f), 24f);
            _fullText = UIKit.AddText(UIKit.CreateRect("Text", _fullBanner), "", 24f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, font);
            UIKit.Stretch(_fullText.rectTransform, 6f);
            _fullText.richText = true;
            _fullText.text = $"¡Oración completa!   <color={UIKit.Hex(WordRunnerPalette.Correct)}>Enter / Triángulo</color> enviar   ·   <color={UIKit.Hex(WordRunnerPalette.Warning)}>Tab / R1</color> ordenar";
            _fullBanner.gameObject.SetActive(false);

            _chipRow = UIKit.CreateRect("ChipRow", root);
            UIKit.Place(_chipRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(1760f, 104f));
            var rowLayout = _chipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 14f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;
        }

        /// <summary>Ancla un elemento a todo el ancho del padre, pegado arriba.</summary>
        private static void TopStretch(RectTransform rt, float y, float height, float widthDelta)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(widthDelta, height);
        }

        private static Color FadeColor(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        // ------------------------------------------------------------------
        // Eventos
        // ------------------------------------------------------------------
        private void OnWordCollected(WordEntry word)
        {
            if (word == null) return;
            // Cupo: nunca más chips que palabras tiene la oración (ni durante el modo editor).
            var builder = WordRunner.Words.SentenceBuilder.Active;
            if (builder != null && (_live.Count >= builder.Capacity || builder.IsEditing)) return;
            ReleaseResult(immediate: true); // el intento anterior ya no se muestra
            var chip = WordChip.Create(_chipRow, word, font);
            _live.Add(chip);
            chip.PopIn();
            Refresh();
        }

        private void OnWordDiscarded(WordEntry word)
        {
            if (word == null) return;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                if (_live[i] == null || _live[i].Word == null || _live[i].Word.id != word.id) continue;
                _live[i].FadeOutAndDestroy();
                _live.RemoveAt(i);
                break;
            }
            Refresh();
        }

        private void OnTargetSentenceChanged(SentenceEntry sentence)
        {
            ReleaseResult(immediate: true);
            foreach (var chip in _live) if (chip != null) chip.FadeOutAndDestroy(0.18f);
            _live.Clear();
            ShowTarget(sentence, animate: true);
            Refresh();
        }

        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            FreezeChips();
            if (_fallback != null) StopCoroutine(_fallback);
            _fallback = StartCoroutine(FallbackRelease());
        }

        /// <summary>
        /// RF10: resaltado sincronizado. Mientras la voz lee la oración se ilumina la casilla
        /// (punto) de la palabra que suena y, si la oración ya está armada, su chip.
        /// </summary>
        private void OnWordSpoken(SentenceEntry sentence, int index)
        {
            if (index < 0)
            {
                foreach (var dot in _dots) if (dot != null) dot.rectTransform.localScale = Vector3.one;
                SpokenIndex = -1;
                Refresh();
                return;
            }
            SpokenIndex = index;
            if (sentence == _target)
            {
                for (int i = 0; i < _dots.Count; i++)
                {
                    if (_dots[i] == null) continue;
                    bool now = i == index;
                    _dots[i].rectTransform.localScale = now ? new Vector3(1.25f, 1.8f, 1f) : Vector3.one;
                    if (now) _dots[i].color = WordRunnerPalette.Warning;
                }
            }
            var chips = _result.Count == sentence.wordIds.Length ? _result : _live.Count == sentence.wordIds.Length ? _live : null;
            if (chips != null && index < chips.Count && chips[index] != null) chips[index].PlaySpoken();
        }

        /// <summary>Palabra que está sonando ahora (-1 = ninguna). Para pruebas.</summary>
        public int SpokenIndex { get; private set; } = -1;

        private IEnumerator FallbackRelease()
        {
            yield return new WaitForSecondsRealtime(fallbackReleaseSeconds);
            _fallback = null;
            ReleaseResult();
        }

        // ------------------------------------------------------------------
        // API para el FeedbackManager
        // ------------------------------------------------------------------

        /// <summary>
        /// Pasa los chips en construcción a "resultado" (siguen visibles) y deja libre la fila para
        /// el siguiente intento. Es idempotente: se puede llamar varias veces por análisis.
        /// </summary>
        public IReadOnlyList<WordChip> FreezeChips()
        {
            if (_live.Count > 0)
            {
                _result.AddRange(_live);
                _live.Clear();
            }
            Refresh();
            return _result;
        }

        /// <summary>Registra un objeto del feedback (casilla fantasma, flecha) que se retira junto con los chips.</summary>
        public void AddResultObject(GameObject go)
        {
            if (go != null) _resultObjects.Add(go);
            Refresh();
        }

        /// <summary>Inserta una casilla fantasma en el hueco 'index' de la fila de chips.</summary>
        public WordChip InsertGhost(int index, Color categoryColor, string label)
        {
            var ghost = WordChip.CreateGhost(_chipRow, categoryColor, label, font);
            ghost.transform.SetSiblingIndex(Mathf.Clamp(index, 0, _chipRow.childCount - 1));
            AddResultObject(ghost.gameObject);
            ghost.PopIn(0.25f);
            ghost.StartGhostBlink();
            return ghost;
        }

        /// <summary>Retira los chips del último análisis y todo lo que el feedback haya añadido.</summary>
        public void ReleaseResult(float fade = 0.25f, bool immediate = false)
        {
            if (_fallback != null) { StopCoroutine(_fallback); _fallback = null; }
            if (_result.Count == 0 && _resultObjects.Count == 0) return;

            foreach (var chip in _result) Dismiss(chip != null ? chip.gameObject : null, fade, immediate);
            foreach (var go in _resultObjects) Dismiss(go, fade, immediate);
            _result.Clear();
            _resultObjects.Clear();

            Refresh();
            ResultReleased?.Invoke();
        }

        private static void Dismiss(GameObject go, float fade, bool immediate)
        {
            if (go == null) return;
            var chip = go.GetComponent<WordChip>();
            if (chip != null && !immediate) chip.FadeOutAndDestroy(fade);
            else Destroy(go);
        }

        // ------------------------------------------------------------------
        // Panel de la oración objetivo
        // ------------------------------------------------------------------
        private void ShowTarget(SentenceEntry sentence, bool animate)
        {
            _target = sentence;
            _targetPanel.gameObject.SetActive(true);

            bool hasTarget = sentence != null;
            UpdateTitle();
            _hint.color = hasTarget ? WordRunnerPalette.Text : WordRunnerPalette.Correct;
            _hint.text = hasTarget
                ? (string.IsNullOrEmpty(sentence.translationEs) ? "(sin pista)" : sentence.translationEs)
                : "¡Puerta abierta! Ve a la salida";

            // Un punto por casilla (máximo 12 para que quepan).
            int slots = hasTarget && sentence.wordIds != null ? Mathf.Min(sentence.wordIds.Length, 12) : 0;
            foreach (var dot in _dots) if (dot != null) Destroy(dot.gameObject);
            _dots.Clear();
            for (int i = 0; i < slots; i++)
            {
                var dotRt = UIKit.CreateRect($"Slot{i}", _slotsRow);
                _dots.Add(UIKit.AddImage(dotRt, FadeColor(WordRunnerPalette.Text, 0.25f), 6f));
                var le = dotRt.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 30f;
                le.preferredHeight = 12f;
            }
            _count.transform.SetAsLastSibling();
            _count.gameObject.SetActive(hasTarget);
            int total = hasTarget && sentence.wordIds != null ? sentence.wordIds.Length : 0;
            _count.text = total == 1 ? "1 casilla" : $"{total} casillas";

            if (animate)
            {
                if (_panelPop != null) StopCoroutine(_panelPop);
                _panelPop = StartCoroutine(PanelPop());
            }
        }

        private IEnumerator PanelPop()
        {
            yield return Tween.Run(0.35f, Ease.OutBack, k =>
            {
                _targetPanel.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, k);
                _panelGroup.alpha = Mathf.Clamp01(k * 1.5f);
            }, unscaled: true);
            _targetPanel.localScale = Vector3.one;
            _panelGroup.alpha = 1f;
        }

        // ------------------------------------------------------------------
        // Estado visual
        // ------------------------------------------------------------------
        private void Refresh()
        {
            // Puntos de casillas: se colorean con la categoría de cada palabra recogida.
            var shown = _result.Count > 0 ? _result : _live;
            for (int i = 0; i < _dots.Count; i++)
            {
                if (_dots[i] == null) continue;
                bool filled = i < shown.Count && shown[i] != null && shown[i].Word != null;
                _dots[i].color = filled ? WordRunnerPalette.ForPos(shown[i].Word.pos) : FadeColor(WordRunnerPalette.Text, 0.25f);
            }

            bool empty = _live.Count == 0 && _result.Count == 0 && _resultObjects.Count == 0;
            _placeholder.gameObject.SetActive(empty && _target != null);

            // Cupo lleno: se recuerda cómo enviar u ordenar (si no se está ya editando).
            var builder = WordRunner.Words.SentenceBuilder.Active;
            bool full = _target != null && _live.Count > 0 && builder != null && _live.Count >= builder.Capacity;
            if (_fullBanner != null) _fullBanner.gameObject.SetActive(full && !(builder != null && builder.IsEditing));
        }
    }
}
