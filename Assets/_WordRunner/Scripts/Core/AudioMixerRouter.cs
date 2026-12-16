// ============================================================================
// RF13 - Mezcla de audio con Audio Mixer (Resources/Audio/WordRunnerMixer.mixer).
//
// El mixer tiene tres grupos bajo Master: Music, SFX y Voice. Cada uno expone su
// volumen ("MusicVolume", "SfxVolume", "VoiceVolume") y este router los mueve con
// los deslizadores de Opciones (convirtiendo 0..1 a decibelios).
//
// También tiene tres snapshots para las TRANSICIONES SONORAS según el desempeño:
//   Normal  -> mezcla estándar
//   Tension -> tras varios errores: música más baja y apagada (filtro paso bajo)
//   Triumph -> racha de aciertos, subida de nivel o nivel completado: música brillante
// PerformanceAudio decide cuándo pasar de uno a otro (TransitionTo con fundido).
//
// Si el mixer no existiera, AudioVolumeBinder sigue aplicando el volumen a mano.
// ============================================================================
using UnityEngine;
using UnityEngine.Audio;

namespace WordRunner.Core
{
    public static class AudioMixerRouter
    {
        public const string ResourcePath = "Audio/WordRunnerMixer";
        public const string MusicParam = "MusicVolume";
        public const string SfxParam = "SfxVolume";
        public const string VoiceParam = "VoiceVolume";
        public const float MinDb = -80f;

        private static AudioMixer _mixer;
        private static bool _loaded;

        public static AudioMixer Mixer
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    _mixer = Resources.Load<AudioMixer>(ResourcePath);
                    if (_mixer != null)
                    {
                        OptionsStore.VolumesChanged += ApplyVolumes;
                        ApplyVolumes();
                    }
                }
                return _mixer;
            }
        }

        public static bool Available => Mixer != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (_mixer != null) OptionsStore.VolumesChanged -= ApplyVolumes;
            _mixer = null;
            _loaded = false;
            _sfx = null;
            CurrentSnapshot = "Normal";
        }

        /// <summary>Grupo del mixer para una categoría (null si no hay mixer).</summary>
        public static AudioMixerGroup GetGroup(AudioCategory category)
        {
            var mixer = Mixer;
            if (mixer == null) return null;
            string name = category switch { AudioCategory.Music => "Music", AudioCategory.Voice => "Voice", _ => "SFX" };
            var groups = mixer.FindMatchingGroups(name);
            foreach (var g in groups) if (g.name == name) return g;
            return groups.Length > 0 ? groups[0] : null;
        }

        /// <summary>Envía un AudioSource al grupo de su categoría. Devuelve false si no hay mixer.</summary>
        public static bool Route(AudioSource source, AudioCategory category)
        {
            if (source == null) return false;
            var group = GetGroup(category);
            if (group == null) return false;
            source.outputAudioMixerGroup = group;
            return true;
        }

        /// <summary>0..1 (deslizador) a decibelios. 0 = silencio (-80 dB), 1 = 0 dB.</summary>
        public static float LinearToDb(float linear) => linear <= 0.0001f ? MinDb : Mathf.Max(MinDb, 20f * Mathf.Log10(linear));

        public static void ApplyVolumes()
        {
            if (_mixer == null) return;
            _mixer.SetFloat(MusicParam, LinearToDb(OptionsStore.MusicVolume));
            _mixer.SetFloat(SfxParam, LinearToDb(OptionsStore.SfxVolume));
            _mixer.SetFloat(VoiceParam, LinearToDb(OptionsStore.VoiceVolume));
        }

        /// <summary>Transición a un snapshot ("Normal", "Tension", "Triumph").</summary>
        public static bool TransitionTo(string snapshot, float seconds)
        {
            var mixer = Mixer;
            var snap = mixer != null ? mixer.FindSnapshot(snapshot) : null;
            if (snap == null) return false;
            snap.TransitionTo(Mathf.Max(0.01f, seconds));
            CurrentSnapshot = snapshot;
            return true;
        }

        public static string CurrentSnapshot { get; private set; } = "Normal";

        private static AudioSource _sfx;
        private static bool _sfxRouted;

        /// <summary>Efecto suelto por el grupo SFX (sustituye a AudioSource.PlayClipAtPoint, que no pasa por el mixer).</summary>
        public static void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            if (_sfx == null)
            {
                var go = new GameObject("[SfxOneShots]");
                _sfx = go.AddComponent<AudioSource>();
                _sfx.playOnAwake = false;
                _sfx.spatialBlend = 0f;
                _sfxRouted = Route(_sfx, AudioCategory.Sfx);
            }
            _sfx.PlayOneShot(clip, volume * (_sfxRouted ? 1f : OptionsStore.SfxVolume));
        }
    }
}
