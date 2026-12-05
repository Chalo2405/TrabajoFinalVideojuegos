// ============================================================================
// RF7/RF14 - Almacén del progreso. Hoy es PlayerPrefs; la interfaz permite
// cambiarlo a SQLite más adelante sin tocar el menú ni la progresión.
// ============================================================================
namespace WordRunner.Progression
{
    /// <summary>Estado persistente del jugador.</summary>
    public struct PlayerSnapshot
    {
        public int level;
        public int xp;
        public int coins;

        public static PlayerSnapshot New => new PlayerSnapshot { level = 1, xp = 0, coins = 0 };
    }

    public interface IProgressStore
    {
        /// <summary>Mejor cantidad de estrellas (0 = nunca completado).</summary>
        int GetStars(string levelId);

        /// <summary>Guarda las estrellas solo si superan a las que ya había.</summary>
        void SaveStars(string levelId, int stars);

        PlayerSnapshot LoadPlayer();
        void SavePlayer(PlayerSnapshot snapshot);

        /// <summary>Fuerza la escritura a disco.</summary>
        void Flush();
    }

    /// <summary>Punto de acceso único al almacén activo (se puede sustituir en pruebas).</summary>
    public static class ProgressStore
    {
        private static IProgressStore _current;

        public static IProgressStore Current
        {
            // RF15: guardado en archivo JSON versionado y atómico (migra lo que hubiera en PlayerPrefs).
            get => _current ??= new JsonFileProgressStore();
            set => _current = value;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _current = null;
    }
}
