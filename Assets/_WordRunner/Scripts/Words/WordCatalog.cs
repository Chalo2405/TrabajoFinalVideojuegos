// ============================================================================
// Carga words.json y sentences.json (Resources/Catalog) con Newtonsoft JSON
// y ofrece búsquedas por id, nivel MCER y tema.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Words
{
    public class WordCatalog : IWordRepository
    {
        public const string WordsResourcePath = "Catalog/words";
        public const string SentencesResourcePath = "Catalog/sentences";

        // Formato de los archivos: {"words":[...]} y {"sentences":[...]}
        [Serializable] private class WordsFile { public List<WordEntry> words = new(); }
        [Serializable] private class SentencesFile { public List<SentenceEntry> sentences = new(); }

        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            Converters = { new StringEnumConverter() },
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore
        };

        private readonly Dictionary<string, WordEntry> _wordsById = new(StringComparer.Ordinal);
        private readonly Dictionary<string, SentenceEntry> _sentencesById = new(StringComparer.Ordinal);
        private readonly List<WordEntry> _words = new();
        private readonly List<SentenceEntry> _sentences = new();

        public IReadOnlyList<WordEntry> AllWords => _words;
        public IReadOnlyList<SentenceEntry> AllSentences => _sentences;

        // ------------------------------------------------------------------
        // Instancia compartida (se carga la primera vez desde Resources)
        // ------------------------------------------------------------------
        private static WordCatalog _default;
        public static WordCatalog Default => _default ??= LoadFromResources();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _default = null;

        /// <summary>Carga ambos archivos desde Resources/Catalog.</summary>
        public static WordCatalog LoadFromResources()
        {
            var words = Resources.Load<TextAsset>(WordsResourcePath);
            var sentences = Resources.Load<TextAsset>(SentencesResourcePath);
            if (words == null) Debug.LogError($"[WordCatalog] Falta Resources/{WordsResourcePath}.json");
            if (sentences == null) Debug.LogError($"[WordCatalog] Falta Resources/{SentencesResourcePath}.json");
            return FromJson(words != null ? words.text : "{}", sentences != null ? sentences.text : "{}");
        }

        /// <summary>Construye el catálogo a partir del texto JSON (útil en pruebas).</summary>
        public static WordCatalog FromJson(string wordsJson, string sentencesJson)
        {
            var catalog = new WordCatalog();
            var wf = JsonConvert.DeserializeObject<WordsFile>(wordsJson, JsonSettings) ?? new WordsFile();
            var sf = JsonConvert.DeserializeObject<SentencesFile>(sentencesJson, JsonSettings) ?? new SentencesFile();
            catalog.AddRange(wf.words, sf.sentences);
            return catalog;
        }

        /// <summary>Construye el catálogo a partir de objetos ya creados (pruebas).</summary>
        public static WordCatalog FromEntries(IEnumerable<WordEntry> words, IEnumerable<SentenceEntry> sentences)
        {
            var catalog = new WordCatalog();
            catalog.AddRange(words, sentences);
            return catalog;
        }

        private void AddRange(IEnumerable<WordEntry> words, IEnumerable<SentenceEntry> sentences)
        {
            foreach (var w in words ?? Enumerable.Empty<WordEntry>())
            {
                if (w == null || string.IsNullOrEmpty(w.id)) continue;
                if (_wordsById.ContainsKey(w.id)) { Debug.LogWarning($"[WordCatalog] Palabra duplicada: {w.id}"); continue; }
                _wordsById.Add(w.id, w);
                _words.Add(w);
            }
            foreach (var s in sentences ?? Enumerable.Empty<SentenceEntry>())
            {
                if (s == null || string.IsNullOrEmpty(s.id)) continue;
                if (_sentencesById.ContainsKey(s.id)) { Debug.LogWarning($"[WordCatalog] Oración duplicada: {s.id}"); continue; }
                s.wordIds ??= Array.Empty<string>();
                s.distractorIds ??= Array.Empty<string>();
                _sentencesById.Add(s.id, s);
                _sentences.Add(s);
            }
        }

        // ------------------------------------------------------------------
        // Búsquedas
        // ------------------------------------------------------------------
        public WordEntry GetWord(string id) =>
            id != null && _wordsById.TryGetValue(id, out var w) ? w : null;

        public bool TryGetWord(string id, out WordEntry word)
        {
            word = GetWord(id);
            return word != null;
        }

        public SentenceEntry GetSentence(string id) =>
            id != null && _sentencesById.TryGetValue(id, out var s) ? s : null;

        public IEnumerable<WordEntry> GetWordsByLevel(CefrLevel level) => _words.Where(w => w.level == level);

        public IEnumerable<WordEntry> GetWordsByTopic(string topic) =>
            _words.Where(w => string.Equals(w.topic, topic, StringComparison.OrdinalIgnoreCase));

        public IEnumerable<SentenceEntry> GetSentencesByLevel(CefrLevel level) => _sentences.Where(s => s.level == level);

        public IEnumerable<SentenceEntry> GetSentencesByTopic(string topic) =>
            _sentences.Where(s => string.Equals(s.topic, topic, StringComparison.OrdinalIgnoreCase));

        /// <summary>Resuelve los ids de una oración a palabras (omite ids inexistentes con aviso).</summary>
        public List<WordEntry> ResolveWords(IEnumerable<string> ids)
        {
            var list = new List<WordEntry>();
            foreach (var id in ids ?? Enumerable.Empty<string>())
            {
                var w = GetWord(id);
                if (w != null) list.Add(w);
                else Debug.LogWarning($"[WordCatalog] Id de palabra desconocido: {id}");
            }
            return list;
        }

        /// <summary>
        /// Valida referencias cruzadas (ids de oraciones que no existen como palabra).
        /// Devuelve la lista de problemas encontrados (vacía si todo está bien).
        /// </summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            foreach (var s in _sentences)
            {
                foreach (var id in s.wordIds.Concat(s.distractorIds))
                    if (!_wordsById.ContainsKey(id)) problems.Add($"{s.id}: palabra '{id}' no existe");
                if (string.IsNullOrEmpty(s.patternId)) problems.Add($"{s.id}: sin patternId");
            }
            return problems;
        }
    }
}
