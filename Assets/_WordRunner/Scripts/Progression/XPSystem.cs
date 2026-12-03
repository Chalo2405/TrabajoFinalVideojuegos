// ============================================================================
// RF7 - Sistema de XP y nivel del jugador. C# puro: no es un MonoBehaviour ni
// conoce la interfaz. Es un SUJETO del patrón Observer: cambia de estado y
// quien lo usa (ProgressionManager) lo publica por GameEvents.
// ============================================================================
using System;

namespace WordRunner.Progression
{
    public class XPSystem
    {
        private readonly IProgressionRules _rules;

        public int Level { get; private set; }
        /// <summary>XP acumulada dentro del nivel actual (0 .. XpToNext-1).</summary>
        public int CurrentXp { get; private set; }
        public int XpToNext => _rules.XpToNext(Level);
        public bool IsMaxLevel => Level >= _rules.MaxLevel;
        /// <summary>Avance del nivel actual entre 0 y 1.</summary>
        public float Progress01 => IsMaxLevel ? 1f : Math.Min(1f, CurrentXp / (float)Math.Max(1, XpToNext));

        public XPSystem(IProgressionRules rules, int level = 1, int currentXp = 0)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Level = Math.Max(1, Math.Min(level, rules.MaxLevel));
            CurrentXp = IsMaxLevel ? 0 : Math.Max(0, currentXp);
            // Si el valor guardado ya no cabe (se cambió la curva), se normaliza.
            while (!IsMaxLevel && CurrentXp >= XpToNext) { CurrentXp -= XpToNext; Level++; }
        }

        /// <summary>Suma XP y devuelve cuántos niveles subió (puede ser más de uno).</summary>
        public int AddXp(int amount)
        {
            if (amount <= 0 || IsMaxLevel) return 0;
            int gained = 0;
            CurrentXp += amount;
            while (!IsMaxLevel && CurrentXp >= XpToNext)
            {
                CurrentXp -= XpToNext;
                Level++;
                gained++;
            }
            if (IsMaxLevel) CurrentXp = 0;
            return gained;
        }
    }
}
