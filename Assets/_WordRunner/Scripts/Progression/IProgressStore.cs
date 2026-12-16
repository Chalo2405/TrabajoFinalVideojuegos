// ============================================================================
// RF7/RF14/RF15 - Almacén del progreso. El juego usa JsonFileProgressStore (archivo
// versionado y atómico); la interfaz permite cambiarlo sin tocar el menú ni la progresión.
// ============================================================================
using WordRunner.Characters;
using WordRunner.Learning;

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

        /// <summary>RF5/RF6/RF11: modelo de dominio, dificultad, historial y logros.</summary>
        LearningSaveData LoadLearning();
        void SaveLearning(LearningSaveData data);

        /// <summary>Tienda: personajes comprados y el que se usa.</summary>
        CharacterSaveData LoadCharacters();
        void SaveCharacters(CharacterSaveData data);

        /// <summary>Fuerza la escritura a disco.</summary>
        void Flush();
    }

    /// <summary>Punto de acceso único al almacén activo (se puede sustituir en pruebas).</summary>
    public static class ProgressStore
    {
        private static IProgressStore _current;

        public static IProgressStore Current
        {
            // RF15: archivo JSON versionado y atómico de la PARTIDA ACTIVA (3 ranuras, ver SaveSlots).
            get => _current ??= SaveSlots.CreateStore(SaveSlots.ActiveSlot);
            set => _current = value;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _current = null;
    }
}
