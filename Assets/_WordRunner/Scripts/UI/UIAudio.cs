// ============================================================================
// RF14 - Sonidos de la interfaz (mover el foco, confirmar, volver...).
// Un AudioSource persistente propio; respeta el volumen de efectos de las opciones.
// ============================================================================
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class UIAudio
    {
        private static AudioSource _source;
        private static bool _routed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _source = null;

        public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            if (_source == null)
            {
                var go = new GameObject("[UIAudio]");
                Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
                _source.ignoreListenerPause = true; // suena también con el juego en pausa
                _routed = AudioMixerRouter.Route(_source, AudioCategory.Sfx); // RF13: grupo SFX del mixer
            }
            _source.pitch = pitch;
            // Con mixer el volumen de efectos lo aplica el grupo SFX; sin él, se multiplica aquí.
            _source.PlayOneShot(clip, volume * UITheme.Current.volume * (_routed ? 1f : OptionsStore.SfxVolume));
        }

        public static void PlayMove() => Play(UITheme.Current.moveClip, 0.5f);
        public static void PlayConfirm() => Play(UITheme.Current.confirmClip, 0.8f);
        public static void PlayBack() => Play(UITheme.Current.backClip, 0.7f);
        public static void PlayStar(int index) => Play(UITheme.Current.starClip, 0.9f, 1f + index * 0.12f);
        public static void PlayCoin() => Play(UITheme.Current.coinClip, 0.6f, Random.Range(0.95f, 1.1f));
        public static void PlayLevelUp() => Play(UITheme.Current.levelUpClip, 1f);
    }
}
