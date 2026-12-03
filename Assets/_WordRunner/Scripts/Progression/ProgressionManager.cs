// ============================================================================
// RF7 - Orquesta XP, nivel y monedas. PATRÓN OBSERVER:
//
//   SUJETOS        XPSystem y RewardEconomy (cambian de estado).
//   BUS            GameEvents (nadie se llama directamente).
//   OBSERVADORES   las vistas: XPHud, LevelUpBanner, LevelCompleteScreen...
//
// Este manager es el único que traduce los eventos del juego en cambios de los
// sistemas, y publica el resultado con XPChanged, PlayerLeveledUp y CoinsChanged.
// NUNCA referencia a la UI: si se borran todas las vistas, la progresión sigue
// funcionando y guardándose igual.
//
//   escucha  : SentenceAnalyzed (oración correcta), LevelCompleted (bonus + estrellas)
//   publica  : XPChanged(xp, xpParaSubir, nivel), PlayerLeveledUp(nivel), CoinsChanged(total)
// ============================================================================
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Progression
{
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }

        public XPSystem XP { get; private set; }
        public RewardEconomy Economy { get; private set; }

        private ProgressionConfig _config;
        private LevelResult _lastCompleted;
        private IProgressStore _store;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _config = ProgressionConfig.Instance;
            _store = ProgressStore.Current;
            var saved = _store.LoadPlayer();
            XP = new XPSystem(_config, saved.level, saved.xp);
            Economy = new RewardEconomy(saved.coins);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            GameEvents.SentenceAnalyzed += OnSentenceAnalyzed;
            GameEvents.LevelCompleted += OnLevelCompleted;
        }

        private void OnDisable()
        {
            GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;
            GameEvents.LevelCompleted -= OnLevelCompleted;
        }

        // Las vistas se suscriben en OnEnable (antes de cualquier Start), así que este
        // primer anuncio las deja sincronizadas con el estado guardado.
        private void Start() => Publish(leveledUp: false);

        // ------------------------------------------------------------------
        // Entradas (eventos del juego)
        // ------------------------------------------------------------------
        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            if (result == null || !result.isCorrect) return;
            Grant(RewardCalculator.ForSentence(_config));
        }

        private void OnLevelCompleted(LevelResult result)
        {
            // Una misma finalización no se procesa dos veces (el GameManager ya lo evita; esto protege
            // también a quien lance el evento a mano).
            if (result == null || ReferenceEquals(result, _lastCompleted)) return;
            _lastCompleted = result;
            _store.SaveStars(result.levelId, result.stars);
            Grant(RewardCalculator.ForLevelCompletion(_config, result));
            _store.Flush();
        }

        // ------------------------------------------------------------------
        // API pública (pruebas y futuras tiendas)
        // ------------------------------------------------------------------
        public void GrantXp(int amount) => Grant(new Reward(amount, 0));

        /// <summary>Gasta monedas si alcanzan (para la tienda futura). Publica CoinsChanged.</summary>
        public bool TrySpendCoins(int amount)
        {
            if (!Economy.TrySpend(amount)) return false;
            Save();
            GameEvents.RaiseCoinsChanged(Economy.Coins);
            return true;
        }

        // ------------------------------------------------------------------
        private void Grant(Reward reward)
        {
            int levelsGained = XP.AddXp(reward.Xp);
            Economy.Add(reward.Coins);
            Save();
            Publish(leveledUp: levelsGained > 0, notifyXp: reward.Xp > 0, notifyCoins: reward.Coins > 0);
        }

        private void Publish(bool leveledUp, bool notifyXp = true, bool notifyCoins = true)
        {
            if (leveledUp) GameEvents.RaisePlayerLeveledUp(XP.Level);
            if (notifyXp) GameEvents.RaiseXPChanged(XP.CurrentXp, XP.XpToNext, XP.Level);
            if (notifyCoins) GameEvents.RaiseCoinsChanged(Economy.Coins);
        }

        private void Save() =>
            _store.SavePlayer(new PlayerSnapshot { level = XP.Level, xp = XP.CurrentXp, coins = Economy.Coins });
    }
}
