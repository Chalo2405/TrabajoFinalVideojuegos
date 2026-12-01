// ============================================================================
// Guarda las palabras recogidas y las envía al analizador.
//   Submit      -> analiza y lanza RaiseSentenceAnalyzed
//   DiscardLast -> quita la última palabra y lanza RaiseWordDiscarded
//   BeginSentence(s) -> nueva oración objetivo y RaiseTargetSentenceChanged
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

        [Tooltip("Máximo de palabras que caben en las casillas.")]
        [SerializeField] private int maxWords = 8;
        [Tooltip("Activar reglas de concordancia (a/an, am/is/are, -s).")]
        [SerializeField] private bool checkAgreement = true;

        public SentenceEntry Target { get; private set; }
        public IReadOnlyList<WordEntry> Words => _words;
        public int MaxWords => maxWords;
        public bool IsFull => _words.Count >= maxWords;
        /// <summary>True si ahora mismo se puede recoger otra palabra.</summary>
        public bool CanAccept => Target != null && !IsFull && !_locked;

        private readonly List<WordEntry> _words = new();
        private ISentenceAnalyzer _analyzer;
        private bool _locked; // pausa o nivel completado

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
        }

        private void OnDisable()
        {
            GameEvents.WordCollected -= OnWordCollected;
            GameEvents.PauseToggled -= OnPauseToggled;
            GameEvents.LevelCompleted -= OnLevelCompleted;
        }

        /// <summary>Permite inyectar otro analizador (pruebas o futuro modelo de dominio).</summary>
        public void SetAnalyzer(ISentenceAnalyzer analyzer) => _analyzer = analyzer ?? _analyzer;

        private void OnPauseToggled(bool paused) => _locked = paused;
        private void OnLevelCompleted(LevelResult _) => _locked = true;

        private void Update()
        {
            if (_locked || Target == null) return;
            var submit = InputHub.Submit;
            var discard = InputHub.DiscardLast;
            if (submit != null && submit.WasPressedThisFrame()) Submit();
            if (discard != null && discard.WasPressedThisFrame()) DiscardLast();
        }

        /// <summary>Empieza una nueva oración (null = no hay oración activa, p. ej. puerta abierta).</summary>
        public void BeginSentence(SentenceEntry sentence)
        {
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
            var result = _analyzer.Analyze(new List<WordEntry>(_words), Target);
            _words.Clear();
            if (result.isCorrect) Target = null; // queda en espera de la siguiente oración
            GameEvents.RaiseSentenceAnalyzed(result);
            return result;
        }

        /// <summary>Quita la última palabra recogida.</summary>
        public void DiscardLast()
        {
            if (_words.Count == 0) return;
            var last = _words[_words.Count - 1];
            _words.RemoveAt(_words.Count - 1);
            GameEvents.RaiseWordDiscarded(last);
        }
    }
}
