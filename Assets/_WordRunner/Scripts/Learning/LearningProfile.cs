// ============================================================================
// Perfil de aprendizaje del jugador: une los datos guardados con los sistemas que
// trabajan sobre ellos. Lo comparten el juego (LearningDirector) y los menús
// (Perfil MCER, Logros, Seleccionar nivel), así todos ven exactamente lo mismo.
//
//   LearningProfile.Current.Model         -> modelo de dominio (RF5)
//   LearningProfile.Current.Difficulty    -> dificultad dinámica (RF6)
//   LearningProfile.Current.Achievements  -> logros (RF11)
//   LearningProfile.Current.Save()        -> guarda en el archivo versionado (RF15)
//
// Se carga del almacén activo (ProgressStore.Current). Si las pruebas cambian de
// almacén, el perfil se vuelve a cargar solo.
// ============================================================================
using UnityEngine;
using WordRunner.Progression;
using WordRunner.Words;

namespace WordRunner.Learning
{
    public class LearningProfile : IStatSource
    {
        private static LearningProfile _current;
        private static IProgressStore _loadedFrom;

        public static LearningProfile Current
        {
            get
            {
                var store = ProgressStore.Current;
                if (_current == null || !ReferenceEquals(_loadedFrom, store))
                {
                    _current = new LearningProfile(store.LoadLearning(), store);
                    _loadedFrom = store;
                }
                return _current;
            }
        }

        /// <summary>Descarta el perfil en memoria (se vuelve a leer del almacén la próxima vez).</summary>
        public static void Reload() { _current = null; _loadedFrom = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Reload();

        public LearningSaveData Data { get; }
        public PlayerModel Model { get; }
        public DifficultyDirector Difficulty { get; }
        public AchievementTracker Achievements { get; }
        public DifficultyConfig Config => Difficulty.Config;
        private readonly IProgressStore _store;

        public LearningProfile(LearningSaveData data, IProgressStore store = null, IWordRepository catalog = null,
                               DifficultyConfig config = null, AchievementCatalog achievements = null)
        {
            Data = (data ?? new LearningSaveData()).Sanitize();
            _store = store;
            Model = new PlayerModel(Data, catalog ?? WordCatalog.Default);
            Difficulty = new DifficultyDirector(config ?? DifficultyConfig.Default, Data.currentTier, Data.recentOutcomes,
                                                Data.consecutiveFails, Data.pendingComeback);
            Achievements = new AchievementTracker(achievements ?? AchievementCatalog.Default, Data);
        }

        public int CurrentTier => Difficulty.Tier;
        /// <summary>Nivel desbloqueado más alto (no el de la partida en curso).</summary>
        public DifficultyTier CurrentTierInfo => Difficulty.Config.Get(Difficulty.Tier);

        /// <summary>Copia el estado vivo a los datos y los escribe (escritura atómica del almacén).</summary>
        public void Save()
        {
            Data.currentTier = Difficulty.Tier;
            Data.consecutiveFails = Difficulty.ConsecutiveFails;
            Data.pendingComeback = Difficulty.PendingComeback;
            Data.highestTier = Mathf.Max(Data.highestTier, Difficulty.Tier);
            _store?.SaveLearning(Data);
        }

        // ------------------------------------------------------------------
        // Estadísticas de por vida para los logros (IStatSource)
        // ------------------------------------------------------------------
        public float Get(string stat)
        {
            var s = Data.stats;
            switch (stat)
            {
                case "stagesCompleted": return s.stagesCompleted;
                case "sentencesCorrect": return s.sentencesCorrect;
                case "sentencesAttempted": return s.sentencesAttempted;
                case "bestFirstTryStreak": return s.bestFirstTryStreak;
                case "comebacks": return s.comebacks;
                case "stagesFailed": return s.stagesFailed;
                case "promotions": return s.promotions;
                case "sentencesHeard": return s.sentencesHeard;
                case "highestTier": return Mathf.Max(Data.highestTier, Difficulty.Tier);
                case "tier": return Difficulty.Tier;
                case "wordsMastered": return Model.WordsMastered;
                case "vocabSkill": return Data.vocabulary.value;
                case "orderSkill": return Data.wordOrder.value;
                case "coins": return _store != null ? _store.LoadPlayer().coins : 0f;
                default: return float.NaN;
            }
        }
    }
}
