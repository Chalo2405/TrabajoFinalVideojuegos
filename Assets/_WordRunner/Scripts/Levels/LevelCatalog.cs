// ============================================================================
// Lista ordenada de niveles (Resources/Levels/LevelCatalog.asset).
// El menú principal (compañero B) puede listar los niveles desde aquí.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace WordRunner.Levels
{
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "WordRunner/Level Catalog")]
    public class LevelCatalog : ScriptableObject
    {
        public const string ResourcePath = "Levels/LevelCatalog";

        public List<LevelData> levels = new();

        private static LevelCatalog _instance;
        public static LevelCatalog Instance
        {
            get
            {
                if (_instance == null) _instance = Resources.Load<LevelCatalog>(ResourcePath);
                if (_instance == null) Debug.LogError($"[LevelCatalog] Falta Resources/{ResourcePath}.asset");
                return _instance;
            }
        }

        public int Count => levels.Count;

        public LevelData Get(int index) => index >= 0 && index < levels.Count ? levels[index] : null;

        public int IndexOf(LevelData level) => levels.IndexOf(level);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;
    }
}
