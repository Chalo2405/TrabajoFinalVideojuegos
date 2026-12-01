// ============================================================================
// Cálculo puro de estrellas (sin MonoBehaviour, fácil de probar).
//   3 estrellas: errores <= max3 y tiempo <= par
//   2 estrellas: errores <= max2 y tiempo <= par * 1.5
//   1 estrella : nivel completado
// ============================================================================
namespace WordRunner.Levels
{
    public static class StarCalculator
    {
        public const float TwoStarTimeFactor = 1.5f;

        public static int Calculate(int mistakes, float timeSeconds, float parTimeSeconds, int maxMistakesFor3, int maxMistakesFor2)
        {
            if (mistakes <= maxMistakesFor3 && timeSeconds <= parTimeSeconds) return 3;
            if (mistakes <= maxMistakesFor2 && timeSeconds <= parTimeSeconds * TwoStarTimeFactor) return 2;
            return 1;
        }

        public static int Calculate(int mistakes, float timeSeconds, LevelData level) =>
            level == null ? 1 : Calculate(mistakes, timeSeconds, level.parTimeSeconds, level.maxMistakesFor3Stars, level.maxMistakesFor2Stars);
    }
}
