// ============================================================================
// RF14 - Aplica el volumen de las opciones (música, efectos o voz) a un AudioSource
// mientras no exista el Audio Mixer. Respeta el volumen "base" que otro script
// asigne (por ejemplo, LevelLoader fija el de la música del nivel): si el volumen
// del AudioSource cambia desde fuera, ese valor pasa a ser la nueva base.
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

        public AudioCategory Category { get => category; set => category = value; }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _baseVolume = _source.volume;
        }

        private void LateUpdate()
        {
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
