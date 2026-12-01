// ============================================================================
// Generador de pistas breves en español a partir de los errores detectados.
// Centralizado aquí para que el texto sea consistente (y fácil de traducir).
// ============================================================================
using WordRunner.Core;

namespace WordRunner.Words.Analysis
{
    public static class SpanishHints
    {
        // ---------- Gramática española de apoyo ----------
        private static bool IsFeminine(PartOfSpeech pos) => pos == PartOfSpeech.Preposition;
        private static string Name(PartOfSpeech pos) => WordRunnerPalette.NameEs(pos);

        /// <summary>"un sustantivo", "una preposición".</summary>
        public static string Indefinite(PartOfSpeech pos) => (IsFeminine(pos) ? "una " : "un ") + Name(pos);
        /// <summary>"el sustantivo", "la preposición".</summary>
        public static string Definite(PartOfSpeech pos) => (IsFeminine(pos) ? "la " : "el ") + Name(pos);
        /// <summary>"del sustantivo", "de la preposición".</summary>
        public static string OfThe(PartOfSpeech pos) => (IsFeminine(pos) ? "de la " : "del ") + Name(pos);
        /// <summary>"otro adjetivo", "otra preposición".</summary>
        public static string Another(PartOfSpeech pos) => (IsFeminine(pos) ? "otra " : "otro ") + Name(pos);

        private static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private static string SlotDefinite(GrammarSlot slot) => slot.IsSubjectHead ? "el sujeto" : Definite(slot.Primary);
        private static string SlotOfThe(GrammarSlot slot) => slot.IsSubjectHead ? "del sujeto" : OfThe(slot.Primary);

        /// <summary>Contexto de posición: "al inicio de la oración" o "después del verbo".</summary>
        public static string Context(GrammarSlot previousFilled) =>
            previousFilled == null ? "al inicio de la oración" : "después " + SlotOfThe(previousFilled);

        // ---------- Errores estructurales ----------

        /// <summary>"Falta un verbo después del sujeto".</summary>
        public static string Missing(GrammarSlot missing, GrammarSlot previousFilled) =>
            missing.IsSubjectHead
                ? "Falta el sujeto " + Context(previousFilled)
                : "Falta " + Indefinite(missing.Primary) + " " + Context(previousFilled);

        /// <summary>"Sobra la palabra 'blue'".</summary>
        public static string Extra(string word) => $"Sobra la palabra '{word}'";

        /// <summary>"'is' no va aquí: se esperaba un adjetivo".</summary>
        public static string Substitute(string word, GrammarSlot expected) =>
            $"'{word}' no va aquí: se esperaba " + (expected.IsSubjectHead ? "el sujeto" : Indefinite(expected.Primary));

        /// <summary>"El adjetivo va antes del sustantivo" (firstSlot = el que debe ir primero).</summary>
        public static string Transpose(GrammarSlot firstSlot, GrammarSlot secondSlot) =>
            Capitalize(SlotDefinite(firstSlot)) + " va antes " + SlotOfThe(secondSlot);

        /// <summary>"'happy' está fuera de lugar: va después del verbo 'to be'".</summary>
        public static string Move(string word, GrammarSlot previousFilled) =>
            $"'{word}' está fuera de lugar: va " + Context(previousFilled);

        // ---------- Palabras de contenido ----------

        public static string ContentSwap(string word, PartOfSpeech pos) =>
            $"'{word}' no es la palabra de esta oración: busca " + Another(pos);

        public static string ContentMissing(PartOfSpeech pos) =>
            "Falta " + Indefinite(pos) + " de la oración objetivo";

        public static string ContentExtra(string word) => $"La palabra '{word}' no pertenece a esta oración";

        // ---------- Concordancia ----------

        public static string Article(string nextWord, string correct, string used) =>
            $"Antes de '{nextWord}' se usa '{correct}', no '{used}'";

        public static string BeAgreement(string subject, string correct, string used) =>
            $"Con '{subject}' se usa '{correct}', no '{used}'";

        public static string ThirdPersonNeedsS(string subject, string fixedVerb) =>
            $"Con '{subject}' el verbo lleva -s: '{fixedVerb}'";

        public static string ThirdPersonNoS(string subject, string fixedVerb) =>
            $"Con '{subject}' el verbo va sin -s: '{fixedVerb}'";
    }
}
