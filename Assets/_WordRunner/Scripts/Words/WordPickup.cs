// ============================================================================
// Palabra recolectable en el mundo.
//   - Texto TMP coloreado por categoría gramatical (paleta oficial)
//   - Flotación suave, brillo con Light2D, partículas y sonido al recogerla
//   - Al recogerla llama a GameEvents.RaiseWordCollected
// ============================================================================
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WordRunner.Core;
using WordRunner.Player;

namespace WordRunner.Words
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class WordPickup : MonoBehaviour, IPoolable
    {
        [Header("Visual")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private TextMeshPro label;
        [SerializeField] private SpriteRenderer bubble;
        [SerializeField] private Light2D glow;
        [SerializeField] private ParticleSystem sparkles;
        [Tooltip("Margen del globo alrededor del texto (unidades).")]
        [SerializeField] private Vector2 bubblePadding = new Vector2(0.5f, 0.35f);

        [Header("Recolección")]
        [SerializeField] private ParticleSystem collectBurstPrefab;
        [SerializeField] private AudioClip collectClip;
        [SerializeField] private AudioClip rejectClip;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;

        [Header("Flotación")]
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobSpeed = 2.2f;
        private float _bobTime;

        public WordEntry Entry { get; private set; }
        public bool IsCollected { get; private set; }
        public event Action<WordPickup> Collected;

        private BoxCollider2D _collider;
        private Vector2 _home;
        private float _phase;
        private float _rejectCooldown;
        private Coroutine _anim;
        // Si la palabra aparece/reaparece encima del jugador, no se recoge hasta que él salga y vuelva a entrar.
        private bool _blockedUntilExit;
        private float _glowBase = 1f;
        // RF8: a dónde devolver la palabra al retirarla (la reserva del LevelLoader). Null = destruir.
        private Action<WordPickup> _release;

        /// <summary>RF8: indica a qué reserva devolver esta palabra cuando se retire.</summary>
        public void SetReleaseCallback(Action<WordPickup> release) => _release = release;

        // ---- IPoolable (RF8): reiniciar el estado al reutilizar el objeto ----
        public void OnTakenFromPool() { }

        public void OnReturnedToPool()
        {
            StopAllCoroutines();
            _anim = null;
            Collected = null;          // nadie debe seguir escuchando a una palabra reciclada
            Entry = null;
            IsCollected = false;
            if (visualRoot != null) { visualRoot.localPosition = Vector3.zero; visualRoot.localScale = Vector3.one; }
        }

        private void Awake()
        {
            _collider = GetComponent<BoxCollider2D>();
            _collider.isTrigger = true;
            if (visualRoot == null) visualRoot = transform;
            if (glow != null) _glowBase = glow.intensity;
            _phase = UnityEngine.Random.value * Mathf.PI * 2f;
        }

        /// <summary>Configura la palabra, su color y su posición base.</summary>
        public void Setup(WordEntry entry, Vector2 home, float appearDelay = 0f)
        {
            Entry = entry;
            IsCollected = false;
            _collider.enabled = true;
            _home = home;
            transform.position = home;
            name = $"Word_{entry.text}";
            Color c = WordRunnerPalette.ForPos(entry.pos);

            if (label != null)
            {
                label.text = entry.text;
                label.color = c;
                label.ForceMeshUpdate();
            }
            if (glow != null) glow.color = c;
            if (sparkles != null)
            {
                var main = sparkles.main;
                main.startColor = c;
            }
            FitToText();
            BlockIfPlayerOverlapping();
            PlayAppear(appearDelay);
        }

        private void BlockIfPlayerOverlapping()
        {
            int playerMask = LayerMask.GetMask("Player");
            _blockedUntilExit = playerMask != 0 &&
                                Physics2D.OverlapBox(_home, _collider.size, 0f, playerMask) != null;
        }

        /// <summary>Ajusta el globo de fondo y el collider al tamaño del texto.</summary>
        private void FitToText()
        {
            Vector2 size = new Vector2(1.5f, 0.8f);
            if (label != null)
            {
                Vector2 pref = label.GetPreferredValues(label.text);
                size = new Vector2(Mathf.Max(pref.x, 0.6f), Mathf.Max(pref.y, 0.5f)) + bubblePadding;
            }
            if (bubble != null)
            {
                bubble.drawMode = SpriteDrawMode.Sliced;
                bubble.size = size;
            }
            _collider.size = size + new Vector2(0.2f, 0.2f);
            _collider.offset = Vector2.zero;
        }

        private void Update()
        {
            if (IsCollected) return;
            // Flotación alrededor de la posición base. RF6: con más nivel de inglés las palabras
            // flotan más rápido y además se desplazan de lado (cuesta más atraparlas).
            float speed = WorldSpeed.Multiplier;
            _bobTime += Time.deltaTime * speed;
            float y = Mathf.Sin(_bobTime * bobSpeed + _phase) * bobAmplitude * Mathf.Max(1f, speed);
            float x = Mathf.Sin(_bobTime * bobSpeed * 0.55f + _phase * 1.7f) * Mathf.Clamp01(speed - 1f) * 0.6f;
            transform.position = _home + new Vector2(x, y);
            if (glow != null) glow.intensity = _glowBase * (1f + Mathf.Sin(_bobTime * bobSpeed * 1.3f + _phase) * 0.15f);
            if (_rejectCooldown > 0f) _rejectCooldown -= Time.deltaTime;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null) _blockedUntilExit = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsCollected || Entry == null || _blockedUntilExit) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;

            var builder = SentenceBuilder.Active;
            if (builder != null && !builder.CanAccept)
            {
                Reject();
                return;
            }
            Collect();
        }

        private void Collect()
        {
            IsCollected = true;
            Collected?.Invoke(this);
            GameEvents.RaiseWordCollected(Entry);

            // RF8: el estallido sale de una reserva de partículas, no de Instantiate.
            ParticlePool.Play(collectBurstPrefab, transform.position, WordRunnerPalette.ForPos(Entry.pos));
            AudioMixerRouter.PlaySfx(collectClip, sfxVolume); // RF13: por el grupo SFX del mixer

            StartAnim(CollectRoutine());
        }

        private void Reject()
        {
            if (_rejectCooldown > 0f) return;
            _rejectCooldown = 0.6f;
            AudioMixerRouter.PlaySfx(rejectClip, sfxVolume * 0.6f);
            StartAnim(ShakeRoutine());
        }

        /// <summary>Devuelve la palabra al mundo (descartada o tras fallar la oración).</summary>
        public void Respawn()
        {
            if (this == null) return;
            gameObject.SetActive(true);
            IsCollected = false;
            transform.position = _home;
            BlockIfPlayerOverlapping();
            _collider.enabled = true;
            PlayAppear(0.05f);
        }

        /// <summary>Retira la palabra definitivamente (fin de la oleada).</summary>
        public void Despawn(bool animated)
        {
            if (this == null) return;
            if (!animated || !gameObject.activeInHierarchy) { ReleaseOrDestroy(); return; }
            IsCollected = true;
            _collider.enabled = false;
            StartAnim(DespawnRoutine());
        }

        /// <summary>RF8: vuelve a la reserva si tiene una; si no, se destruye.</summary>
        private void ReleaseOrDestroy()
        {
            if (_release != null) _release(this);
            else Destroy(gameObject);
        }

        // ------------------------------------------------------------------
        // Animaciones ("juice")
        // ------------------------------------------------------------------
        private void PlayAppear(float delay)
        {
            if (!gameObject.activeInHierarchy) return;
            StartAnim(AppearRoutine(delay));
        }

        private void StartAnim(IEnumerator routine)
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(routine);
        }

        private IEnumerator AppearRoutine(float delay)
        {
            visualRoot.localScale = Vector3.zero;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            yield return Tween.Scale(visualRoot, Vector3.zero, Vector3.one, 0.35f, Ease.OutBack);
        }

        private IEnumerator CollectRoutine()
        {
            _collider.enabled = false;
            yield return Tween.Scale(visualRoot, Vector3.one, Vector3.one * 1.35f, 0.08f, Ease.OutQuad);
            yield return Tween.Scale(visualRoot, Vector3.one * 1.35f, Vector3.zero, 0.16f, Ease.InBack);
            gameObject.SetActive(false);
        }

        private IEnumerator DespawnRoutine()
        {
            yield return Tween.Scale(visualRoot, visualRoot.localScale, Vector3.zero, 0.25f, Ease.InBack);
            ReleaseOrDestroy();
        }

        private IEnumerator ShakeRoutine()
        {
            Vector3 start = visualRoot.localPosition;
            yield return Tween.Run(0.3f, Ease.Linear, k =>
            {
                float offset = Mathf.Sin(k * Mathf.PI * 6f) * 0.12f * (1f - k);
                visualRoot.localPosition = start + new Vector3(offset, 0f, 0f);
            });
            visualRoot.localPosition = start;
        }
    }
}
