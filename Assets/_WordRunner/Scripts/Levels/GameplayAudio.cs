// ============================================================================
// Efectos de sonido del bucle de juego, reaccionando SOLO a GameEvents.
// (Cuando se añada el Audio Mixer basta con asignar el output del AudioSource.)
// ============================================================================
using UnityEngine;
using WordRunner.Core;
using WordRunner.Player;

namespace WordRunner.Levels
{
    [RequireComponent(typeof(AudioSource))]
    public class GameplayAudio : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private AudioClip jumpClip;
        [SerializeField] private AudioClip discardClip;
        [SerializeField] private AudioClip correctClip;
        [SerializeField] private AudioClip wrongClip;
        [SerializeField] private AudioClip hurtClip;
        [SerializeField] private AudioClip levelCompleteClip;

        private AudioSource _source;

        private void Awake() => _source = GetComponent<AudioSource>();

        private void OnEnable()
        {
            GameEvents.WordDiscarded += OnDiscarded;
            GameEvents.SentenceAnalyzed += OnAnalyzed;
            GameEvents.PlayerDamaged += OnDamaged;
            GameEvents.LevelCompleted += OnLevelCompleted;
            if (player != null) player.Jumped += OnJumped;
        }

        private void OnDisable()
        {
            GameEvents.WordDiscarded -= OnDiscarded;
            GameEvents.SentenceAnalyzed -= OnAnalyzed;
            GameEvents.PlayerDamaged -= OnDamaged;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            if (player != null) player.Jumped -= OnJumped;
        }

        private void OnJumped() => Play(jumpClip, 0.5f, Random.Range(0.95f, 1.08f));
        private void OnDiscarded(WordEntry _) => Play(discardClip, 0.7f);
        private void OnAnalyzed(SentenceAnalysisResult r) => Play(r.isCorrect ? correctClip : wrongClip, 0.9f);
        private void OnDamaged() => Play(hurtClip, 0.8f);
        private void OnLevelCompleted(LevelResult _) => Play(levelCompleteClip, 1f);

        private void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            if (clip == null) return;
            _source.pitch = pitch;
            _source.PlayOneShot(clip, volume);
        }
    }
}
