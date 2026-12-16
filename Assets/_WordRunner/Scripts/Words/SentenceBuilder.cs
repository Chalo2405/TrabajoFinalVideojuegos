// ============================================================================
// Guarda las palabras recogidas y las envía al analizador.
//   Submit      -> analiza y lanza RaiseSentenceAnalyzed
//   DiscardLast -> quita la última palabra y lanza RaiseWordDiscarded
//   BeginSentence(s) -> nueva oración objetivo y RaiseTargetSentenceChanged
//
// CUPO: solo se pueden recoger tantas palabras como tiene la oración objetivo
// ("I am Luis" -> 3). Con el cupo lleno, las demás palabras rebotan.
//
// MODO EDITOR (Tab / R1): el jugador se queda quieto y ordena la oración sin
// tener que soltar y volver a recoger palabras:
//   A / D (flechas, cruceta o stick) -> mover la selección
//   Espacio (✕)                      -> agarrar / soltar la palabra seleccionada;
//                                       agarrada, A / D la cambian de sitio
//   Retroceso / Q (□)                -> devolver al mundo la palabra seleccionada
//   Enter / E (△)                    -> enviar la oración
//   Tab (R1)                         -> salir del modo editor
// La UI (casillas del HUD) solo escucha GameEvents: no conoce esta clase.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Words.Analysis;

namespace WordRunner.Words
{
    public class SentenceBuilder : MonoBehaviour
    {
        /// <summary>Instancia activa en la escena (la consultan los WordPickup).</summary>
        public static SentenceBuilder Active { get; private set; }

        [Tooltip("Máximo absoluto de palabras (el cupo real es el largo de la oración objetivo).")]
        [SerializeField] private int maxWords = 8;
        [Tooltip("Activar reglas de concordancia (a/an, am/is/are, -s).")]
        [SerializeField] private bool checkAgreement = true;

        public SentenceEntry Target { get; private set; }
        public IReadOnlyList<WordEntry> Words => _words;
        public int MaxWords => maxWords;
        /// <summary>Palabras que caben: tantas como tiene la oración objetivo.</summary>
        public int Capacity => Target != null && Target.wordIds != null ? Mathf.Min(maxWords, Target.wordIds.Length) : maxWords;
        public bool IsFull => _words.Count >= Capacity;
        /// <summary>True si ahora mismo se puede recoger otra palabra.</summary>
        public bool CanAccept => Target != null && !IsFull && !_locked && !IsEditing;

        // --- Modo editor ---
        public bool IsEditing { get; private set; }
        public int Cursor { get; private set; }
        public bool Grabbed { get; private set; }

        private readonly List<WordEntry> _words = new();
        private ISentenceAnalyzer _analyzer;
        private bool _locked; // pausa o nivel terminado
        private float _repeatAt;
        private int _heldDir;

        private void Awake()
        {
            Active = this;
            _analyzer = new SentenceAnalyzer(WordCatalog.Default) { CheckAgreement = checkAgreement };
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        private void OnEnable()
        {
            GameEvents.WordCollected += OnWordCollected;
            GameEvents.PauseToggled += OnPauseToggled;
            GameEvents.LevelCompleted += OnLevelCompleted;
            GameEvents.LevelFailed += OnLevelFailed;
        }

        private void OnDisable()
        {
            GameEvents.WordCollected -= OnWordCollected;
            GameEvents.PauseToggled -= OnPauseToggled;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GameEvents.LevelFailed -= OnLevelFailed;
        }

        /// <summary>Permite inyectar otro analizador (pruebas o futuro modelo de dominio).</summary>
        public void SetAnalyzer(ISentenceAnalyzer analyzer) => _analyzer = analyzer ?? _analyzer;

        private void OnPauseToggled(bool paused)
        {
            _locked = paused;
            if (paused) SetEditing(false);
        }

        private void OnLevelCompleted(LevelResult _) { _locked = true; SetEditing(false); }
        private void OnLevelFailed(LevelResult _) { _locked = true; SetEditing(false); }

        private void Update()
        {
            if (_locked || Target == null) return;
            var submit = InputHub.Submit;
            var discard = InputHub.DiscardLast;
            var edit = InputHub.EditMode;

            if (edit != null && edit.WasPressedThisFrame()) { ToggleEditing(); return; }

            if (IsEditing)
            {
                UpdateEditInput();
                if (InputHub.Jump != null && InputHub.Jump.WasPressedThisFrame()) ToggleGrab();
                if (discard != null && discard.WasPressedThisFrame()) DiscardAt(Cursor);
                if (submit != null && submit.WasPressedThisFrame()) Submit();
                return;
            }

            if (submit != null && submit.WasPressedThisFrame()) Submit();
            if (discard != null && discard.WasPressedThisFrame()) DiscardLast();
        }

        /// <summary>Izquierda / derecha con repetición al mantener (como un menú).</summary>
        private void UpdateEditInput()
        {
            var move = InputHub.Move;
            if (move == null) return;
            float x = move.ReadValue<Vector2>().x;
            int dir = x > 0.5f ? 1 : x < -0.5f ? -1 : 0;
            if (dir == 0) { _heldDir = 0; return; }
            if (dir != _heldDir) { _heldDir = dir; _repeatAt = Time.unscaledTime + 0.4f; Step(dir); }
            else if (Time.unscaledTime >= _repeatAt) { _repeatAt = Time.unscaledTime + 0.15f; Step(dir); }
        }

        private void Step(int dir)
        {
            if (Grabbed) MoveWord(Cursor, Cursor + dir);
            else MoveCursor(dir);
        }

        /// <summary>Empieza una nueva oración (null = no hay oración activa, p. ej. puerta abierta).</summary>
        public void BeginSentence(SentenceEntry sentence)
        {
            SetEditing(false);
            _words.Clear();
            Target = sentence;
            GameEvents.RaiseTargetSentenceChanged(sentence);
        }

        private void OnWordCollected(WordEntry word)
        {
            if (word == null || !CanAccept) return;
            _words.Add(word);
        }

        /// <summary>Envía la oración actual al analizador. Devuelve el resultado (o null si no había nada).</summary>
        public SentenceAnalysisResult Submit()
        {
            if (Target == null || _words.Count == 0) return null;
            SetEditing(false);
            var result = _analyzer.Analyze(new List<WordEntry>(_words), Target);
            _words.Clear();
            if (result.isCorrect) Target = null; // queda en espera de la siguiente oración
            GameEvents.RaiseSentenceAnalyzed(result);
            return result;
        }

        /// <summary>Quita la última palabra recogida.</summary>
        public void DiscardLast() => DiscardAt(_words.Count - 1);

        /// <summary>Devuelve al mundo la palabra de la posición 'index'.</summary>
        public void DiscardAt(int index)
        {
            if (index < 0 || index >= _words.Count) return;
            var word = _words[index];
            _words.RemoveAt(index);
            GameEvents.RaiseWordDiscarded(word);
            if (IsEditing)
            {
                Grabbed = false;
                if (_words.Count == 0) { SetEditing(false); return; }
                Cursor = Mathf.Clamp(Cursor, 0, _words.Count - 1);
                GameEvents.RaiseEditCursorChanged(Cursor, Grabbed);
            }
        }

        // ------------------------------------------------------------------
        // Modo editor
        // ------------------------------------------------------------------
        public void ToggleEditing() => SetEditing(!IsEditing);

        /// <summary>Activa o desactiva el modo editor (necesita al menos una palabra recogida).</summary>
        public void SetEditing(bool on)
        {
            if (on && (_words.Count == 0 || Target == null || _locked)) return;
            if (on == IsEditing) return;
            IsEditing = on;
            Grabbed = false;
            _heldDir = 0;
            if (on) Cursor = _words.Count - 1;
            GameEvents.RaiseEditModeChanged(on);
            if (on) GameEvents.RaiseEditCursorChanged(Cursor, Grabbed);
        }

        public void MoveCursor(int dir)
        {
            if (!IsEditing || _words.Count == 0) return;
            int next = Mathf.Clamp(Cursor + dir, 0, _words.Count - 1);
            if (next == Cursor) return;
            Cursor = next;
            GameEvents.RaiseEditCursorChanged(Cursor, Grabbed);
        }

        public void ToggleGrab()
        {
            if (!IsEditing || _words.Count == 0) return;
            Grabbed = !Grabbed;
            GameEvents.RaiseEditCursorChanged(Cursor, Grabbed);
        }

        /// <summary>Cambia una palabra de sitio (la seleccionada la acompaña si estaba agarrada).</summary>
        public bool MoveWord(int from, int to)
        {
            if (from < 0 || from >= _words.Count) return false;
            to = Mathf.Clamp(to, 0, _words.Count - 1);
            if (to == from) return false;
            var w = _words[from];
            _words.RemoveAt(from);
            _words.Insert(to, w);
            if (Cursor == from) Cursor = to;
            GameEvents.RaiseWordsReordered(from, to);
            GameEvents.RaiseEditCursorChanged(Cursor, Grabbed);
            return true;
        }
    }
}
