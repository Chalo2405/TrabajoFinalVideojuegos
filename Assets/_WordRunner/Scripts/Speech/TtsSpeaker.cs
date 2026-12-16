// ============================================================================
// RF10 - Voz (TTS) con resaltado sincronizado de la palabra que suena.
//
// Los audios se generan con Tools/GenerateTts.ps1 (voz inglesa de Windows) y se
// guardan en Resources/TTS junto con timings.json: el segundo exacto en que empieza
// cada palabra dentro de la oración. Mientras suena la oración, este componente
// publica WordSpoken(índice) en ese instante y el HUD resalta el chip.
//
//   - Al recoger una palabra   -> se pronuncia la palabra.
//   - Oración correcta         -> se lee la oración completa resaltando cada palabra.
//   - Acción "Escuchar" (T / L1) -> lee la oración objetivo como pista (resalta las casillas).
// Si una oración no tuviera audio propio, se encadenan los audios de sus palabras.
//
// La voz sale por el grupo "Voice" del Audio Mixer (RF13).
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Words;

namespace WordRunner.Speech
{
    public class TtsSpeaker : MonoBehaviour
    {
        public static TtsSpeaker Instance { get; private set; }

        /// <summary>Hay una oración sonando (el juego espera a que termine antes de la siguiente).</summary>
        public static bool IsSpeaking => Instance != null && Instance._sentenceRoutine != null;

        /// <summary>Se publica cuando empieza a sonar la palabra 'index' de la oración. -1 = terminó.</summary>
        public static event Action<SentenceEntry, int> WordSpoken;
        /// <summary>Empieza a leerse una oración (hint = la pidió el jugador con "Escuchar").</summary>
        public static event Action<SentenceEntry, bool> SentenceStarted;

        public const string ResourceFolder = "TTS";

        private class SentenceTiming { public string text; public float duration; public float[] wordStarts; }
        private class TimingFile { public string voice; public Dictionary<string, float> words; public Dictionary<string, SentenceTiming> sentences; }

        private static TimingFile _timings;
        private AudioSource _source;
        private Coroutine _sentenceRoutine;
        private readonly Dictionary<string, AudioClip> _cache = new();

        public SentenceEntry SpeakingSentence { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; WordSpoken = null; SentenceStarted = null; _timings = null; }

        /// <summary>Crea el altavoz si aún no existe (lo llama el juego al empezar).</summary>
        public static TtsSpeaker Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("TtsSpeaker");
            return go.AddComponent<TtsSpeaker>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            var binder = gameObject.AddComponent<AudioVolumeBinder>();
            binder.Category = AudioCategory.Voice;
            LoadTimings();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable()
        {
            GameEvents.WordCollected += OnWordCollected;
            GameEvents.SentenceAnalyzed += OnSentenceAnalyzed;
            GameEvents.TargetSentenceChanged += OnTargetChanged;
        }

        private void OnDisable()
        {
            GameEvents.WordCollected -= OnWordCollected;
            GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;
            GameEvents.TargetSentenceChanged -= OnTargetChanged;
        }

        private void Update()
        {
            var listen = InputHub.Listen;
            if (listen != null && listen.WasPressedThisFrame() && SentenceBuilder.Active != null && SentenceBuilder.Active.Target != null)
            {
                Learning.LearningDirector.Instance?.NotifyHintUsed();
                SpeakSentence(SentenceBuilder.Active.Target, hint: true);
            }
        }

        // ------------------------------------------------------------------
        // Eventos del juego
        // ------------------------------------------------------------------
        private void OnWordCollected(WordEntry word)
        {
            if (!IsSpeaking) SpeakWord(word);
        }

        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            if (result != null && result.isCorrect && result.target != null) SpeakSentence(result.target, hint: false);
        }

        private void OnTargetChanged(SentenceEntry sentence)
        {
            // Una pista en curso de la oración anterior ya no sirve.
            if (SpeakingSentence != null && SpeakingSentence != sentence && _hint) Stop();
        }

        // ------------------------------------------------------------------
        // API
        // ------------------------------------------------------------------
        public bool SpeakWord(WordEntry word)
        {
            if (word == null) return false;
            var clip = Clip($"words/{word.id}");
            if (clip == null) return false;
            _source.Stop();
            _source.clip = clip;
            _source.Play();
            return true;
        }

        private bool _hint;

        public bool SpeakSentence(SentenceEntry sentence, bool hint)
        {
            if (sentence == null) return false;
            Stop();
            _hint = hint;
            SpeakingSentence = sentence;
            _sentenceRoutine = StartCoroutine(SentenceRoutine(sentence, hint));
            return true;
        }

        public void Stop()
        {
            if (_sentenceRoutine != null) StopCoroutine(_sentenceRoutine);
            _sentenceRoutine = null;
            if (SpeakingSentence != null) WordSpoken?.Invoke(SpeakingSentence, -1);
            SpeakingSentence = null;
            if (_source != null) _source.Stop();
        }

        /// <summary>Instantes de inicio de cada palabra (para pruebas y para el HUD).</summary>
        public static float[] WordStarts(string sentenceId)
        {
            LoadTimings();
            return _timings?.sentences != null && _timings.sentences.TryGetValue(sentenceId, out var t) ? t.wordStarts : null;
        }

        public static bool HasAudio(string sentenceId) => Resources.Load<AudioClip>($"{ResourceFolder}/sentences/{sentenceId}") != null;

        // ------------------------------------------------------------------
        private IEnumerator SentenceRoutine(SentenceEntry sentence, bool hint)
        {
            // Tras un acierto se deja terminar la animación de los chips antes de leer.
            if (!hint) yield return new WaitForSecondsRealtime(0.45f);
            SentenceStarted?.Invoke(sentence, hint);
            var clip = Clip($"sentences/{sentence.id}");
            float[] starts = WordStarts(sentence.id);

            if (clip != null && starts != null && starts.Length == sentence.wordIds.Length)
            {
                _source.Stop();
                _source.clip = clip;
                _source.Play();
                float t = 0f;
                for (int i = 0; i < starts.Length; i++)
                {
                    while (t < starts[i]) { t += Time.unscaledDeltaTime; yield return null; }
                    WordSpoken?.Invoke(sentence, i);
                }
                // La última palabra y un pequeño margen (los WAV traen silencio al final).
                float end = Mathf.Min(clip.length, starts[starts.Length - 1] + 0.55f);
                while (t < end) { t += Time.unscaledDeltaTime; yield return null; }
            }
            else
            {
                // Sin audio de la oración: se encadenan las palabras sueltas.
                for (int i = 0; i < sentence.wordIds.Length; i++)
                {
                    var wordClip = Clip($"words/{sentence.wordIds[i]}");
                    WordSpoken?.Invoke(sentence, i);
                    if (wordClip == null) { yield return new WaitForSecondsRealtime(0.35f); continue; }
                    _source.Stop();
                    _source.clip = wordClip;
                    _source.Play();
                    yield return new WaitForSecondsRealtime(Mathf.Min(wordClip.length, 0.6f));
                }
            }

            _sentenceRoutine = null;
            WordSpoken?.Invoke(sentence, -1);
            SpeakingSentence = null;
            if (!hint) Learning.LearningDirector.Instance?.NotifySentenceHeard();
        }

        private AudioClip Clip(string path)
        {
            if (_cache.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>($"{ResourceFolder}/{path}");
            _cache[path] = c;
            return c;
        }

        private static void LoadTimings()
        {
            if (_timings != null) return;
            var text = Resources.Load<TextAsset>($"{ResourceFolder}/timings");
            if (text == null) { _timings = new TimingFile(); return; }
            try { _timings = JsonConvert.DeserializeObject<TimingFile>(text.text) ?? new TimingFile(); }
            catch (Exception e) { Debug.LogWarning($"[TTS] timings.json no es válido: {e.Message}"); _timings = new TimingFile(); }
        }
    }
}
