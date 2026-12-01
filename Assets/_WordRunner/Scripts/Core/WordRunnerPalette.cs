// ============================================================================
// Paleta oficial de la guía visual. Úsenla en el mundo, el HUD y el feedback
// para que los colores por categoría sean SIEMPRE idénticos.
// ============================================================================
using UnityEngine;

namespace WordRunner.Core
{
    public static class WordRunnerPalette
    {
        // --- Colores por categoría gramatical ---
        public static readonly Color Pronoun     = Hex("#FFD166");
        public static readonly Color Noun        = Hex("#4CC9F0");
        public static readonly Color Verb        = Hex("#F25F5C");
        public static readonly Color Be          = Hex("#F79D65");
        public static readonly Color Adjective   = Hex("#80ED99");
        public static readonly Color Determiner  = Hex("#C8B6FF");
        public static readonly Color Preposition = Hex("#5EEAD4");
        public static readonly Color Adverb      = Hex("#FF8FAB");

        // --- Estados y UI ---
        public static readonly Color Correct = Hex("#2EC4B6");
        public static readonly Color Error   = Hex("#E63946");
        public static readonly Color Warning = Hex("#FFB703");
        public static readonly Color Text    = Hex("#F8F9FA");
        public static readonly Color Panel   = new Color(0x0D / 255f, 0x1B / 255f, 0x2A / 255f, 0.85f);

        // --- Fondo nocturno ---
        public static readonly Color SkyTop    = Hex("#1B1F3B");
        public static readonly Color SkyBottom = Hex("#3B3F75");

        /// <summary>Color oficial de una categoría gramatical.</summary>
        public static Color ForPos(PartOfSpeech pos) => pos switch
        {
            PartOfSpeech.Pronoun     => Pronoun,
            PartOfSpeech.Noun        => Noun,
            PartOfSpeech.Verb        => Verb,
            PartOfSpeech.Be          => Be,
            PartOfSpeech.Adjective   => Adjective,
            PartOfSpeech.Determiner  => Determiner,
            PartOfSpeech.Preposition => Preposition,
            PartOfSpeech.Adverb      => Adverb,
            _ => Text
        };

        /// <summary>Nombre en español de la categoría (para UI y pistas).</summary>
        public static string NameEs(PartOfSpeech pos) => pos switch
        {
            PartOfSpeech.Pronoun     => "pronombre",
            PartOfSpeech.Noun        => "sustantivo",
            PartOfSpeech.Verb        => "verbo",
            PartOfSpeech.Be          => "verbo 'to be'",
            PartOfSpeech.Adjective   => "adjetivo",
            PartOfSpeech.Determiner  => "artículo",
            PartOfSpeech.Preposition => "preposición",
            PartOfSpeech.Adverb      => "adverbio",
            _ => pos.ToString()
        };

        /// <summary>Convierte "#RRGGBB" en Color (blanco si el formato es inválido).</summary>
        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;

        /// <summary>Color "RRGGBB" para etiquetas rich text de TMP: &lt;color=#RRGGBB&gt;.</summary>
        public static string ToRichHex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
