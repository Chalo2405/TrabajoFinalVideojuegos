// ============================================================================
// WordRunner - Contrato compartido (NO cambiar nombres sin avisar al equipo)
// Enumeraciones base usadas por todos los sistemas.
// ============================================================================
namespace WordRunner.Core
{
    /// <summary>Categoría gramatical de una palabra.</summary>
    public enum PartOfSpeech { Pronoun, Noun, Verb, Be, Adjective, Determiner, Preposition, Adverb }

    /// <summary>Nivel del Marco Común Europeo de Referencia.</summary>
    public enum CefrLevel { A1, A2 }

    /// <summary>Tipos de error que puede detectar el analizador de oraciones.</summary>
    public enum SentenceErrorType { WrongOrder, MissingWord, ExtraWord }
}
