// ============================================================================
// RF11 - Logros e insignias con CONDICIONES COMPUESTAS (Resources/Learning/achievements.json).
//
// Una condición es un árbol:
//   { "stat": "stagesCompleted", "min": 1 }            comparación con una estadística
//   { "all": [ ...condiciones... ] }                    se cumplen todas (Y)
//   { "any": [ ...condiciones... ] }                    se cumple alguna (O)
//   { "streak": { "scope": "stage", "count": 3,         N eventos SEGUIDOS que cumplan "where"
//                 "where": { ... } } }
//
// Ejemplo del enunciado: "tres niveles seguidos sin error por debajo de cierto tiempo"
//   streak(stage, 3, all(stage.mistakes <= 0, stage.secondsPerSentence <= 25))
//
// Estadísticas disponibles:
//   de por vida : stagesCompleted, sentencesCorrect, highestTier, tier, wordsMastered,
//                 vocabSkill, orderSkill, comebacks, coins, sentencesHeard, bestFirstTryStreak
//   del nivel   : stage.mistakes, stage.time, stage.secondsPerSentence, stage.tier, stage.stars
//   de oración  : sentence.firstTry, sentence.seconds, sentence.length, sentence.tier
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace WordRunner.Learning
{
    [Serializable]
    public class AchievementCondition
    {
        public List<AchievementCondition> all;
        public List<AchievementCondition> any;
        public string stat;
        public float? min;
        public float? max;
        public StreakCondition streak;
    }

    [Serializable]
    public class StreakCondition
    {
        public string scope = "stage";   // "stage" (nivel completado) o "sentence" (oración correcta)
        public int count = 1;
        public AchievementCondition where;
    }

    [Serializable]
    public class AchievementDefinition
    {
        public string id, title, description, icon;
        public AchievementCondition condition;
    }

    /// <summary>Fuente de valores para evaluar condiciones.</summary>
    public interface IStatSource
    {
        /// <summary>Valor de la estadística; NaN si no existe en este contexto.</summary>
        float Get(string stat);
    }

    /// <summary>Estadísticas sueltas (las de un evento concreto: un nivel o una oración).</summary>
    public class StatBag : IStatSource
    {
        private readonly Dictionary<string, float> _values = new(StringComparer.Ordinal);
        private readonly IStatSource _fallback;
        public StatBag(IStatSource fallback = null) { _fallback = fallback; }
        public StatBag Set(string key, float value) { _values[key] = value; return this; }
        public float Get(string stat) => _values.TryGetValue(stat, out var v) ? v : _fallback?.Get(stat) ?? float.NaN;
    }

    public class AchievementCatalog
    {
        public const string ResourcePath = "Learning/achievements";
        public List<AchievementDefinition> achievements = new();

        private static AchievementCatalog _default;
        public static AchievementCatalog Default => _default ??= Load();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _default = null;

        public static AchievementCatalog Load()
        {
            var text = Resources.Load<TextAsset>(ResourcePath);
            if (text == null) { Debug.LogWarning($"[Logros] Falta Resources/{ResourcePath}.json"); return new AchievementCatalog(); }
            try { return FromJson(text.text); }
            catch (Exception e) { Debug.LogError($"[Logros] achievements.json no es válido: {e.Message}"); return new AchievementCatalog(); }
        }

        public static AchievementCatalog FromJson(string json)
        {
            var c = JsonConvert.DeserializeObject<AchievementCatalog>(json) ?? new AchievementCatalog();
            c.achievements = (c.achievements ?? new List<AchievementDefinition>()).Where(a => a != null && !string.IsNullOrEmpty(a.id)).ToList();
            return c;
        }

        public AchievementDefinition Get(string id) => achievements.FirstOrDefault(a => a.id == id);
    }

    /// <summary>Evalúa las condiciones, actualiza las rachas y desbloquea logros.</summary>
    public class AchievementTracker
    {
        private readonly AchievementCatalog _catalog;
        private readonly LearningSaveData _data;

        public AchievementTracker(AchievementCatalog catalog, LearningSaveData data)
        {
            _catalog = catalog ?? new AchievementCatalog();
            _data = (data ?? new LearningSaveData()).Sanitize();
        }

        public bool IsUnlocked(string id) => _data.achievements.Contains(id);

        /// <summary>
        /// Procesa un evento ("stage", "sentence" o null = solo estadísticas) y devuelve los logros
        /// recién desbloqueados. 'eventStats' trae los valores del evento (stage.*, sentence.*).
        /// </summary>
        public List<AchievementDefinition> Process(string scope, IStatSource eventStats)
        {
            var unlocked = new List<AchievementDefinition>();
            foreach (var def in _catalog.achievements)
            {
                if (def.condition == null) continue;
                int index = 0;
                // Las rachas solo se siguen contando mientras el logro no esté conseguido.
                if (!IsUnlocked(def.id)) UpdateStreaks(def, def.condition, scope, eventStats, ref index);
                if (IsUnlocked(def.id)) continue;
                index = 0;
                if (Evaluate(def, def.condition, eventStats, ref index))
                {
                    _data.achievements.Add(def.id);
                    unlocked.Add(def);
                }
            }
            return unlocked;
        }

        /// <summary>Progreso para la pantalla de logros: (actual, objetivo) de la primera racha o estadística con mínimo.</summary>
        public (float current, float target) Progress(AchievementDefinition def, IStatSource stats)
        {
            if (def?.condition == null) return (0, 1);
            if (IsUnlocked(def.id)) return (1, 1);
            int index = 0;
            return FirstProgress(def, def.condition, stats, ref index) ?? (0, 1);
        }

        // ------------------------------------------------------------------
        private void UpdateStreaks(AchievementDefinition def, AchievementCondition c, string scope, IStatSource stats, ref int index)
        {
            if (c.streak != null)
            {
                string key = $"{def.id}#{index}";
                index++;
                if (scope != null && string.Equals(c.streak.scope, scope, StringComparison.OrdinalIgnoreCase))
                {
                    int dummy = 0;
                    bool ok = c.streak.where == null || Evaluate(def, c.streak.where, stats, ref dummy);
                    _data.achievementProgress[key] = ok ? Counter(key) + 1 : 0;
                }
                return;
            }
            if (c.all != null) foreach (var child in c.all) UpdateStreaks(def, child, scope, stats, ref index);
            if (c.any != null) foreach (var child in c.any) UpdateStreaks(def, child, scope, stats, ref index);
        }

        private bool Evaluate(AchievementDefinition def, AchievementCondition c, IStatSource stats, ref int index)
        {
            if (c.streak != null)
            {
                string key = $"{def.id}#{index}";
                index++;
                return Counter(key) >= Math.Max(1, c.streak.count);
            }
            if (c.all != null)
            {
                bool ok = true;
                foreach (var child in c.all) ok &= Evaluate(def, child, stats, ref index); // sin cortocircuito: índices estables
                return ok;
            }
            if (c.any != null)
            {
                bool ok = false;
                foreach (var child in c.any) ok |= Evaluate(def, child, stats, ref index);
                return ok;
            }
            if (string.IsNullOrEmpty(c.stat)) return false;
            float v = stats?.Get(c.stat) ?? float.NaN;
            if (float.IsNaN(v)) return false;
            if (c.min.HasValue && v < c.min.Value - 1e-4f) return false;
            if (c.max.HasValue && v > c.max.Value + 1e-4f) return false;
            return true;
        }

        private (float, float)? FirstProgress(AchievementDefinition def, AchievementCondition c, IStatSource stats, ref int index)
        {
            if (c.streak != null)
            {
                string key = $"{def.id}#{index}";
                index++;
                return (Counter(key), Math.Max(1, c.streak.count));
            }
            foreach (var child in (c.all ?? new List<AchievementCondition>()).Concat(c.any ?? new List<AchievementCondition>()))
            {
                var p = FirstProgress(def, child, stats, ref index);
                if (p.HasValue) return p;
            }
            if (!string.IsNullOrEmpty(c.stat) && c.min.HasValue && !c.stat.Contains("."))
            {
                float v = stats?.Get(c.stat) ?? 0f;
                return (float.IsNaN(v) ? 0f : Mathf.Min(v, c.min.Value), c.min.Value);
            }
            return null;
        }

        private int Counter(string key) => _data.achievementProgress.TryGetValue(key, out int n) ? n : 0;
    }
}
