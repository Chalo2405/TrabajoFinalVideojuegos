// ============================================================================
// Tabla de patrones del juego (datos). Subj = Pronoun | [Determiner] Noun
// ============================================================================
using System.Collections.Generic;
using System.Linq;

namespace WordRunner.Words.Analysis
{
    public sealed class GrammarPatternLibrary
    {
        /// <summary>Macros reutilizables por los patrones.</summary>
        public static readonly IReadOnlyDictionary<string, string[]> DefaultMacros = new Dictionary<string, string[]>
        {
            // Sujeto: un pronombre, o un sustantivo con artículo opcional.
            { "SUBJ", new[] { "Pronoun", "Determiner? Noun" } }
        };

        /// <summary>Los 6 patrones del contexto: (id, notación, descripción).</summary>
        public static readonly (string id, string notation, string descriptionEs)[] DefaultDefinitions =
        {
            ("S_BE_ADJ", "SUBJ Be Adjective",                         "Sujeto + to be + adjetivo (She is happy)"),
            ("S_BE_NP",  "SUBJ Be Determiner Adjective? Noun",        "Sujeto + to be + artículo + [adjetivo] + sustantivo (It is a big dog)"),
            ("S_BE_PP",  "SUBJ Be Preposition Determiner Noun",       "Sujeto + to be + preposición + artículo + sustantivo (The cat is on the table)"),
            ("S_V",      "SUBJ Verb Adverb?",                         "Sujeto + verbo + [adverbio] (Birds fly / He runs fast)"),
            ("S_V_O",    "SUBJ Verb Determiner? Adjective? Noun",     "Sujeto + verbo + [artículo] + [adjetivo] + sustantivo (I eat an apple)"),
            ("S_V_PP",   "SUBJ Verb Preposition Determiner Noun",     "Sujeto + verbo + preposición + artículo + sustantivo (We go to the park)"),
        };

        private readonly Dictionary<string, GrammarPattern> _byId = new();
        private readonly List<GrammarPattern> _ordered = new();

        public IReadOnlyList<GrammarPattern> All => _ordered;

        private static GrammarPatternLibrary _default;
        /// <summary>Biblioteca con los patrones por defecto (inmutable, se puede compartir).</summary>
        public static GrammarPatternLibrary Default => _default ??= new GrammarPatternLibrary(DefaultDefinitions, DefaultMacros);

        public GrammarPatternLibrary(IEnumerable<(string id, string notation, string descriptionEs)> definitions,
                                     IReadOnlyDictionary<string, string[]> macros)
        {
            foreach (var (id, notation, desc) in definitions)
            {
                var p = GrammarPattern.Parse(id, notation, macros, desc);
                _byId[id] = p;
                _ordered.Add(p);
            }
        }

        public GrammarPattern Get(string id) => id != null && _byId.TryGetValue(id, out var p) ? p : null;

        /// <summary>Patrones en orden de prueba: primero el preferido (el de la oración objetivo).</summary>
        public IEnumerable<GrammarPattern> InTryOrder(string preferredId)
        {
            var preferred = Get(preferredId);
            if (preferred != null) yield return preferred;
            foreach (var p in _ordered.Where(p => p != preferred)) yield return p;
        }
    }
}
