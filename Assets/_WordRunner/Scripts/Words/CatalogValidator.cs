// ============================================================================
// RF4 - Validación del catálogo (words.json y sentences.json).
// Lógica pura (sin UnityEngine) para poder usarla desde la ventana del Editor
// (WordRunner > Validar catálogo) y desde las pruebas EditMode.
//
// Errores (rompen el juego):
//   - ids duplicados
//   - wordIds / distractorIds que no existen
//   - patternId desconocido o secuencia de categorías que no cumple el patrón
//   - oraciones que el analizador no acepta con sus propias palabras
// Avisos (calidad del contenido):
//   - distractores fuera de 2-4, sin traducción, palabras de nivel mayor, etc.
// Además calcula un resumen (cantidad por nivel, tema, patrón y categoría).
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using WordRunner.Core;
using WordRunner.Words.Analysis;

namespace WordRunner.Words
{
    public enum IssueSeverity { Error, Warning }

    public sealed class CatalogIssue
    {
        public IssueSeverity Severity;
        public string Message;
        public override string ToString() => $"[{(Severity == IssueSeverity.Error ? "ERROR" : "AVISO")}] {Message}";
    }

    /// <summary>Resultado de validar el catálogo: problemas encontrados y estadísticas.</summary>
    public sealed class CatalogReport
    {
        public readonly List<CatalogIssue> Issues = new();
        public int WordCount, SentenceCount;

        public readonly SortedDictionary<string, int> WordsByLevel = new();
        public readonly SortedDictionary<string, int> WordsByTopic = new();
        public readonly SortedDictionary<string, int> WordsByPos = new();
        public readonly SortedDictionary<string, int> SentencesByLevel = new();
        public readonly SortedDictionary<string, int> SentencesByTopic = new();
        public readonly SortedDictionary<string, int> SentencesByPattern = new();

        public int ErrorCount => Issues.Count(i => i.Severity == IssueSeverity.Error);
        public int WarningCount => Issues.Count(i => i.Severity == IssueSeverity.Warning);
        public bool HasErrors => ErrorCount > 0;

        public void Error(string message) => Issues.Add(new CatalogIssue { Severity = IssueSeverity.Error, Message = message });
        public void Warning(string message) => Issues.Add(new CatalogIssue { Severity = IssueSeverity.Warning, Message = message });

        /// <summary>Resumen de estadísticas en texto plano (para la consola y la ventana).</summary>
        public string SummaryText()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Palabras: {WordCount}   Oraciones: {SentenceCount}");
            sb.AppendLine("Palabras por nivel:     " + Format(WordsByLevel));
            sb.AppendLine("Palabras por categoría: " + Format(WordsByPos));
            sb.AppendLine("Palabras por tema:      " + Format(WordsByTopic));
            sb.AppendLine("Oraciones por nivel:    " + Format(SentencesByLevel));
            sb.AppendLine("Oraciones por patrón:   " + Format(SentencesByPattern));
            sb.AppendLine("Oraciones por tema:     " + Format(SentencesByTopic));
            sb.Append($"Errores: {ErrorCount}   Avisos: {WarningCount}");
            return sb.ToString();
        }

        public string FullText()
        {
            var sb = new StringBuilder(SummaryText());
            foreach (var i in Issues) sb.AppendLine().Append(i);
            return sb.ToString();
        }

        private static string Format(IDictionary<string, int> d) =>
            d.Count == 0 ? "(vacío)" : string.Join(", ", d.Select(kv => $"{kv.Key}={kv.Value}"));
    }

    public static class CatalogValidator
    {
        // RF4: catálogo de al menos 250 palabras y 100 oraciones objetivo.
        public const int MinWords = 250;
        public const int MinSentences = 100;
        public const int MinDistractors = 2;
        public const int MaxDistractors = 4;

        /// <summary>Temas que el catálogo debe cubrir.</summary>
        public static readonly string[] RequiredTopics =
            { "people", "family", "food", "animals", "home", "school", "colors", "weather", "daily_routine", "places" };

        [Serializable] private class WordsFile { public List<WordEntry> words = new(); }
        [Serializable] private class SentencesFile { public List<SentenceEntry> sentences = new(); }

        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            Converters = { new StringEnumConverter() },
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore
        };

        /// <summary>Valida el texto de ambos JSON (detecta también errores de formato).</summary>
        public static CatalogReport ValidateJson(string wordsJson, string sentencesJson, bool runAnalyzer = true)
        {
            var report = new CatalogReport();
            WordsFile wf = null; SentencesFile sf = null;
            try { wf = JsonConvert.DeserializeObject<WordsFile>(wordsJson ?? "", JsonSettings); }
            catch (Exception e) { report.Error($"words.json no se puede leer: {e.Message}"); }
            try { sf = JsonConvert.DeserializeObject<SentencesFile>(sentencesJson ?? "", JsonSettings); }
            catch (Exception e) { report.Error($"sentences.json no se puede leer: {e.Message}"); }
            if (wf == null || sf == null) return report;
            Fill(report, wf.words, sf.sentences, runAnalyzer);
            return report;
        }

        /// <summary>Valida listas ya cargadas (útil en pruebas con catálogos pequeños).</summary>
        public static CatalogReport Validate(IEnumerable<WordEntry> words, IEnumerable<SentenceEntry> sentences, bool runAnalyzer = true)
        {
            var report = new CatalogReport();
            Fill(report, words?.ToList() ?? new List<WordEntry>(), sentences?.ToList() ?? new List<SentenceEntry>(), runAnalyzer);
            return report;
        }

        // ------------------------------------------------------------------
        private static void Fill(CatalogReport report, List<WordEntry> words, List<SentenceEntry> sentences, bool runAnalyzer)
        {
            words ??= new List<WordEntry>();
            sentences ??= new List<SentenceEntry>();
            report.WordCount = words.Count;
            report.SentenceCount = sentences.Count;

            var byId = CheckWords(report, words);
            CheckSentences(report, sentences, byId, runAnalyzer);
            CheckCoverage(report, words, sentences);
        }

        private static Dictionary<string, WordEntry> CheckWords(CatalogReport report, List<WordEntry> words)
        {
            var byId = new Dictionary<string, WordEntry>(StringComparer.Ordinal);
            var textPos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < words.Count; i++)
            {
                var w = words[i];
                if (w == null) { report.Error($"words[{i}] es nulo"); continue; }
                if (string.IsNullOrWhiteSpace(w.id)) { report.Error($"words[{i}] no tiene id"); continue; }

                if (byId.ContainsKey(w.id)) report.Error($"Palabra con id duplicado: {w.id}");
                else byId.Add(w.id, w);

                if (string.IsNullOrWhiteSpace(w.text)) report.Error($"{w.id}: sin texto");
                if (string.IsNullOrWhiteSpace(w.topic)) report.Warning($"{w.id}: sin tema");
                if (w.frequency < 1 || w.frequency > 5) report.Warning($"{w.id}: frecuencia {w.frequency} fuera de 1-5");
                if (!string.IsNullOrWhiteSpace(w.text) && !textPos.Add($"{w.text}|{w.pos}"))
                    report.Warning($"{w.id}: el texto '{w.text}' ({w.pos}) ya existe con otro id");

                Increment(report.WordsByLevel, w.level.ToString());
                Increment(report.WordsByPos, w.pos.ToString());
                Increment(report.WordsByTopic, string.IsNullOrWhiteSpace(w.topic) ? "(sin tema)" : w.topic);
            }
            return byId;
        }

        private static void CheckSentences(CatalogReport report, List<SentenceEntry> sentences,
                                           Dictionary<string, WordEntry> byId, bool runAnalyzer)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var library = GrammarPatternLibrary.Default;
            var repository = new MemoryRepository(byId.Values.ToList());
            var analyzer = new SentenceAnalyzer(repository, library);

            for (int i = 0; i < sentences.Count; i++)
            {
                var s = sentences[i];
                if (s == null) { report.Error($"sentences[{i}] es nulo"); continue; }
                if (string.IsNullOrWhiteSpace(s.id)) { report.Error($"sentences[{i}] no tiene id"); continue; }
                if (!seen.Add(s.id)) report.Error($"Oración con id duplicado: {s.id}");

                Increment(report.SentencesByLevel, s.level.ToString());
                Increment(report.SentencesByTopic, string.IsNullOrWhiteSpace(s.topic) ? "(sin tema)" : s.topic);
                Increment(report.SentencesByPattern, string.IsNullOrWhiteSpace(s.patternId) ? "(sin patrón)" : s.patternId);

                bool structural = true; // false si hay un error que impide comprobar el resto
                var ids = s.wordIds ?? Array.Empty<string>();
                var distractors = s.distractorIds ?? Array.Empty<string>();

                if (ids.Length == 0) { report.Error($"{s.id}: no tiene wordIds"); structural = false; }
                var resolved = new List<WordEntry>();
                foreach (var id in ids)
                {
                    if (byId.TryGetValue(id ?? "", out var w)) resolved.Add(w);
                    else { report.Error($"{s.id}: wordId '{id}' no existe en words.json"); structural = false; }
                }
                foreach (var id in distractors)
                    if (!byId.ContainsKey(id ?? "")) report.Error($"{s.id}: distractorId '{id}' no existe en words.json");

                if (distractors.Length < MinDistractors || distractors.Length > MaxDistractors)
                    report.Warning($"{s.id}: tiene {distractors.Length} distractores (lo esperado es {MinDistractors}-{MaxDistractors})");
                if (distractors.Distinct().Count() != distractors.Length) report.Warning($"{s.id}: distractores repetidos");
                if (distractors.Any(d => ids.Contains(d))) report.Warning($"{s.id}: un distractor también es palabra de la oración");
                if (string.IsNullOrWhiteSpace(s.translationEs)) report.Warning($"{s.id}: sin translationEs");
                if (resolved.Any(w => w.level > s.level)) report.Warning($"{s.id}: usa palabras de un nivel mayor que la oración ({s.level})");

                // Patrón: debe existir y la secuencia de categorías debe cumplirlo.
                var pattern = library.Get(s.patternId);
                if (pattern == null)
                {
                    report.Error($"{s.id}: patternId '{s.patternId}' desconocido (válidos: {string.Join(", ", library.All.Select(p => p.Id))})");
                    continue;
                }
                if (!structural) continue;

                var sequence = resolved.Select(w => w.pos).ToList();
                if (PatternAligner.FindExactVariant(sequence, pattern) < 0)
                {
                    report.Error($"{s.id}: la secuencia [{string.Join(" ", sequence)}] no cumple {pattern.Id} ({pattern.Notation})");
                    continue;
                }

                // Por último, que el analizador la acepte (concordancia a/an, am/is/are, -s).
                if (runAnalyzer)
                {
                    var result = analyzer.Analyze(new List<WordEntry>(resolved), s);
                    if (!result.isCorrect)
                        report.Error($"{s.id}: el analizador no acepta la oración con sus propias palabras: " +
                                     string.Join(" | ", result.errors.Select(e => e.hintEs)));
                }
            }
        }

        private static void CheckCoverage(CatalogReport report, List<WordEntry> words, List<SentenceEntry> sentences)
        {
            if (words.Count < MinWords) report.Warning($"Hay {words.Count} palabras; el mínimo del avance es {MinWords}");
            if (sentences.Count < MinSentences) report.Warning($"Hay {sentences.Count} oraciones; el mínimo del avance es {MinSentences}");

            foreach (PartOfSpeech pos in Enum.GetValues(typeof(PartOfSpeech)))
                if (words.All(w => w == null || w.pos != pos)) report.Warning($"Ninguna palabra de categoría {pos}");

            foreach (var topic in RequiredTopics)
            {
                if (!words.Any(w => w != null && string.Equals(w.topic, topic, StringComparison.OrdinalIgnoreCase)))
                    report.Warning($"Ninguna palabra del tema '{topic}'");
                if (!sentences.Any(s => s != null && string.Equals(s.topic, topic, StringComparison.OrdinalIgnoreCase)))
                    report.Warning($"Ninguna oración del tema '{topic}'");
            }

            foreach (var p in GrammarPatternLibrary.Default.All)
                if (!sentences.Any(s => s != null && s.patternId == p.Id)) report.Warning($"Ninguna oración del patrón {p.Id}");
        }

        private static void Increment(IDictionary<string, int> d, string key) =>
            d[key] = d.TryGetValue(key, out var n) ? n + 1 : 1;

        /// <summary>Repositorio mínimo en memoria para que el analizador resuelva palabras por id.</summary>
        private sealed class MemoryRepository : IWordRepository
        {
            private readonly List<WordEntry> _words;
            private readonly Dictionary<string, WordEntry> _byId;

            public MemoryRepository(List<WordEntry> words)
            {
                _words = words;
                _byId = words.ToDictionary(w => w.id, StringComparer.Ordinal);
            }

            public IReadOnlyList<WordEntry> AllWords => _words;
            public IReadOnlyList<SentenceEntry> AllSentences => Array.Empty<SentenceEntry>();
            public WordEntry GetWord(string id) => id != null && _byId.TryGetValue(id, out var w) ? w : null;
            public bool TryGetWord(string id, out WordEntry word) => _byId.TryGetValue(id ?? "", out word);
            public SentenceEntry GetSentence(string id) => null;
            public IEnumerable<WordEntry> GetWordsByLevel(CefrLevel level) => _words.Where(w => w.level == level);
            public IEnumerable<WordEntry> GetWordsByTopic(string topic) => _words.Where(w => w.topic == topic);
            public IEnumerable<SentenceEntry> GetSentencesByLevel(CefrLevel level) => Enumerable.Empty<SentenceEntry>();
            public IEnumerable<SentenceEntry> GetSentencesByTopic(string topic) => Enumerable.Empty<SentenceEntry>();
        }
    }
}
