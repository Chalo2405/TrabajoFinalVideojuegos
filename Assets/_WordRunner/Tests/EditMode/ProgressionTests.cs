// ============================================================================
// Pruebas de la progresión (RF7): XP, niveles, monedas y recompensas.
// Usan reglas en memoria, así que no dependen del asset ni de la escena.
// ============================================================================
using NUnit.Framework;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Progression;

namespace WordRunner.Tests
{
    public class ProgressionTests
    {
        private sealed class Rules : IProgressionRules
        {
            public int XpPerCorrectSentence => 50;
            public int XpPerStar => 25;
            public int CoinsPerCorrectSentence => 5;
            public int CoinsPerLevel => 20;
            public int CoinsPerStar => 10;
            public int MaxLevel => 5;
            public int XpToNext(int level) => 100 * level; // 100, 200, 300...
        }

        private static readonly Rules R = new Rules();

        // ---------- XPSystem ----------

        [Test]
        public void Xp_StartsAtLevelOne()
        {
            var xp = new XPSystem(R);
            Assert.AreEqual(1, xp.Level);
            Assert.AreEqual(0, xp.CurrentXp);
            Assert.AreEqual(100, xp.XpToNext);
        }

        [Test]
        public void Xp_AddingLessThanTheThresholdKeepsTheLevel()
        {
            var xp = new XPSystem(R);
            Assert.AreEqual(0, xp.AddXp(60));
            Assert.AreEqual(1, xp.Level);
            Assert.AreEqual(60, xp.CurrentXp);
            Assert.AreEqual(0.6f, xp.Progress01, 0.001f);
        }

        [Test]
        public void Xp_LevelsUpAndKeepsTheLeftover()
        {
            var xp = new XPSystem(R);
            Assert.AreEqual(1, xp.AddXp(130));
            Assert.AreEqual(2, xp.Level);
            Assert.AreEqual(30, xp.CurrentXp);
            Assert.AreEqual(200, xp.XpToNext);
        }

        [Test]
        public void Xp_CanGainSeveralLevelsAtOnce()
        {
            var xp = new XPSystem(R);
            Assert.AreEqual(2, xp.AddXp(100 + 200 + 40)); // sube al 2 y al 3 y sobran 40
            Assert.AreEqual(3, xp.Level);
            Assert.AreEqual(40, xp.CurrentXp);
        }

        [Test]
        public void Xp_StopsAtMaxLevel()
        {
            var xp = new XPSystem(R, level: 5, currentXp: 0);
            Assert.IsTrue(xp.IsMaxLevel);
            Assert.AreEqual(0, xp.AddXp(10000));
            Assert.AreEqual(5, xp.Level);
            Assert.AreEqual(1f, xp.Progress01);
        }

        [Test]
        public void Xp_IgnoresZeroAndNegativeAmounts()
        {
            var xp = new XPSystem(R);
            xp.AddXp(0);
            xp.AddXp(-50);
            Assert.AreEqual(0, xp.CurrentXp);
        }

        [Test]
        public void Xp_NormalizesASavedValueThatNoLongerFits()
        {
            // Se guardó 250 XP en el nivel 1 y luego se cambió la curva: debe resolverse solo.
            var xp = new XPSystem(R, level: 1, currentXp: 250);
            Assert.AreEqual(2, xp.Level);
            Assert.AreEqual(150, xp.CurrentXp);
        }

        // ---------- RewardEconomy ----------

        [Test]
        public void Economy_AddsAndSpends()
        {
            var e = new RewardEconomy(10);
            e.Add(15);
            Assert.AreEqual(25, e.Coins);
            Assert.IsTrue(e.TrySpend(20));
            Assert.AreEqual(5, e.Coins);
        }

        [Test]
        public void Economy_RefusesToSpendMoreThanItHas()
        {
            var e = new RewardEconomy(5);
            Assert.IsFalse(e.TrySpend(6));
            Assert.AreEqual(5, e.Coins);
        }

        [Test]
        public void Economy_IgnoresNegativeAdditions()
        {
            var e = new RewardEconomy(5);
            e.Add(-3);
            Assert.AreEqual(5, e.Coins);
        }

        // ---------- RewardCalculator ----------

        [Test]
        public void Rewards_ForOneSentence()
        {
            var r = RewardCalculator.ForSentence(R);
            Assert.AreEqual(50, r.Xp);
            Assert.AreEqual(5, r.Coins);
        }

        [TestCase(0, 0, 20)]
        [TestCase(1, 25, 30)]
        [TestCase(3, 75, 50)]
        public void Rewards_LevelBonusDependsOnStars(int stars, int xp, int coins)
        {
            var r = RewardCalculator.ForLevelCompletion(R, new LevelResult { stars = stars });
            Assert.AreEqual(xp, r.Xp);
            Assert.AreEqual(coins, r.Coins);
        }

        [Test]
        public void Rewards_WholeLevelAddsSentencesAndBonus()
        {
            var result = new LevelResult { sentencesCorrect = 3, stars = 3 };
            var r = RewardCalculator.ForWholeLevel(R, result);
            Assert.AreEqual(3 * 50 + 75, r.Xp);
            Assert.AreEqual(3 * 5 + 50, r.Coins);
        }

        // ---------- Configuración (ScriptableObject) ----------

        [Test]
        public void Config_CurveGrowsLevelByLevel()
        {
            var config = ScriptableObject.CreateInstance<ProgressionConfig>();
            try
            {
                int previous = 0;
                for (int level = 1; level <= 10; level++)
                {
                    int needed = config.XpToNext(level);
                    Assert.Greater(needed, previous, $"nivel {level}");
                    Assert.AreEqual(0, needed % 5, "múltiplos de 5");
                    previous = needed;
                }
                Assert.AreEqual(config.xpFirstLevel, config.XpToNext(1));
            }
            finally { Object.DestroyImmediate(config); }
        }

        // ---------- Almacén ----------

        [Test]
        public void Store_KeepsTheBestStarsOnly()
        {
            // Perfil de prueba con prefijo propio: no toca las preferencias reales del jugador.
            var store = new PlayerPrefsProgressStore("wr.test." + System.Guid.NewGuid().ToString("N") + ".");
            string id = "test_level";
            try
            {
                Assert.AreEqual(0, store.GetStars(id));
                store.SaveStars(id, 2);
                store.SaveStars(id, 1); // no baja
                Assert.AreEqual(2, store.GetStars(id));
                store.SaveStars(id, 3);
                Assert.AreEqual(3, store.GetStars(id));
            }
            finally { store.DeleteProfile(id); }
        }
    }
}
