// ============================================================================
// RF13 - Transiciones sonoras según el desempeño (snapshots del Audio Mixer).
//   - 2 errores seguidos            -> "Tension" (música más baja y apagada)
//   - acierto                       -> vuelve a "Normal"
//   - 3 aciertos seguidos o subida  -> "Triumph" unos segundos (música brillante)
//   - bajada de nivel               -> "Tension" unos segundos
//   - nivel completado              -> "Triumph"
//   - sin vidas                     -> "Tension"
// PATRÓN OBSERVER: escucha SentenceAnalyzed, DifficultyChanged y LevelCompleted.
// ============================================================================
using System.Collections;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Levels
{
    public class PerformanceAudio : MonoBehaviour
    {
        public const string Normal = "Normal", Tension = "Tension", Triumph = "Triumph";

        [SerializeField] private int errorsForTension = 2;
        [SerializeField] private int streakForTriumph = 3;
        [SerializeField] private float triumphSeconds = 3.5f;

        private int _errorStreak, _correctStreak;
        private Coroutine _back;

        /// <summary>Snapshot pedido por última vez (para pruebas y depuración).</summary>
        public string Current { get; private set; } = Normal;

        private void OnEnable()
        {
            GameEvents.SentenceAnalyzed += OnSentenceAnalyzed;
            GameEvents.DifficultyChanged += OnDifficultyChanged;
            GameEvents.LevelCompleted += OnLevelCompleted;
            GameEvents.LevelFailed += OnLevelFailed;
            Go(Normal, 0.01f);
        }

        private void OnDisable()
        {
            GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;
            GameEvents.DifficultyChanged -= OnDifficultyChanged;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GameEvents.LevelFailed -= OnLevelFailed;
            AudioMixerRouter.TransitionTo(Normal, 0.01f); // al salir de la partida, mezcla estándar
        }

        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            if (result == null) return;
            if (result.isCorrect)
            {
                _errorStreak = 0;
                _correctStreak++;
                if (_correctStreak >= streakForTriumph && _correctStreak % streakForTriumph == 0) Pulse(Triumph);
                else if (Current == Tension) Go(Normal, 1.2f);
            }
            else
            {
                _correctStreak = 0;
                _errorStreak++;
                if (_errorStreak >= errorsForTension)
                {
                    if (_back != null) { StopCoroutine(_back); _back = null; }
                    Go(Tension, 0.8f);
                }
            }
        }

        private void OnDifficultyChanged(int from, int to)
        {
            if (to > from) Pulse(Triumph);
            else { Go(Tension, 0.6f); BackToNormalLater(triumphSeconds); }
        }

        private void OnLevelCompleted(LevelResult _) => Go(Triumph, 0.5f);
        private void OnLevelFailed(LevelResult _) => Go(Tension, 0.4f);

        private void Pulse(string snapshot)
        {
            Go(snapshot, 0.4f);
            BackToNormalLater(triumphSeconds);
        }

        private void BackToNormalLater(float seconds)
        {
            if (_back != null) StopCoroutine(_back);
            _back = StartCoroutine(BackRoutine(seconds));
        }

        private IEnumerator BackRoutine(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            _back = null;
            if (_errorStreak < errorsForTension) Go(Normal, 1.5f);
        }

        private void Go(string snapshot, float seconds)
        {
            Current = snapshot;
            AudioMixerRouter.TransitionTo(snapshot, seconds);
        }
    }
}
