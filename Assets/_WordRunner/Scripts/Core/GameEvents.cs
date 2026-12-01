// ============================================================================
// WordRunner - Contrato compartido (NO cambiar nombres sin avisar al equipo)
// Patrón Observer: bus de eventos global. Nadie llama directamente a la UI.
// ============================================================================
using System;
using UnityEngine;

namespace WordRunner.Core
{
    public static class GameEvents
    {
        public static event Action<WordEntry> WordCollected;                 public static void RaiseWordCollected(WordEntry w) => WordCollected?.Invoke(w);
        public static event Action<WordEntry> WordDiscarded;                 public static void RaiseWordDiscarded(WordEntry w) => WordDiscarded?.Invoke(w);
        public static event Action<SentenceEntry> TargetSentenceChanged;     public static void RaiseTargetSentenceChanged(SentenceEntry s) => TargetSentenceChanged?.Invoke(s);
        public static event Action<SentenceAnalysisResult> SentenceAnalyzed; public static void RaiseSentenceAnalyzed(SentenceAnalysisResult r) => SentenceAnalyzed?.Invoke(r);
        public static event Action<LevelResult> LevelCompleted;              public static void RaiseLevelCompleted(LevelResult r) => LevelCompleted?.Invoke(r);
        public static event Action PlayerDamaged;                            public static void RaisePlayerDamaged() => PlayerDamaged?.Invoke();
        public static event Action<bool> PauseToggled;                       public static void RaisePauseToggled(bool p) => PauseToggled?.Invoke(p);
        public static event Action<int, int, int> XPChanged;                 public static void RaiseXPChanged(int cur, int toNext, int lvl) => XPChanged?.Invoke(cur, toNext, lvl);
        public static event Action<int> PlayerLeveledUp;                     public static void RaisePlayerLeveledUp(int lvl) => PlayerLeveledUp?.Invoke(lvl);
        public static event Action<int> CoinsChanged;                        public static void RaiseCoinsChanged(int c) => CoinsChanged?.Invoke(c);

        /// <summary>
        /// Añadido (no rompe el contrato): limpia todos los suscriptores al entrar en Play.
        /// Es necesario si se desactiva "Domain Reload" en Enter Play Mode Options, porque
        /// los eventos estáticos sobrevivirían entre sesiones apuntando a objetos destruidos.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearAllSubscribers()
        {
            WordCollected = null; WordDiscarded = null; TargetSentenceChanged = null;
            SentenceAnalyzed = null; LevelCompleted = null; PlayerDamaged = null;
            PauseToggled = null; XPChanged = null; PlayerLeveledUp = null; CoinsChanged = null;
        }
    }
}
