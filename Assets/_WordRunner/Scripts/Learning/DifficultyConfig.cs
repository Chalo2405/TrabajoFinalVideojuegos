// ============================================================================
// RF6 - Configuración de la dificultad dinámica (Resources/Learning/difficulty.json).
//
// Un "nivel" del juego es un NIVEL DE INGLÉS aproximado (A1 · Inicial ... A2 · Avanzado),
// cada uno con su propio mapa. Cada nivel define:
//   - qué oraciones del catálogo se pueden usar (MCER permitidos y longitud mínima/máxima)
//   - cuántos distractores aparecen
//   - la velocidad del mundo (palabras flotando y plataformas móviles)
//   - cuántas oraciones tiene una partida y el tiempo objetivo para las estrellas
// Las reglas de las vidas y de la ayuda adaptativa también están en el JSON.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Learning
{
    /// <summary>Un nivel de inglés (de dificultad).</summary>
    [Serializable]
    public class DifficultyTier
    {
        public string id = "A1.1";
        public string nameEs = "A1 · Inicial";
        public CefrLevel cefr = CefrLevel.A1;
        public List<CefrLevel> allowed = new() { CefrLevel.A1 };
        public int minLength = 2, maxLength = 4;
        public int distractors = 1;
        public float speed = 1f;
        public int sentencesPerStage = 3;
        public float parSecondsPerSentence = 30f;

        /// <summary>Copia con los valores ajustados por la ayuda adaptativa (RF6).</summary>
        public DifficultyTier Adjusted(int distractorCount, float worldSpeed, int min, int max) => new()
        {
            id = id, nameEs = nameEs, cefr = cefr, allowed = allowed, sentencesPerStage = sentencesPerStage,
            parSecondsPerSentence = parSecondsPerSentence, distractors = Mathf.Max(0, distractorCount), speed = worldSpeed,
            minLength = Mathf.Max(2, Mathf.Min(min, max)), maxLength = Mathf.Max(2, max)
        };

        public bool Allows(SentenceEntry s) =>
            s != null && allowed.Contains(s.level) && s.wordIds.Length >= minLength && s.wordIds.Length <= maxLength;
    }

    /// <summary>Reglas de las vidas y de la ayuda adaptativa (RF6).</summary>
    [Serializable]
    public class DifficultyRules
    {
        public int lives = 3;                  // vidas por nivel: cada oración enviada mal quita una
        public int extraLives = 5;             // vidas del siguiente intento tras varias derrotas seguidas
        public int extraLivesAfterFails = 2;   // partidas perdidas seguidas para conseguir las vidas extra
        public int maxAssist = 2;              // ayuda máxima (0 = normal, -1 = desafío)
        public int assistPerFailedStage = 1;   // ayuda con la que se empieza tras perder un nivel
        public int challengeStreak = 4;        // aciertos limpios seguidos para proponer un desafío
        public int mercyStreak = 2;            // aciertos seguidos con ayuda para recuperar una vida
        public int hintAtAssist = 2;           // desde esta ayuda se muestra la primera palabra como pista
        public float speedPerAssist = 0.12f;   // cuánto se frena (o acelera) el mundo por punto de ayuda
        public float fastSecondsPerWord = 3.5f;
        public int recentWindow = 8;           // oraciones que cuentan como "desempeño reciente"
    }

    public class DifficultyConfig
    {
        public const string ResourcePath = "Learning/difficulty";

        public DifficultyRules rules = new();
        public List<DifficultyTier> tiers = new();

        public int TierCount => tiers.Count;
        public int MaxTier => Mathf.Max(0, tiers.Count - 1);
        public DifficultyTier Get(int index) => tiers[Mathf.Clamp(index, 0, MaxTier)];

        private static DifficultyConfig _default;
        public static DifficultyConfig Default => _default ??= Load();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _default = null;

        private static readonly JsonSerializerSettings Settings = new()
        {
            Converters = { new StringEnumConverter() },
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore
        };

        public static DifficultyConfig Load()
        {
            var text = Resources.Load<TextAsset>(ResourcePath);
            if (text != null)
            {
                try
                {
                    var cfg = FromJson(text.text);
                    if (cfg.tiers.Count > 0) return cfg;
                }
                catch (Exception e) { Debug.LogError($"[Dificultad] difficulty.json no es válido: {e.Message}"); }
            }
            else Debug.LogWarning($"[Dificultad] Falta Resources/{ResourcePath}.json; se usan los valores por defecto.");
            return CreateDefault();
        }

        public static DifficultyConfig FromJson(string json)
        {
            var cfg = JsonConvert.DeserializeObject<DifficultyConfig>(json, Settings) ?? new DifficultyConfig();
            cfg.rules ??= new DifficultyRules();
            cfg.tiers = (cfg.tiers ?? new List<DifficultyTier>()).Where(t => t != null).ToList();
            foreach (var t in cfg.tiers) if (t.allowed == null || t.allowed.Count == 0) t.allowed = new List<CefrLevel> { t.cefr };
            return cfg;
        }

        /// <summary>Los mismos valores del JSON, por si el archivo faltara.</summary>
        public static DifficultyConfig CreateDefault()
        {
            DifficultyTier T(string id, string name, CefrLevel cefr, int min, int max, int distr, float speed, int count, float par, params CefrLevel[] allowed) =>
                new() { id = id, nameEs = name, cefr = cefr, minLength = min, maxLength = max, distractors = distr, speed = speed,
                        sentencesPerStage = count, parSecondsPerSentence = par, allowed = allowed.ToList() };
            return new DifficultyConfig
            {
                tiers = new List<DifficultyTier>
                {
                    T("A1.1", "A1 · Inicial", CefrLevel.A1, 2, 4, 1, 0.85f, 3, 35f, CefrLevel.A1),
                    T("A1.2", "A1 · Básico", CefrLevel.A1, 3, 5, 2, 1.0f, 3, 32f, CefrLevel.A1),
                    T("A1.3", "A1 · Avanzado", CefrLevel.A1, 4, 6, 3, 1.1f, 4, 30f, CefrLevel.A1),
                    T("A2.1", "A2 · Inicial", CefrLevel.A2, 3, 5, 2, 1.1f, 4, 30f, CefrLevel.A1, CefrLevel.A2),
                    T("A2.2", "A2 · Intermedio", CefrLevel.A2, 4, 6, 3, 1.2f, 4, 28f, CefrLevel.A1, CefrLevel.A2),
                    T("A2.3", "A2 · Avanzado", CefrLevel.A2, 5, 6, 4, 1.3f, 5, 26f, CefrLevel.A1, CefrLevel.A2),
                }
            };
        }
    }
}
