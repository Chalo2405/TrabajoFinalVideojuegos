// ============================================================================
// RF3 - Patrones gramaticales definidos como DATOS.
//
// Un patrón es una secuencia de "slots". Cada slot tiene las categorías
// permitidas y si es opcional. Los patrones se escriben con una notación
// de texto muy simple y se expanden a "variantes" (secuencias planas):
//
//   "SUBJ Be Determiner Adjective? Noun"
//     - Token con '?' al final  -> slot opcional
//     - "Pronoun|Noun"          -> un slot que acepta varias categorías
//     - Token en MAYÚSCULAS     -> macro (p. ej. SUBJ = Pronoun | [Determiner] Noun)
//
// Así no hay ni un solo 'if' anidado por patrón: añadir uno nuevo es añadir
// una línea en GrammarPatternLibrary (o en un JSON en el futuro).
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using WordRunner.Core;

namespace WordRunner.Words.Analysis
{
    /// <summary>Una casilla del patrón: qué categorías acepta y si puede omitirse.</summary>
    public sealed class GrammarSlot
    {
        public const string SubjectRole = "Subject";

        public readonly PartOfSpeech[] Allowed;
        public readonly bool Optional;
        /// <summary>Rol sintáctico (Subject para slots que vienen de la macro SUBJ, si no la categoría).</summary>
        public readonly string Role;
        /// <summary>True si es el núcleo de su grupo (p. ej. el Noun/Pronoun del sujeto).</summary>
        public readonly bool IsGroupHead;

        public GrammarSlot(PartOfSpeech[] allowed, bool optional, string role, bool isGroupHead)
        {
            Allowed = allowed;
            Optional = optional;
            Role = role;
            IsGroupHead = isGroupHead;
        }

        /// <summary>Categoría principal (la primera permitida): se usa en pistas y en 'expected'.</summary>
        public PartOfSpeech Primary => Allowed[0];

        public bool Accepts(PartOfSpeech pos) => Array.IndexOf(Allowed, pos) >= 0;

        public bool IsSubjectHead => Role == SubjectRole && IsGroupHead;

        public override string ToString() =>
            string.Join("|", Allowed) + (Optional ? "?" : "") + (Role == SubjectRole ? "(S)" : "");
    }

    /// <summary>Patrón gramatical con una o más variantes planas de slots.</summary>
    public sealed class GrammarPattern
    {
        public string Id { get; }
        public string Notation { get; }
        public string DescriptionEs { get; }
        public IReadOnlyList<IReadOnlyList<GrammarSlot>> Variants { get; }

        private GrammarPattern(string id, string notation, string descriptionEs, List<IReadOnlyList<GrammarSlot>> variants)
        {
            Id = id;
            Notation = notation;
            DescriptionEs = descriptionEs;
            Variants = variants;
        }

        /// <summary>
        /// Interpreta la notación y expande las macros a variantes.
        /// macros: nombre -> alternativas (cada alternativa es otra notación sin macros).
        /// </summary>
        public static GrammarPattern Parse(string id, string notation, IReadOnlyDictionary<string, string[]> macros, string descriptionEs = "")
        {
            if (string.IsNullOrWhiteSpace(notation)) throw new ArgumentException($"Patrón {id} vacío");

            // Cada token produce una lista de alternativas (cada alternativa = lista de slots).
            var tokenAlternatives = new List<List<List<GrammarSlot>>>();
            foreach (var token in notation.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (macros != null && macros.TryGetValue(token.TrimEnd('?'), out var alternatives))
                {
                    var alts = new List<List<GrammarSlot>>();
                    foreach (var alt in alternatives)
                    {
                        var slots = ParseFlat(alt, role: token.TrimEnd('?')).ToList();
                        alts.Add(slots);
                    }
                    tokenAlternatives.Add(alts);
                }
                else
                {
                    tokenAlternatives.Add(new List<List<GrammarSlot>> { new() { ParseSlot(token, null) } });
                }
            }

            // Producto cartesiano de alternativas -> variantes planas.
            var variants = new List<List<GrammarSlot>> { new() };
            foreach (var alts in tokenAlternatives)
            {
                var next = new List<List<GrammarSlot>>();
                foreach (var prefix in variants)
                    foreach (var alt in alts)
                        next.Add(prefix.Concat(alt).ToList());
                variants = next;
            }

            return new GrammarPattern(id, notation, descriptionEs,
                variants.Select(v => (IReadOnlyList<GrammarSlot>)v.AsReadOnly()).ToList());
        }

        // Notación sin macros: "Determiner? Noun". El último slot no opcional es el núcleo.
        private static IEnumerable<GrammarSlot> ParseFlat(string flat, string role)
        {
            var tokens = flat.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int headIndex = Array.FindLastIndex(tokens, t => !t.EndsWith("?"));
            for (int i = 0; i < tokens.Length; i++)
                yield return ParseSlot(tokens[i], role, i == headIndex);
        }

        private static GrammarSlot ParseSlot(string token, string role, bool isHead = true)
        {
            bool optional = token.EndsWith("?");
            string body = optional ? token.Substring(0, token.Length - 1) : token;
            var allowed = body.Split('|').Select(p =>
            {
                if (!Enum.TryParse(p, out PartOfSpeech pos))
                    throw new FormatException($"Categoría desconocida '{p}' en el token '{token}'");
                return pos;
            }).ToArray();
            string slotRole = role == "SUBJ" ? GrammarSlot.SubjectRole : (role ?? allowed[0].ToString());
            return new GrammarSlot(allowed, optional, slotRole, isHead);
        }

        public override string ToString() => $"{Id}: {Notation}";
    }
}
