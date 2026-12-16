// ============================================================================
// RF5 / RF6 / RF11 / RF15 - Lo que se guarda del aprendizaje del jugador.
// Va dentro del archivo de guardado (JsonFileProgressStore, versión 3):
//   - modelo de dominio: dominio por palabra, por patrón y por sub-destreza
//   - nivel de inglés actual, el más alto alcanzado y las partidas perdidas seguidas
//   - historial: oraciones ya vistas (para no repetir) y estadísticas
//   - logros desbloqueados y el progreso de las rachas
// ============================================================================
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace WordRunner.Learning
{
    /// <summary>Estimación del dominio de un elemento (palabra, patrón o sub-destreza).</summary>
    [Serializable]
    public class MasteryStat
    {
        /// <summary>Dominio estimado 0..1 (media móvil exponencial de los aciertos).</summary>
        public float value;
        public int seen;
        public int correct;

        /// <summary>Registra un intento (outcome 1 = bien, 0 = mal). El primero pesa más para arrancar rápido.</summary>
        public void Record(float outcome, float alpha)
        {
            outcome = Mathf.Clamp01(outcome);
            float a = seen == 0 ? Mathf.Max(alpha, 0.5f) : alpha;
            value = Mathf.Clamp01(value + a * (outcome - value));
            seen++;
            if (outcome >= 0.5f) correct++;
        }

        [JsonIgnore] public float Accuracy => seen == 0 ? 0f : correct / (float)seen;
    }

    [Serializable]
    public class LearningStats
    {
        public int stagesCompleted;
        public int stagesFailed;
        public int livesLost;
        public int livesRestored;
        public int sentencesCorrect;
        public int sentencesAttempted;   // envíos (correctos + incorrectos)
        public int firstTryStreak, bestFirstTryStreak;
        public int promotions, demotions, comebacks;
        public int sentencesHeard;       // oraciones escuchadas con la voz (RF10)
        public float totalPlaySeconds;
    }

    [Serializable]
    public class LearningSaveData
    {
        // --- Nivel de inglés y dificultad dinámica (RF6) ---
        public int currentTier;
        public int highestTier;
        public int consecutiveFails;
        public bool pendingComeback;
        /// <summary>Obsoleto (sistema de barra anterior); solo se lee para migrar guardados viejos.</summary>
        public float difficultyRating;

        // --- Modelo de dominio (RF5) ---
        public Dictionary<string, MasteryStat> words = new();
        public Dictionary<string, MasteryStat> patterns = new();
        public MasteryStat vocabulary = new();   // RF12: ¿elige las palabras correctas?
        public MasteryStat wordOrder = new();    // RF12: ¿las ordena bien?
        public Dictionary<string, int> seenSentences = new();
        public List<string> recentSentences = new();
        public List<int> recentOutcomes = new(); // 1 = bien, 0 = mal (desempeño reciente)

        // --- Logros (RF11) ---
        public List<string> achievements = new();
        public Dictionary<string, int> achievementProgress = new();

        public LearningStats stats = new();
        public int lastMapIndex = -1;

        /// <summary>Repara colecciones nulas (archivos antiguos o editados a mano).</summary>
        public LearningSaveData Sanitize()
        {
            words ??= new Dictionary<string, MasteryStat>();
            patterns ??= new Dictionary<string, MasteryStat>();
            vocabulary ??= new MasteryStat();
            wordOrder ??= new MasteryStat();
            seenSentences ??= new Dictionary<string, int>();
            recentSentences ??= new List<string>();
            recentOutcomes ??= new List<int>();
            achievements ??= new List<string>();
            achievementProgress ??= new Dictionary<string, int>();
            stats ??= new LearningStats();
            if (float.IsNaN(difficultyRating) || difficultyRating < 0f) difficultyRating = 0f;
            // Guardados con la barra anterior: el nivel era la parte entera del "rating".
            if (currentTier == 0 && difficultyRating >= 1f) currentTier = Mathf.FloorToInt(difficultyRating);
            difficultyRating = 0f;
            currentTier = Mathf.Max(0, currentTier);
            consecutiveFails = Mathf.Max(0, consecutiveFails);
            highestTier = Mathf.Max(highestTier, currentTier);
            return this;
        }
    }
}
