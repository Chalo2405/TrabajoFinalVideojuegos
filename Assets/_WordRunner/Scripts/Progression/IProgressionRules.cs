// ============================================================================
// RF7 - Reglas de progresión que necesitan XPSystem y RewardCalculator.
// ProgressionConfig (ScriptableObject) las implementa; las pruebas usan una
// versión en memoria, así la lógica se prueba sin Unity.
// ============================================================================
namespace WordRunner.Progression
{
    public interface IProgressionRules
    {
        int XpPerCorrectSentence { get; }
        int XpPerStar { get; }
        int CoinsPerCorrectSentence { get; }
        int CoinsPerLevel { get; }
        int CoinsPerStar { get; }
        int MaxLevel { get; }

        /// <summary>XP necesaria para pasar del nivel 'level' al siguiente.</summary>
        int XpToNext(int level);
    }
}
