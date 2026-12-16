// ============================================================================
// Bucle de juego con máquina de estados:
//   Loading -> Playing <-> Paused -> LevelComplete | LevelFailed
//   - Lleva la cuenta de oraciones, errores, tiempo y VIDAS (3 por nivel): cada
//     oración enviada mal quita una; sin vidas el nivel se pierde (LevelFailed).
//   - Pide cada oración a un ISentenceSource justo cuando hace falta: con la
//     dificultad dinámica (LearningDirector) la siguiente oración ya se elige con
//     el nivel de inglés actualizado por la anterior.
//   - Al completar las N oraciones abre la puerta de salida.
//   - Al cruzar la puerta calcula el LevelResult (estrellas = vidas que quedan)
//     y lanza RaiseLevelCompleted.
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Speech;
using WordRunner.Words;

namespace WordRunner.Levels
{
    public enum GameState { Loading, Playing, Paused, LevelComplete, LevelFailed }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private SentenceBuilder sentenceBuilder;
        [Tooltip("Pausa entre una oración correcta y la siguiente (para ver el feedback).")]
        [SerializeField] private float delayBetweenSentences = 1.2f;
        [Tooltip("Espera máxima extra mientras la voz (TTS) termina de leer la oración.")]
        [SerializeField] private float maxWaitForSpeech = 4f;

        public GameState State { get; private set; } = GameState.Loading;
        /// <summary>Mapa (LevelData) sobre el que se juega esta partida.</summary>
        public LevelData Level { get; private set; }
        /// <summary>Identificador de la partida (p. ej. "tier_2" = nivel de inglés 3).</summary>
        public string StageId { get; private set; }
        public int SentenceIndex { get; private set; }
        public int SentencesTotal { get; private set; }
        public int SentencesCorrect { get; private set; }
        public int Mistakes { get; private set; }
        public float ElapsedTime { get; private set; }
        public bool DoorOpen { get; private set; }
        public float ParTimeSeconds { get; private set; }
        public int Lives { get; private set; }
        public int MaxLives { get; private set; } = 3;
        public bool IsOver => State == GameState.LevelComplete || State == GameState.LevelFailed;
        public SentenceEntry CurrentSentence { get; private set; }
        public LevelResult LastResult { get; private set; }

        private ISentenceSource _source;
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

        /// <summary>Compatibilidad: partida con las oraciones fijas de un LevelData.</summary>
        public void StartLevel(LevelData level, LevelMap map)
        {
            var list = new List<SentenceEntry>();
            foreach (var id in level.sentenceIds)
            {
                var s = WordCatalog.Default.GetSentence(id);
                if (s != null) list.Add(s);
                else Debug.LogWarning($"[GameManager] La oración '{id}' de {level.name} no existe en sentences.json");
            }
            StartStage(level, map, new FixedSentenceSource(list), list.Count, level.parTimeSeconds, level.id);
        }

        /// <summary>Lo llama el LevelLoader cuando el mapa ya está instanciado.</summary>
        public void StartStage(LevelData level, LevelMap map, ISentenceSource source, int sentenceCount, float parTimeSeconds, string stageId, int lives = 3)
        {
            MaxLives = Mathf.Max(1, lives);
            Lives = MaxLives;
            Level = level;
            _map = map;
            _source = source;
            SentencesTotal = Mathf.Max(0, sentenceCount);
            ParTimeSeconds = parTimeSeconds;
            StageId = stageId;

            SentenceIndex = 0; SentencesCorrect = 0; Mistakes = 0; ElapsedTime = 0f; DoorOpen = false;
            if (_map != null && _map.exitDoor != null) _map.exitDoor.SetOpen(false, instant: true);

            State = GameState.Playing;
            GameEvents.RaiseLivesChanged(Lives, MaxLives);
            if (SentencesTotal == 0) OpenExit(); // partida sin oraciones: la puerta queda abierta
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
            CurrentSentence = _source?.NextSentence();
            if (CurrentSentence == null) { OpenExit(); return; }
            if (sentenceBuilder != null) sentenceBuilder.BeginSentence(CurrentSentence);
            else GameEvents.RaiseTargetSentenceChanged(CurrentSentence);
        }

        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            if (IsOver || State == GameState.Loading) return;
            if (!result.isCorrect)
            {
                Mistakes++;
                Lives = Mathf.Max(0, Lives - 1);
                GameEvents.RaiseLivesChanged(Lives, MaxLives);
                if (Lives == 0) FailLevel();
                return;
            }

            SentencesCorrect++;
            SentenceIndex++;
            if (SentenceIndex < SentencesTotal) StartCoroutine(NextSentenceAfterDelay());
            else OpenExit();
        }

        private IEnumerator NextSentenceAfterDelay()
        {
            yield return new WaitForSeconds(delayBetweenSentences);
            // RF10: se deja terminar a la voz que lee la oración correcta.
            float waited = 0f;
            while (TtsSpeaker.IsSpeaking && waited < maxWaitForSpeech) { waited += Time.deltaTime; yield return null; }
            if (!IsOver) BeginCurrentSentence();
        }

        private void OpenExit()
        {
            DoorOpen = true;
            if (sentenceBuilder != null) sentenceBuilder.BeginSentence(null);
            if (_map != null && _map.exitDoor != null) _map.exitDoor.SetOpen(true, instant: false);
        }

        /// <summary>RF6: el jugador recupera una vida perdida (ayuda adaptativa).</summary>
        public bool RestoreLife()
        {
            if (IsOver || Lives >= MaxLives) return false;
            Lives++;
            GameEvents.RaiseLivesChanged(Lives, MaxLives);
            return true;
        }

        /// <summary>Sin vidas: el nivel se pierde.</summary>
        private void FailLevel()
        {
            if (IsOver) return;
            if (State == GameState.Paused) Time.timeScale = 1f;
            State = GameState.LevelFailed;
            StopAllCoroutines();
            LastResult = new LevelResult
            {
                levelId = !string.IsNullOrEmpty(StageId) ? StageId : Level != null ? Level.id : "unknown",
                sentencesCorrect = SentencesCorrect,
                sentencesTotal = SentencesTotal,
                mistakes = Mistakes,
                timeSeconds = ElapsedTime,
                stars = 0,
                livesLeft = 0,
                failed = true
            };
            GameEvents.RaiseLevelFailed(LastResult);
        }

        /// <summary>Lo llama ExitDoor cuando el jugador cruza la puerta abierta.</summary>
        public void CompleteLevel()
        {
            if (IsOver || !DoorOpen) return;
            State = GameState.LevelComplete;

            LastResult = new LevelResult
            {
                levelId = !string.IsNullOrEmpty(StageId) ? StageId : Level != null ? Level.id : "unknown",
                sentencesCorrect = SentencesCorrect,
                sentencesTotal = SentencesTotal,
                mistakes = Mistakes,
                timeSeconds = ElapsedTime,
                // Estrellas = vidas que quedan (3 sin errores, 1 si se llegó con la última vida).
                stars = Mathf.Clamp(Lives, 1, 3),
                livesLeft = Lives
            };
            GameEvents.RaiseLevelCompleted(LastResult);
        }
    }
}
