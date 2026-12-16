// ============================================================================
// RF5 + RF6 + RF11 en la partida. Une el juego con el perfil de aprendizaje:
//
//   - Al empezar fija el nivel de inglés (el guardado o el elegido en el menú),
//     prepara la ayuda adaptativa y crea el selector de contenido con una semilla
//     nueva: las oraciones SIEMPRE salen al azar (aprender, no memorizar).
//   - Da al GameManager la siguiente oración (ISentenceSource) y al LevelLoader los
//     distractores, según el nivel y la ayuda ACTUALES.
//   - Escucha SentenceAnalyzed: actualiza el modelo de dominio, ajusta la ayuda
//     (RF6), devuelve vidas cuando toca, cuenta estadísticas y comprueba logros.
//   - LevelCompleted -> sube un nivel de inglés.  LevelFailed -> baja uno.
//   - Guarda el perfil después de cada cambio (robusto ante cierres inesperados).
//
// Publica: DifficultyChanged, AssistChanged y AchievementUnlocked.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Words;

namespace WordRunner.Learning
{
    public class LearningDirector : MonoBehaviour, ISentenceSource
    {
        public static LearningDirector Instance { get; private set; }

        public LearningProfile Profile { get; private set; }
        public ContentSelector Selector { get; private set; }
        public DifficultyDirector Difficulty => Profile?.Difficulty;
        public int Tier => Difficulty?.Tier ?? 0;
        /// <summary>Nivel que se juega ahora, con los ajustes de la ayuda adaptativa.</summary>
        public DifficultyTier CurrentTier => Difficulty?.CurrentTier ?? DifficultyConfig.Default.Get(0);
        /// <summary>Nivel que se juega en esta partida.</summary>
        public int StageStartTier { get; private set; }
        /// <summary>Vidas de esta partida (3, o 5 tras varias derrotas seguidas).</summary>
        public int StageLives { get; private set; } = 3;
        /// <summary>Nivel de la siguiente partida (la que cargan "Siguiente nivel" e "Intentar de nuevo").</summary>
        public int NextTier => LastChange.newTier;
        /// <summary>Cambio de nivel al terminar la partida (para las pantallas de resultado).</summary>
        public DifficultyChange LastChange { get; private set; }
        public SentenceEntry CurrentSentence { get; private set; }
        public int MistakesOnCurrentSentence { get; private set; }
        /// <summary>El jugador pidió escuchar la oración (pista): el acierto ya no cuenta como "al primer intento".</summary>
        public bool HintUsed { get; private set; }

        private float _sentenceStart;
        private LevelResult _lastStage;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            WorldSpeed.Multiplier = 1f;
        }

        private void OnEnable()
        {
            GameEvents.SentenceAnalyzed += OnSentenceAnalyzed;
            GameEvents.LevelCompleted += OnLevelCompleted;
            GameEvents.LevelFailed += OnLevelFailed;
        }

        private void OnDisable()
        {
            GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GameEvents.LevelFailed -= OnLevelFailed;
        }

        /// <summary>Prepara la partida. requestedTier &lt; 0 = seguir con el nivel guardado.</summary>
        public void BeginStage(int requestedTier, int seed = 0)
        {
            Profile = LearningProfile.Current;
            Profile.Difficulty.BeginStage(requestedTier); // nunca deja jugar un nivel bloqueado
            StageStartTier = Profile.Difficulty.StageTier;
            StageLives = Profile.Difficulty.LivesForStage;
            LastChange = new DifficultyChange { previousTier = StageStartTier, newTier = StageStartTier };
            var rng = seed == 0 ? new System.Random() : new System.Random(seed);
            Selector = new ContentSelector(WordCatalog.Default, Profile.Model, rng);
            WorldSpeed.Multiplier = CurrentTier.speed;
            GameEvents.RaiseAssistChanged(Profile.Difficulty.Assist);
        }

        // ------------------------------------------------------------------
        // Contenido
        // ------------------------------------------------------------------
        public SentenceEntry NextSentence()
        {
            if (Selector == null) BeginStage(-1);
            CurrentSentence = Selector.NextSentence(CurrentTier);
            MistakesOnCurrentSentence = 0;
            HintUsed = false;
            _sentenceStart = Time.time;
            return CurrentSentence;
        }

        public List<WordEntry> PickDistractors(SentenceEntry sentence)
        {
            if (Selector == null) BeginStage(-1);
            return Selector.PickDistractors(sentence, CurrentTier.distractors, CurrentTier);
        }

        /// <summary>RF6: con mucha ayuda, la primera palabra de la oración se muestra como pista.</summary>
        public string HintFor(SentenceEntry sentence)
        {
            if (sentence == null || Difficulty == null || !Difficulty.ShowsHint || sentence.wordIds.Length == 0) return null;
            return WordCatalog.Default.GetWord(sentence.wordIds[0])?.text;
        }

        // ------------------------------------------------------------------
        // Eventos del juego
        // ------------------------------------------------------------------
        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            if (result?.target == null || Profile == null) return;
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.LevelFailed && result.isCorrect) return;
            var stats = Profile.Data.stats;
            Profile.Model.Record(result);
            stats.sentencesAttempted++;

            bool assistChanged;
            StatBag sentenceEvent = null;
            if (!result.isCorrect)
            {
                MistakesOnCurrentSentence++;
                stats.firstTryStreak = 0;
                stats.livesLost++;
                assistChanged = Profile.Difficulty.RegisterMistake();
            }
            else
            {
                float seconds = Time.time - _sentenceStart;
                bool firstTry = MistakesOnCurrentSentence == 0 && !HintUsed;
                assistChanged = Profile.Difficulty.RegisterCorrect(firstTry, out bool restoreLife);
                if (restoreLife && GameManager.Instance != null && GameManager.Instance.RestoreLife()) stats.livesRestored++;
                stats.sentencesCorrect++;
                stats.firstTryStreak = firstTry ? stats.firstTryStreak + 1 : 0;
                stats.bestFirstTryStreak = Mathf.Max(stats.bestFirstTryStreak, stats.firstTryStreak);
                sentenceEvent = new StatBag(Profile)
                    .Set("sentence.firstTry", firstTry ? 1f : 0f)
                    .Set("sentence.seconds", seconds)
                    .Set("sentence.length", result.target.wordIds.Length)
                    .Set("sentence.tier", StageStartTier);
            }

            if (assistChanged) WorldSpeed.Multiplier = CurrentTier.speed;
            var unlocked = Profile.Achievements.Process(sentenceEvent != null ? "sentence" : null, (IStatSource)sentenceEvent ?? Profile);
            Profile.Save();

            if (assistChanged) GameEvents.RaiseAssistChanged(Profile.Difficulty.Assist);
            foreach (var a in unlocked) GameEvents.RaiseAchievementUnlocked(a.id);
        }

        private void OnLevelCompleted(LevelResult result)
        {
            if (result == null || Profile == null || ReferenceEquals(result, _lastStage)) return;
            _lastStage = result;
            var stats = Profile.Data.stats;
            stats.stagesCompleted++;
            stats.totalPlaySeconds += result.timeSeconds;

            var change = Profile.Difficulty.RegisterStageCompleted();
            LastChange = change;
            if (change.Promoted) stats.promotions++;
            if (Profile.Difficulty.ConsumeComeback(change)) stats.comebacks++;

            var stageEvent = new StatBag(Profile)
                .Set("stage.mistakes", result.mistakes)
                .Set("stage.time", result.timeSeconds)
                .Set("stage.secondsPerSentence", result.timeSeconds / Mathf.Max(1, result.sentencesTotal))
                .Set("stage.tier", StageStartTier)
                .Set("stage.stars", result.stars)
                .Set("stage.lives", result.livesLeft);
            var unlocked = Profile.Achievements.Process("stage", stageEvent);
            Profile.Save();
            GameEvents.RaiseDifficultyChanged(change.previousTier, change.newTier);
            foreach (var a in unlocked) GameEvents.RaiseAchievementUnlocked(a.id);
        }

        private void OnLevelFailed(LevelResult result)
        {
            if (result == null || Profile == null || ReferenceEquals(result, _lastStage)) return;
            _lastStage = result;
            var stats = Profile.Data.stats;
            stats.stagesFailed++;
            stats.totalPlaySeconds += result.timeSeconds;

            var change = Profile.Difficulty.RegisterStageFailed();
            LastChange = change;
            if (change.Demoted) stats.demotions++;
            // Una partida perdida rompe las rachas de niveles (p. ej. "Trío perfecto").
            var stageEvent = new StatBag(Profile)
                .Set("stage.mistakes", result.mistakes)
                .Set("stage.time", result.timeSeconds)
                .Set("stage.secondsPerSentence", 999f)
                .Set("stage.tier", StageStartTier)
                .Set("stage.stars", 0)
                .Set("stage.lives", 0);
            var unlocked = Profile.Achievements.Process("stage", stageEvent);
            Profile.Save();
            WorldSpeed.Multiplier = 1f;
            GameEvents.RaiseDifficultyChanged(change.previousTier, change.newTier);
            foreach (var a in unlocked) GameEvents.RaiseAchievementUnlocked(a.id);
        }

        /// <summary>RF10: el jugador usó "Escuchar" con la oración objetivo.</summary>
        public void NotifyHintUsed() => HintUsed = true;

        /// <summary>RF10: el jugador escuchó una oración completa (para estadísticas y logros).</summary>
        public void NotifySentenceHeard()
        {
            if (Profile == null) return;
            Profile.Data.stats.sentencesHeard++;
        }
    }
}
