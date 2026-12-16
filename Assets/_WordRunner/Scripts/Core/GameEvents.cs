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

        // Añadidos para la entrega final (no rompen el contrato):
        /// <summary>RF6: el nivel de inglés cambió (nivel anterior, nivel nuevo; 0 = A1 · Inicial).</summary>
        public static event Action<int, int> DifficultyChanged;              public static void RaiseDifficultyChanged(int from, int to) => DifficultyChanged?.Invoke(from, to);
        /// <summary>RF11: se desbloqueó un logro (su id en achievements.json).</summary>
        public static event Action<string> AchievementUnlocked;              public static void RaiseAchievementUnlocked(string id) => AchievementUnlocked?.Invoke(id);
        /// <summary>Vidas del nivel (restantes, máximo). Cada oración enviada mal quita una.</summary>
        public static event Action<int, int> LivesChanged;                   public static void RaiseLivesChanged(int lives, int max) => LivesChanged?.Invoke(lives, max);
        /// <summary>Se perdieron todas las vidas del nivel.</summary>
        public static event Action<LevelResult> LevelFailed;                 public static void RaiseLevelFailed(LevelResult r) => LevelFailed?.Invoke(r);
        /// <summary>RF6: cambió la ayuda adaptativa (-1 desafío, 0 normal, 1-2 ayuda).</summary>
        public static event Action<int> AssistChanged;                       public static void RaiseAssistChanged(int assist) => AssistChanged?.Invoke(assist);
        /// <summary>Tienda: se equipó otro personaje (su id).</summary>
        public static event Action<string> CharacterChanged;                 public static void RaiseCharacterChanged(string id) => CharacterChanged?.Invoke(id);
        /// <summary>Modo editor de la oración: activado o no (el jugador se queda quieto mientras edita).</summary>
        public static event Action<bool> EditModeChanged;                    public static void RaiseEditModeChanged(bool on) => EditModeChanged?.Invoke(on);
        /// <summary>Modo editor: palabra seleccionada (índice) y si está agarrada para moverla.</summary>
        public static event Action<int, bool> EditCursorChanged;             public static void RaiseEditCursorChanged(int index, bool grabbed) => EditCursorChanged?.Invoke(index, grabbed);
        /// <summary>Modo editor: una palabra pasó de la posición 'from' a 'to'.</summary>
        public static event Action<int, int> WordsReordered;                 public static void RaiseWordsReordered(int from, int to) => WordsReordered?.Invoke(from, to);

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
            DifficultyChanged = null; AchievementUnlocked = null;
            LivesChanged = null; LevelFailed = null; AssistChanged = null; CharacterChanged = null;
            EditModeChanged = null; EditCursorChanged = null; WordsReordered = null;
        }
    }
}
