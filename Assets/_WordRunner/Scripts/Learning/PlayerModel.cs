// ============================================================================
// RF5 - Modelo de dominio del jugador (clase pura de C#).
//
// Estima cuánto domina el jugador:
//   - cada PALABRA del catálogo (¿la usa bien?)
//   - cada PATRÓN de oración (S_BE_ADJ, S_V_O...)
//   - dos SUB-DESTREZAS (RF12): vocabulario (elegir las palabras correctas) y
//     orden de palabras (colocarlas en su sitio)
// Cada valor es una media móvil de aciertos (0..1): los intentos recientes pesan más,
// así el modelo sigue al jugador cuando mejora o cuando olvida.
//
// El ContentSelector usa estas estimaciones para elegir la siguiente oración:
// reforzar lo débil e introducir lo nuevo.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using WordRunner.Core;
using WordRunner.Words;

namespace WordRunner.Learning
{
    public class PlayerModel
    {
        public const float Alpha = 0.3f;          // velocidad de aprendizaje del modelo (palabras y patrones)
        public const float SkillAlpha = 0.15f;    // las sub-destrezas cambian más despacio
        public const float MasteredThreshold = 0.7f;
        public const float WeakThreshold = 0.55f;

        private readonly LearningSaveData _data;
        private readonly IWordRepository _words;

        public LearningSaveData Data => _data;
        public MasteryStat Vocabulary => _data.vocabulary;
        public MasteryStat WordOrder => _data.wordOrder;

        public PlayerModel(LearningSaveData data, IWordRepository words)
        {
            _data = (data ?? new LearningSaveData()).Sanitize();
            _words = words;
        }

        // ------------------------------------------------------------------
        // Consultas
        // ------------------------------------------------------------------
        public float WordMastery(string wordId) => wordId != null && _data.words.TryGetValue(wordId, out var m) ? m.value : 0f;
        public int WordSeen(string wordId) => wordId != null && _data.words.TryGetValue(wordId, out var m) ? m.seen : 0;
        public float PatternMastery(string patternId) => patternId != null && _data.patterns.TryGetValue(patternId, out var m) ? m.value : 0f;
        public int PatternSeen(string patternId) => patternId != null && _data.patterns.TryGetValue(patternId, out var m) ? m.seen : 0;
        public bool HasSeenSentence(string sentenceId) => sentenceId != null && _data.seenSentences.ContainsKey(sentenceId);

        public int WordsMastered => _data.words.Count(kv => kv.Value.seen >= 2 && kv.Value.value >= MasteredThreshold);

        /// <summary>
        /// Debilidad de una oración (0 = nada que reforzar). Suma lo poco dominado de su patrón y de
        /// las palabras que el jugador YA vio pero no domina (lo nunca visto es "nuevo", no "débil").
        /// </summary>
        public float Weakness(SentenceEntry s)
        {
            if (s == null) return 0f;
            float w = 0f;
            if (PatternSeen(s.patternId) >= 2 && PatternMastery(s.patternId) < WeakThreshold) w += WeakThreshold - PatternMastery(s.patternId);
            foreach (var id in s.wordIds)
                if (WordSeen(id) >= 1 && WordMastery(id) < WeakThreshold) w += (WeakThreshold - WordMastery(id)) * 0.5f;
            return w;
        }

        /// <summary>Palabras ya vistas con menos dominio (para "Para reforzar" del perfil).</summary>
        public List<(string id, float mastery)> WeakestWords(int count) =>
            _data.words.Where(kv => kv.Value.seen > 0)
                       .OrderBy(kv => kv.Value.value).ThenByDescending(kv => kv.Value.seen)
                       .Take(count).Select(kv => (kv.Key, kv.Value.value)).ToList();

        /// <summary>
        /// Dominio estimado de un nivel MCER (RF12): media del dominio de las palabras de ese nivel que
        /// aparecen en las oraciones del catálogo. Lo no visto cuenta como 0, así el valor también
        /// refleja cuánto del nivel se ha cubierto.
        /// </summary>
        public float CefrMastery(CefrLevel level, IEnumerable<SentenceEntry> sentences)
        {
            if (_words == null || sentences == null) return 0f;
            var ids = new HashSet<string>();
            foreach (var s in sentences)
                foreach (var id in s.wordIds)
                    if (_words.TryGetWord(id, out var w) && w.level == level) ids.Add(id);
            if (ids.Count == 0) return 0f;
            return ids.Sum(WordMastery) / ids.Count;
        }

        // ------------------------------------------------------------------
        // Actualización tras cada oración enviada
        // ------------------------------------------------------------------
        public void Record(SentenceAnalysisResult result)
        {
            if (result?.target == null) return;
            var target = result.target;

            // Patrón de la oración.
            Stat(_data.patterns, target.patternId).Record(result.isCorrect ? 1f : 0f, Alpha);

            // Sub-destrezas (RF12).
            bool orderError = result.errors.Any(e => e.type == SentenceErrorType.WrongOrder);
            bool vocabError = result.errors.Any(e => e.type == SentenceErrorType.MissingWord || e.type == SentenceErrorType.ExtraWord);
            _data.vocabulary.Record(vocabError ? 0f : 1f, SkillAlpha);
            // El orden solo se puede juzgar si al menos hay palabras de la oración.
            if (result.submitted != null && result.submitted.Count >= 2) _data.wordOrder.Record(orderError ? 0f : 1f, SkillAlpha);

            // Palabras.
            if (result.isCorrect)
            {
                foreach (var id in target.wordIds.Distinct()) Stat(_data.words, id).Record(1f, Alpha);
            }
            else
            {
                var submittedIds = new HashSet<string>(result.submitted?.Select(w => w.id) ?? Enumerable.Empty<string>());
                var blamed = new HashSet<string>();
                // Palabras de la oración que no llegó a usar (o usó otra en su lugar).
                foreach (var id in target.wordIds) if (!submittedIds.Contains(id)) blamed.Add(id);
                // Palabras implicadas en un error de orden o que sobraban.
                foreach (var e in result.errors)
                {
                    if (string.IsNullOrEmpty(e.wordText) || e.type == SentenceErrorType.MissingWord) continue;
                    var w = result.submitted?.FirstOrDefault(x => x.text == e.wordText);
                    if (w != null) blamed.Add(w.id);
                }
                foreach (var id in blamed) Stat(_data.words, id).Record(0f, Alpha);
            }
        }

        /// <summary>Anota que la oración salió en pantalla (para no repetirla).</summary>
        public void MarkShown(SentenceEntry s, int recentCapacity)
        {
            if (s == null) return;
            _data.seenSentences[s.id] = _data.seenSentences.TryGetValue(s.id, out int n) ? n + 1 : 1;
            _data.recentSentences.Remove(s.id);
            _data.recentSentences.Add(s.id);
            while (_data.recentSentences.Count > recentCapacity) _data.recentSentences.RemoveAt(0);
        }

        private static MasteryStat Stat(Dictionary<string, MasteryStat> map, string key)
        {
            key ??= "?";
            if (!map.TryGetValue(key, out var m)) map[key] = m = new MasteryStat();
            return m;
        }
    }
}
