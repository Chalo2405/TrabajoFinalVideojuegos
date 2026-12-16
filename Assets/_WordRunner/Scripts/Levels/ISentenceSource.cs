// ============================================================================
// De dónde saca el GameManager la siguiente oración objetivo.
//   - LearningDirector : la elige al momento según el nivel de inglés y el modelo
//                        del jugador (juego normal, siempre distinta).
//   - FixedSentenceSource : lista fija de un LevelData (compatibilidad y pruebas).
// ============================================================================
using System.Collections.Generic;
using WordRunner.Core;

namespace WordRunner.Levels
{
    public interface ISentenceSource
    {
        /// <summary>La siguiente oración (null = no quedan).</summary>
        SentenceEntry NextSentence();
    }

    public class FixedSentenceSource : ISentenceSource
    {
        private readonly IList<SentenceEntry> _sentences;
        private int _index;
        public FixedSentenceSource(IList<SentenceEntry> sentences) { _sentences = sentences ?? new List<SentenceEntry>(); }
        public SentenceEntry NextSentence() => _index < _sentences.Count ? _sentences[_index++] : null;
    }
}
