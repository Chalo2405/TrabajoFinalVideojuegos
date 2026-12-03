// ============================================================================
// RF7/RF14 - Implementación del almacén de progreso con PlayerPrefs.
// ============================================================================
using UnityEngine;

namespace WordRunner.Progression
{
    public class PlayerPrefsProgressStore : IProgressStore
    {
        private const string StarsPrefix = "wr.stars.";
        private const string LevelKey = "wr.player.level";
        private const string XpKey = "wr.player.xp";
        private const string CoinsKey = "wr.player.coins";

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
