// ============================================================================
// RF7 - Economía de monedas. C# puro (sin MonoBehaviour ni UI): otro SUJETO del
// patrón Observer. Quien lo usa publica los cambios con GameEvents.CoinsChanged.
// ============================================================================
using System;

namespace WordRunner.Progression
{
    public class RewardEconomy
    {
        public int Coins { get; private set; }

        public RewardEconomy(int coins = 0) { Coins = Math.Max(0, coins); }

        /// <summary>Suma monedas (las cantidades negativas se ignoran).</summary>
        public void Add(int amount)
        {
            if (amount > 0) Coins += amount;
        }

        /// <summary>Gasta monedas si alcanzan (para la tienda del futuro). Devuelve false si no hay suficientes.</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Coins) return false;
            Coins -= amount;
            return true;
        }
    }
}
