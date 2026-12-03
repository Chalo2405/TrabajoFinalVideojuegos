// ============================================================================
// RF7 - Configuración de la progresión (ScriptableObject, se edita sin tocar código).
//   XP por oración correcta, bonus por estrellas, curva de XP por nivel y monedas
//   por oración y por nivel.
// Asset: Resources/Progression/ProgressionConfig (Create > WordRunner > Progression Config).
// Si el asset no existe se usan estos mismos valores por defecto.
// ============================================================================
using UnityEngine;

namespace WordRunner.Progression
{
    [CreateAssetMenu(fileName = "ProgressionConfig", menuName = "WordRunner/Progression Config")]
    public class ProgressionConfig : ScriptableObject, IProgressionRules
    {
        public const string ResourcePath = "Progression/ProgressionConfig";

        [Header("XP")]
        [Tooltip("XP que da cada oración correcta.")]
        [Min(0)] public int xpPerCorrectSentence = 50;
        [Tooltip("XP extra por cada estrella al completar un nivel.")]
        [Min(0)] public int xpPerStar = 25;

        [Header("Curva de XP por nivel")]
        [Tooltip("XP necesaria para pasar del nivel 1 al 2.")]
        [Min(1)] public int xpFirstLevel = 100;
        [Tooltip("Cada nivel pide 'growth' veces la XP del anterior.")]
        [Min(1f)] public float xpGrowth = 1.35f;
        [Min(1)] public int maxLevel = 50;

        [Header("Monedas")]
        [Min(0)] public int coinsPerCorrectSentence = 5;
        [Tooltip("Monedas fijas por completar un nivel.")]
        [Min(0)] public int coinsPerLevel = 20;
        [Tooltip("Monedas extra por cada estrella del nivel.")]
        [Min(0)] public int coinsPerStar = 10;

        public int XpPerCorrectSentence => xpPerCorrectSentence;
        public int XpPerStar => xpPerStar;
        public int CoinsPerCorrectSentence => coinsPerCorrectSentence;
        public int CoinsPerLevel => coinsPerLevel;
        public int CoinsPerStar => coinsPerStar;
        public int MaxLevel => maxLevel;

        /// <summary>XP del nivel actual al siguiente, redondeada a múltiplos de 5.</summary>
        public int XpToNext(int level)
        {
            level = Mathf.Max(1, level);
            float raw = xpFirstLevel * Mathf.Pow(xpGrowth, level - 1);
            return Mathf.Max(5, Mathf.RoundToInt(raw / 5f) * 5);
        }

        private static ProgressionConfig _instance;

        /// <summary>Configuración compartida: el asset de Resources o, si falta, una con valores por defecto.</summary>
        public static ProgressionConfig Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<ProgressionConfig>(ResourcePath);
                    if (_instance == null)
                    {
                        Debug.LogWarning($"[Progression] Falta Resources/{ResourcePath}.asset; se usan los valores por defecto.");
                        _instance = CreateInstance<ProgressionConfig>();
                    }
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;
    }
}
