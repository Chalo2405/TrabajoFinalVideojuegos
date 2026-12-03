// ============================================================================
// RF7 - Cálculo puro de recompensas. Lo usan el ProgressionManager (para darlas)
// y la pantalla de nivel completado (para mostrarlas), con las mismas reglas.
// ============================================================================
using WordRunner.Core;

namespace WordRunner.Progression
{
    public readonly struct Reward
    {
        public readonly int Xp;
        public readonly int Coins;

        public Reward(int xp, int coins) { Xp = xp; Coins = coins; }
        public static Reward operator +(Reward a, Reward b) => new Reward(a.Xp + b.Xp, a.Coins + b.Coins);
    }

    public static class RewardCalculator
    {
        /// <summary>Recompensa de una oración correcta.</summary>
        public static Reward ForSentence(IProgressionRules rules) =>
            new Reward(rules.XpPerCorrectSentence, rules.CoinsPerCorrectSentence);

        /// <summary>Bonus al completar el nivel (según estrellas). No incluye las oraciones.</summary>
        public static Reward ForLevelCompletion(IProgressionRules rules, LevelResult result)
        {
            int stars = result == null ? 0 : Clamp(result.stars, 0, 3);
            return new Reward(stars * rules.XpPerStar, rules.CoinsPerLevel + stars * rules.CoinsPerStar);
        }

        /// <summary>Total del nivel: todas sus oraciones correctas más el bonus de finalización.</summary>
        public static Reward ForWholeLevel(IProgressionRules rules, LevelResult result)
        {
            int sentences = result == null ? 0 : result.sentencesCorrect;
            var perSentence = ForSentence(rules);
            return new Reward(perSentence.Xp * sentences, perSentence.Coins * sentences) + ForLevelCompletion(rules, result);
        }

        private static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }
}
