// ============================================================================
// RF7/RF14 - Implementación del almacén de progreso con PlayerPrefs.
// ============================================================================
using UnityEngine;

namespace WordRunner.Progression
{
    public class PlayerPrefsProgressStore : IProgressStore
    {
        private readonly string _prefix;

        /// <param name="keyPrefix">Prefijo de las claves ("" en el juego; las pruebas usan uno propio para aislarse).</param>
        public PlayerPrefsProgressStore(string keyPrefix = "") { _prefix = keyPrefix ?? ""; }

        private string StarsPrefix => _prefix + "wr.stars.";
        private string LevelKey => _prefix + "wr.player.level";
        private string XpKey => _prefix + "wr.player.xp";
        private string CoinsKey => _prefix + "wr.player.coins";

        /// <summary>Borra los datos de este perfil (solo con prefijo propio: nunca el perfil real si el prefijo es "").</summary>
        public void DeleteProfile(params string[] levelIds)
        {
            if (_prefix.Length == 0) return;
            PlayerPrefs.DeleteKey(LevelKey); PlayerPrefs.DeleteKey(XpKey); PlayerPrefs.DeleteKey(CoinsKey);
            foreach (var id in levelIds) PlayerPrefs.DeleteKey(StarsPrefix + id);
        }

        public int GetStars(string levelId) =>
            string.IsNullOrEmpty(levelId) ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(StarsPrefix + levelId, 0), 0, 3);

        public void SaveStars(string levelId, int stars)
        {
            if (string.IsNullOrEmpty(levelId)) return;
            stars = Mathf.Clamp(stars, 0, 3);
            if (stars > GetStars(levelId)) PlayerPrefs.SetInt(StarsPrefix + levelId, stars);
        }

        public PlayerSnapshot LoadPlayer() => new PlayerSnapshot
        {
            level = Mathf.Max(1, PlayerPrefs.GetInt(LevelKey, 1)),
            xp = Mathf.Max(0, PlayerPrefs.GetInt(XpKey, 0)),
            coins = Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0))
        };

        public void SavePlayer(PlayerSnapshot s)
        {
            PlayerPrefs.SetInt(LevelKey, s.level);
            PlayerPrefs.SetInt(XpKey, s.xp);
            PlayerPrefs.SetInt(CoinsKey, s.coins);
        }

        public void Flush() => PlayerPrefs.Save();
    }
}
