// ============================================================================
// Bucle de juego con máquina de estados: Loading -> Playing <-> Paused -> LevelComplete
//   - Lleva la cuenta de oraciones, errores y tiempo.
//   - Al completar las N oraciones abre la puerta de salida.
//   - Al cruzar la puerta calcula el LevelResult y lanza RaiseLevelCompleted.
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Words;

namespace WordRunner.Levels
{
    public enum GameState { Loading, Playing, Paused, LevelComplete }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private SentenceBuilder sentenceBuilder;
        [Tooltip("Pausa entre una oración correcta y la siguiente (para ver el feedback).")]
        [SerializeField] private float delayBetweenSentences = 1.2f;

        public GameState State { get; private set; } = GameState.Loading;
        public LevelData Level { get; private set; }
        public int SentenceIndex { get; private set; }
        public int SentencesTotal => _sentences.Count;
        public int SentencesCorrect { get; private set; }
        public int Mistakes { get; private set; }
        public float ElapsedTime { get; private set; }
        public bool DoorOpen { get; private set; }
        public LevelResult LastResult { get; private set; }

        private readonly List<SentenceEntry> _sentences = new();
        private LevelMap _map;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        private void OnEnable() => GameEvents.SentenceAnalyzed += OnSentenceAnalyzed;
        private void OnDisable() => GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;

        /// <summary>Lo llama el LevelLoader cuando el mapa ya está instanciado.</summary>
        public void StartLevel(LevelData level, LevelMap map)
        {
            Level = level;
            _map = map;
            _sentences.Clear();
            foreach (var id in level.sentenceIds)
            {
                var s = WordCatalog.Default.GetSentence(id);
                if (s != null) _sentences.Add(s);
                else Debug.LogWarning($"[GameManager] La oración '{id}' de {level.name} no existe en sentences.json");
            }

            SentenceIndex = 0; SentencesCorrect = 0; Mistakes = 0; ElapsedTime = 0f; DoorOpen = false;
            if (_map != null && _map.exitDoor != null) _map.exitDoor.SetOpen(false, instant: true);

            State = GameState.Playing;
            if (_sentences.Count == 0) OpenExit(); // nivel sin oraciones: la puerta queda abierta
            else BeginCurrentSentence();
        }

        private void Update()
        {
            var pause = InputHub.Pause;
            if (pause != null && pause.WasPressedThisFrame()) TogglePause();
            if (State == GameState.Playing) ElapsedTime += Time.deltaTime;
        }

        // ------------------------------------------------------------------
        // Pausa (API pública para el menú de pausa del compañero B)
        // ------------------------------------------------------------------
        public void TogglePause() => SetPaused(State != GameState.Paused);

        public void SetPaused(bool paused)
        {
            if (paused && State != GameState.Playing) return;
            if (!paused && State != GameState.Paused) return;
            State = paused ? GameState.Paused : GameState.Playing;
            Time.timeScale = paused ? 0f : 1f;
            GameEvents.RaisePauseToggled(paused);
        }

        // ------------------------------------------------------------------
        // Oraciones
        // ------------------------------------------------------------------
        private void BeginCurrentSentence()
        {
            if (sentenceBuilder != null) sentenceBuilder.BeginSentence(_sentences[SentenceIndex]);
            else GameEvents.RaiseTargetSentenceChanged(_sentences[SentenceIndex]);
        }

        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            if (State == GameState.LevelComplete || State == GameState.Loading) return;
            if (!result.isCorrect)
            {
                Mistakes++;
                return;
            }

            SentencesCorrect++;
            SentenceIndex++;
            if (SentenceIndex < _sentences.Count) StartCoroutine(NextSentenceAfterDelay());
            else OpenExit();
        }

        private IEnumerator NextSentenceAfterDelay()
        {
            yield return new WaitForSeconds(delayBetweenSentences);
            if (State != GameState.LevelComplete) BeginCurrentSentence();
        }

        private void OpenExit()
        {
            DoorOpen = true;
            if (sentenceBuilder != null) sentenceBuilder.BeginSentence(null);
            if (_map != null && _map.exitDoor != null) _map.exitDoor.SetOpen(true, instant: false);
        }

        /// <summary>Lo llama ExitDoor cuando el jugador cruza la puerta abierta.</summary>
        public void CompleteLevel()
        {
            if (State == GameState.LevelComplete || !DoorOpen) return;
            State = GameState.LevelComplete;

            LastResult = new LevelResult
            {
                levelId = Level != null ? Level.id : "unknown",
                sentencesCorrect = SentencesCorrect,
                sentencesTotal = _sentences.Count,
                mistakes = Mistakes,
                timeSeconds = ElapsedTime,
                stars = StarCalculator.Calculate(Mistakes, ElapsedTime, Level)
            };
            GameEvents.RaiseLevelCompleted(LastResult);
        }
    }
}
