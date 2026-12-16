// ============================================================================
// RF13/RF14 - Conecta un AudioSource con el volumen de las opciones.
//   - Si existe el Audio Mixer: envía el AudioSource al grupo de su categoría
//     (Music, SFX o Voice) y es el mixer quien aplica el volumen en dB.
//   - Si no existe: multiplica el volumen del AudioSource por el de las opciones.
// Respeta el volumen "base" que otro script asigne (por ejemplo, LevelLoader fija
// el de la música del nivel): si el volumen cambia desde fuera, esa es la nueva base.
// ============================================================================
using UnityEngine;

namespace WordRunner.Core
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioVolumeBinder : MonoBehaviour
    {
        [SerializeField] private AudioCategory category = AudioCategory.Sfx;

        private AudioSource _source;
        private float _baseVolume;
        private float _applied = -1f;
        private bool _routed;

        public AudioCategory Category
        {
            get => category;
            set { category = value; if (_source != null) _routed = AudioMixerRouter.Route(_source, category); }
        }

        /// <summary>El sonido pasa por el Audio Mixer.</summary>
        public bool UsesMixer => _routed;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _baseVolume = _source.volume;
            _routed = AudioMixerRouter.Route(_source, category);
        }

        private void LateUpdate()
        {
            if (_routed) return; // el mixer ya aplica el volumen de las opciones
            // Un cambio externo del volumen es la nueva base.
            if (!Mathf.Approximately(_source.volume, _applied)) _baseVolume = _source.volume;
            _applied = _baseVolume * OptionsStore.GetVolume(category);
            _source.volume = _applied;
        }

        private void OnDisable()
        {
            if (_source != null && _applied >= 0f) _source.volume = _baseVolume;
            _applied = -1f;
        }
    }
}
