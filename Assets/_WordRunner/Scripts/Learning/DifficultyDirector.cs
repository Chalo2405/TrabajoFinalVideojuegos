// ============================================================================
// Niveles de inglés por VIDAS + RF6 dificultad dinámica (clase pura de C#).
//
// 1) Progresión entre niveles (cada nivel tiene 3 vidas):
//      - Tier = nivel MÁS ALTO DESBLOQUEADO (el que se juega con "Jugar").
//      - completar el nivel          -> se desbloquea el siguiente nivel de inglés
//      - perder las vidas del nivel desbloqueado más alto -> se baja uno y el nivel
//        perdido queda BLOQUEADO hasta volver a completar el anterior
//        (en A1 · Inicial se reintenta)
//      - repetir un nivel inferior (Seleccionar nivel) nunca rebaja lo desbloqueado
//      - tras varias partidas perdidas seguidas, el siguiente intento tiene 5 vidas
//
// 2) Dificultad dinámica DENTRO del nivel (RF6): un valor de "ayuda" decide cuándo
//    proponer un desafío y cuándo hacer el juego más fácil, según el desempeño reciente.
//        ayuda -1  DESAFÍO : +1 distractor, oraciones un poco más largas, más velocidad
//        ayuda  0  NORMAL  : los valores del nivel (difficulty.json)
//        ayuda  1  AYUDA   : -1 distractor, oraciones más cortas, más lento
//        ayuda  2  AYUDA+  : -2 distractores, las más cortas, más lento y la primera
//                            palabra como pista
//    - Cada vida perdida sube la ayuda un punto (el juego se vuelve más amable).
//    - Tras perder un nivel, el siguiente intento empieza ya con ayuda.
//    - Varios aciertos limpios seguidos quitan la ayuda y, si sigue acertando, proponen
//      un desafío. Con ayuda, dos aciertos seguidos devuelven una vida perdida.
//    Así perder muchas vidas nunca llega a ser frustrante y jugar bien no aburre.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WordRunner.Learning
{
    /// <summary>Cambio de nivel de inglés al terminar una partida.</summary>
    public struct DifficultyChange
    {
        public int previousTier, newTier;
        public bool Promoted => newTier > previousTier;
        public bool Demoted => newTier < previousTier;
        public bool Changed => newTier != previousTier;
    }

    public class DifficultyDirector
    {
        private readonly DifficultyConfig _config;
        private readonly List<int> _recent;
        private int _cleanStreak, _assistedStreak;

        /// <summary>Nivel de inglés más alto DESBLOQUEADO (el que se juega con "Jugar").</summary>
        public int Tier { get; private set; }
        /// <summary>Nivel que se está jugando en esta partida (puede ser uno inferior ya desbloqueado).</summary>
        public int StageTier { get; private set; }
        /// <summary>Partidas perdidas seguidas (se reinicia al completar una).</summary>
        public int ConsecutiveFails { get; private set; }
        /// <summary>Ayuda actual: -1 desafío, 0 normal, 1..maxAssist ayuda.</summary>
        public int Assist { get; private set; }
        /// <summary>La última bajada aún no se ha recuperado (logro "Remontada").</summary>
        public bool PendingComeback { get; private set; }

        public DifficultyConfig Config => _config;
        public DifficultyRules Rules => _config.rules;
        public DifficultyTier BaseTier => _config.Get(StageTier);
        /// <summary>Vidas de la próxima partida: 3, o 5 tras varias partidas perdidas seguidas.</summary>
        public int LivesForStage => ConsecutiveFails >= Rules.extraLivesAfterFails ? Rules.extraLives : Rules.lives;
        public IReadOnlyList<int> RecentOutcomes => _recent;
        public float RecentAccuracy => _recent.Count == 0 ? 0f : (float)_recent.Average();
        public bool IsChallenge => Assist < 0;
        public bool IsAssisted => Assist > 0;
        /// <summary>Con esta ayuda el HUD muestra la primera palabra de la oración.</summary>
        public bool ShowsHint => Assist >= Rules.hintAtAssist;

        public DifficultyDirector(DifficultyConfig config, int tier = 0, List<int> recent = null, int consecutiveFails = 0, bool pendingComeback = false)
        {
            _config = config ?? DifficultyConfig.CreateDefault();
            _recent = recent ?? new List<int>();
            Tier = Mathf.Clamp(tier, 0, _config.MaxTier);
            StageTier = Tier;
            ConsecutiveFails = Mathf.Max(0, consecutiveFails);
            PendingComeback = pendingComeback;
        }

        /// <summary>
        /// El nivel con los ajustes de la ayuda actual: es lo que realmente se juega
        /// (distractores, velocidad y longitud de las oraciones).
        /// </summary>
        public DifficultyTier CurrentTier
        {
            get
            {
                var t = BaseTier;
                int a = Assist;
                if (a == 0) return t;
                float speed = Mathf.Max(0.6f, t.speed * (1f - Rules.speedPerAssist * a));
                if (a < 0)
                    return t.Adjusted(t.distractors + 1, speed, Mathf.Min(t.maxLength, t.minLength + 1), t.maxLength);
                return t.Adjusted(t.distractors - a, speed, t.minLength - (a >= 2 ? 1 : 0), Mathf.Max(t.minLength, t.maxLength - a));
            }
        }

        // ------------------------------------------------------------------
        // Partidas
        // ------------------------------------------------------------------

        /// <summary>Fija el nivel desbloqueado más alto (y lo juega). Lo usan las pruebas y las migraciones.</summary>
        public void JumpToTier(int tier)
        {
            tier = Mathf.Clamp(tier, 0, _config.MaxTier);
            if (tier != Tier) ConsecutiveFails = 0;
            Tier = tier;
            StageTier = tier;
            PendingComeback = false;
        }

        /// <summary>
        /// Prepara una partida: stageTier &lt; 0 = el nivel desbloqueado más alto; si no, uno ya
        /// desbloqueado (nunca uno bloqueado). Calcula la ayuda inicial a partir del historial.
        /// </summary>
        public void BeginStage(int stageTier = -1)
        {
            StageTier = stageTier < 0 ? Tier : Mathf.Clamp(stageTier, 0, Tier);
            _cleanStreak = 0;
            _assistedStreak = 0;
            if (ConsecutiveFails > 0) Assist = Mathf.Min(Rules.maxAssist, ConsecutiveFails * Rules.assistPerFailedStage);
            else if (_recent.Count >= Rules.challengeStreak && _recent.Skip(_recent.Count - Rules.challengeStreak).All(o => o == 1)) Assist = -1;
            else Assist = 0;
        }

        /// <summary>
        /// Nivel completado: se desbloquea el siguiente. newTier = el nivel que toca jugar ahora
        /// (el siguiente al completado).
        /// </summary>
        public DifficultyChange RegisterStageCompleted()
        {
            int played = StageTier;
            int next = Mathf.Min(_config.MaxTier, played + 1);
            ConsecutiveFails = 0;
            Tier = Mathf.Max(Tier, next);
            StageTier = next;
            return new DifficultyChange { previousTier = played, newTier = next };
        }

        /// <summary>
        /// Se perdieron todas las vidas. Si era el nivel desbloqueado más alto, se baja uno y el
        /// perdido queda bloqueado (en el primero, se reintenta). Si era un nivel inferior que se
        /// estaba repitiendo, no se pierde lo desbloqueado: se reintenta ese mismo nivel.
        /// </summary>
        public DifficultyChange RegisterStageFailed()
        {
            int played = StageTier;
            ConsecutiveFails++;
            int next = played;
            if (played >= Tier)
            {
                Tier = Mathf.Max(0, played - 1);
                next = Tier;
            }
            StageTier = next;
            var change = new DifficultyChange { previousTier = played, newTier = next };
            if (change.Demoted) PendingComeback = true;
            return change;
        }

        /// <summary>Remontada: se vuelve a subir al nivel que se había perdido.</summary>
        public bool ConsumeComeback(DifficultyChange change)
        {
            if (!change.Promoted || !PendingComeback) return false;
            PendingComeback = false;
            return true;
        }

        // ------------------------------------------------------------------
        // Oraciones (ajuste de la ayuda dentro del nivel)
        // ------------------------------------------------------------------

        /// <summary>Oración enviada mal (se pierde una vida). Devuelve true si cambió la ayuda.</summary>
        public bool RegisterMistake()
        {
            Remember(0);
            _cleanStreak = 0;
            _assistedStreak = 0;
            int before = Assist;
            Assist = Mathf.Min(Rules.maxAssist, Mathf.Max(0, Assist) + 1);
            return Assist != before;
        }

        /// <summary>
        /// Oración correcta. firstTry = sin errores ni pista. Devuelve true si cambió la ayuda.
        /// restoreLife = true cuando el jugador se gana de vuelta una vida perdida.
        /// </summary>
        public bool RegisterCorrect(bool firstTry, out bool restoreLife)
        {
            Remember(1);
            restoreLife = false;
            int before = Assist;
            if (Assist > 0)
            {
                _assistedStreak++;
                if (_assistedStreak >= Rules.mercyStreak) { restoreLife = true; _assistedStreak = 0; }
            }
            if (firstTry)
            {
                _cleanStreak++;
                if (Assist > 0) Assist--;                                       // va mejor: menos ayuda
                else if (_cleanStreak >= Rules.challengeStreak) Assist = -1;     // muy bien: desafío
            }
            else _cleanStreak = 0;
            return Assist != before;
        }

        private void Remember(int outcome)
        {
            _recent.Add(outcome);
            while (_recent.Count > Mathf.Max(1, Rules.recentWindow)) _recent.RemoveAt(0);
        }
    }
}
