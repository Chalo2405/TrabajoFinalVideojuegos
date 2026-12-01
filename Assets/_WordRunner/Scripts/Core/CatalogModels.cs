// ============================================================================
// WordRunner - Contrato compartido (NO cambiar nombres sin avisar al equipo)
// Modelos que se deserializan desde words.json y sentences.json.
// ============================================================================
using System;

namespace WordRunner.Core
{
    /// <summary>Una palabra del catálogo (words.json).</summary>
    [Serializable]
    public class WordEntry
    {
        public string id, text, topic;
        public PartOfSpeech pos;
        public CefrLevel level;
        public int frequency; // 1 (rara) a 5 (muy común)

        public override string ToString() => $"{text} ({pos})";
    }

    /// <summary>Una oración objetivo del catálogo (sentences.json).</summary>
    [Serializable]
    public class SentenceEntry
    {
        public string id, patternId, topic, translationEs;
        public string[] wordIds, distractorIds;
        public CefrLevel level;

        public override string ToString() =>
            $"{id} [{patternId}] {string.Join(" ", wordIds ?? Array.Empty<string>())}";
    }
}
