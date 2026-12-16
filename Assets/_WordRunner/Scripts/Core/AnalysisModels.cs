// ============================================================================
// WordRunner - Contrato compartido (NO cambiar nombres sin avisar al equipo)
// Resultados del analizador de oraciones y del nivel.
// ============================================================================
using System.Collections.Generic;

namespace WordRunner.Core
{
    /// <summary>Un error concreto dentro de la oración enviada.</summary>
    public class SentenceError
    {
        public SentenceErrorType type;
        /// <summary>Índice (0-based) en la oración enviada. En MissingWord es el lugar donde debería insertarse.</summary>
        public int position;
        /// <summary>Categoría que se esperaba en esa posición (null si no aplica).</summary>
        public PartOfSpeech? expected;
        /// <summary>Palabra implicada (la que sobra, la que está fuera de lugar o la que falta).</summary>
        public string wordText;
        /// <summary>Pista breve en español para el jugador.</summary>
        public string hintEs;

        public override string ToString() =>
            $"{type}@{position} exp={(expected.HasValue ? expected.Value.ToString() : "-")} '{wordText}': {hintEs}";
    }

    /// <summary>Resultado completo de analizar una oración.</summary>
    public class SentenceAnalysisResult
    {
        public bool isCorrect;
        public string patternId;
        public SentenceEntry target;
        public List<WordEntry> submitted;
        public List<SentenceError> errors = new();
    }

    /// <summary>Resumen de un nivel terminado.</summary>
    public class LevelResult
    {
        public string levelId;
        public int sentencesCorrect, sentencesTotal, mistakes;
        public float timeSeconds;
        public int stars;
        /// <summary>Vidas que quedaban al terminar (0 = nivel perdido).</summary>
        public int livesLeft;
        public bool failed;
    }
}
