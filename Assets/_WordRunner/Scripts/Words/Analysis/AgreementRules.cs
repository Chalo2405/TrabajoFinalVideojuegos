// ============================================================================
// Reglas opcionales de concordancia (se aplican solo si la estructura es correcta):
//   1) a / an según el sonido inicial de la palabra siguiente
//   2) I am / you-we-they are / he-she-it is (y sustantivos singular/plural)
//   3) Tercera persona del singular con -s en presente simple
//
// NOTA PARA EL EQUIPO: el contrato solo tiene WrongOrder, MissingWord y ExtraWord.
// Un error de concordancia se reporta como ExtraWord sobre la palabra mal
// conjugada ("esta forma sobra; va otra"), con la pista explicando la forma
// correcta. Si en el futuro se añade SentenceErrorType.Agreement, solo hay
// que cambiar la constante ErrorType.
// ============================================================================
using System;
using System.Collections.Generic;
using WordRunner.Core;

namespace WordRunner.Words.Analysis
{
    public static class AgreementRules
    {
        public const SentenceErrorType ErrorType = SentenceErrorType.ExtraWord;

        private static readonly HashSet<string> IrregularPlurals = new(StringComparer.OrdinalIgnoreCase)
            { "people", "children", "men", "women", "feet", "teeth", "mice" };

        // Palabras que empiezan por vocal pero suenan a consonante (a university) y viceversa (an hour).
        private static readonly string[] ConsonantSoundPrefixes = { "uni", "use", "usu", "eu", "one", "once" };
        private static readonly string[] VowelSoundPrefixes = { "hour", "honest", "honor", "honour", "heir" };

        /// <summary>Revisa todas las reglas y devuelve los errores encontrados.</summary>
        public static List<SentenceError> Check(IReadOnlyList<WordEntry> words)
        {
            var errors = new List<SentenceError>();
            if (words == null || words.Count == 0) return errors;
            CheckArticles(words, errors);
            CheckSubjectVerb(words, errors);
            return errors;
        }

        // ---------------- a / an ----------------
        private static void CheckArticles(IReadOnlyList<WordEntry> words, List<SentenceError> errors)
        {
            for (int i = 0; i < words.Count - 1; i++)
            {
                string det = words[i].text?.ToLowerInvariant();
                if (det != "a" && det != "an") continue;
                string next = words[i + 1].text ?? "";
                string correct = StartsWithVowelSound(next) ? "an" : "a";
                if (det != correct)
                    errors.Add(new SentenceError
                    {
                        type = ErrorType, position = i, expected = PartOfSpeech.Determiner,
                        wordText = words[i].text, hintEs = SpanishHints.Article(next, correct, words[i].text)
                    });
            }
        }

        public static bool StartsWithVowelSound(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            string w = word.ToLowerInvariant();
            foreach (var p in VowelSoundPrefixes) if (w.StartsWith(p)) return true;
            foreach (var p in ConsonantSoundPrefixes) if (w.StartsWith(p)) return false;
            return "aeiou".IndexOf(w[0]) >= 0;
        }

        // ---------------- Sujeto + verbo ----------------
        private enum Person { First, SecondOrPlural, ThirdSingular }

        private static void CheckSubjectVerb(IReadOnlyList<WordEntry> words, List<SentenceError> errors)
        {
            // Sujeto = primer pronombre o sustantivo; luego el primer Be o Verb que le siga.
            int subjectIndex = -1;
            for (int i = 0; i < words.Count; i++)
                if (words[i].pos == PartOfSpeech.Pronoun || words[i].pos == PartOfSpeech.Noun) { subjectIndex = i; break; }
            if (subjectIndex < 0) return;

            int verbIndex = -1;
            for (int i = subjectIndex + 1; i < words.Count; i++)
                if (words[i].pos == PartOfSpeech.Be || words[i].pos == PartOfSpeech.Verb) { verbIndex = i; break; }
            if (verbIndex < 0) return;

            var subject = words[subjectIndex];
            var verb = words[verbIndex];
            Person person = GetPerson(subject);
            string verbText = verb.text ?? "";

            if (verb.pos == PartOfSpeech.Be)
            {
                string correct = person switch
                {
                    Person.First => "am",
                    Person.ThirdSingular => "is",
                    _ => "are"
                };
                if (!string.Equals(verbText, correct, StringComparison.OrdinalIgnoreCase))
                    errors.Add(new SentenceError
                    {
                        type = ErrorType, position = verbIndex, expected = PartOfSpeech.Be, wordText = verbText,
                        hintEs = SpanishHints.BeAgreement(subject.text, correct, verbText)
                    });
                return;
            }

            bool hasS = HasThirdPersonS(verbText);
            if (person == Person.ThirdSingular && !hasS)
                errors.Add(new SentenceError
                {
                    type = ErrorType, position = verbIndex, expected = PartOfSpeech.Verb, wordText = verbText,
                    hintEs = SpanishHints.ThirdPersonNeedsS(subject.text, AddThirdPersonS(verbText))
                });
            else if (person != Person.ThirdSingular && hasS)
                errors.Add(new SentenceError
                {
                    type = ErrorType, position = verbIndex, expected = PartOfSpeech.Verb, wordText = verbText,
                    hintEs = SpanishHints.ThirdPersonNoS(subject.text, RemoveThirdPersonS(verbText))
                });
        }

        private static Person GetPerson(WordEntry subject)
        {
            string t = (subject.text ?? "").ToLowerInvariant();
            if (subject.pos == PartOfSpeech.Pronoun)
            {
                return t switch
                {
                    "i" => Person.First,
                    "he" or "she" or "it" => Person.ThirdSingular,
                    _ => Person.SecondOrPlural
                };
            }
            return IsPluralNoun(t) ? Person.SecondOrPlural : Person.ThirdSingular;
        }

        public static bool IsPluralNoun(string noun)
        {
            if (string.IsNullOrEmpty(noun)) return false;
            if (IrregularPlurals.Contains(noun)) return true;
            return noun.EndsWith("s", StringComparison.OrdinalIgnoreCase) && !noun.EndsWith("ss", StringComparison.OrdinalIgnoreCase);
        }

        public static bool HasThirdPersonS(string verb) =>
            !string.IsNullOrEmpty(verb) && verb.EndsWith("s", StringComparison.OrdinalIgnoreCase) &&
            !verb.EndsWith("ss", StringComparison.OrdinalIgnoreCase);

        /// <summary>run -> runs, go -> goes, fly -> flies, watch -> watches.</summary>
        public static string AddThirdPersonS(string verb)
        {
            if (string.IsNullOrEmpty(verb)) return verb;
            string v = verb.ToLowerInvariant();
            if (v.EndsWith("y") && v.Length > 1 && "aeiou".IndexOf(v[v.Length - 2]) < 0) return verb.Substring(0, verb.Length - 1) + "ies";
            if (v.EndsWith("s") || v.EndsWith("sh") || v.EndsWith("ch") || v.EndsWith("x") || v.EndsWith("o") || v.EndsWith("z")) return verb + "es";
            return verb + "s";
        }

        /// <summary>runs -> run, goes -> go, flies -> fly, watches -> watch.</summary>
        public static string RemoveThirdPersonS(string verb)
        {
            if (string.IsNullOrEmpty(verb)) return verb;
            string v = verb.ToLowerInvariant();
            if (v.EndsWith("ies") && v.Length > 3) return verb.Substring(0, verb.Length - 3) + "y";
            if (v.EndsWith("oes") || v.EndsWith("shes") || v.EndsWith("ches") || v.EndsWith("xes") || v.EndsWith("sses") || v.EndsWith("zes"))
                return verb.Substring(0, verb.Length - 2);
            return verb.Substring(0, verb.Length - 1);
        }
    }
}
