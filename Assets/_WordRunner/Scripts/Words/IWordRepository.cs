// ============================================================================
// Abstracción del catálogo de palabras. El analizador y el LevelLoader dependen
// de esta interfaz (no de WordCatalog), lo que permite:
//   - Pruebas unitarias con catálogos en memoria.
//   - En el futuro, un catálogo respaldado por SQLite sin tocar el analizador.
// ============================================================================
using System.Collections.Generic;
using WordRunner.Core;

namespace WordRunner.Words
{
    public interface IWordRepository
    {
        WordEntry GetWord(string id);
        SentenceEntry GetSentence(string id);
        bool TryGetWord(string id, out WordEntry word);
        IReadOnlyList<WordEntry> AllWords { get; }
        IReadOnlyList<SentenceEntry> AllSentences { get; }
        IEnumerable<WordEntry> GetWordsByLevel(CefrLevel level);
        IEnumerable<WordEntry> GetWordsByTopic(string topic);
        IEnumerable<SentenceEntry> GetSentencesByLevel(CefrLevel level);
        IEnumerable<SentenceEntry> GetSentencesByTopic(string topic);
    }
}
