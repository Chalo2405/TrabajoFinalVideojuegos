// ============================================================================
// Trampolín: al caer sobre él, el jugador sale disparado hacia arriba (mucho más
// alto que un salto normal). Da variedad a los mapas verticales (acantilado, torre).
// El muelle se aplasta y rebota con una animación corta.
// ============================================================================
using System.Collections;
using UnityEngine;
using WordRunner.Player;

namespace WordRunner.Levels
{
    [RequireComponent(typeof(Collider2D))]
    public class Spring : MonoBehaviour
    {
        [Tooltip("Velocidad vertical con la que sale el jugador (un salto normal ronda 19). 26 = unas 6.5 casillas.")]
        [SerializeField] private float launchSpeed = 26f;
        [SerializeField] private Transform visual;
        [SerializeField] private AudioClip bounceClip;

        private float _cooldown;
        public int Bounces { get; private set; }

        public void Configure(float speed) => launchSpeed = speed;

        private void Update() { if (_cooldown > 0f) _cooldown -= Time.deltaTime; }

        private void OnTriggerEnter2D(Collider2D other) => TryLaunch(other);
        private void OnTriggerStay2D(Collider2D other) => TryLaunch(other);

        private void TryLaunch(Collider2D other)
        {
            if (_cooldown > 0f) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.Velocity.y > 0.5f) return; // solo al caer o estar encima
            _cooldown = 0.25f;
            Bounces++;
            player.ApplyKnockback(new Vector2(player.Velocity.x, launchSpeed));
            if (bounceClip != null) WordRunner.Core.AudioMixerRouter.PlaySfx(bounceClip, 0.7f);
            StopAllCoroutines();
            StartCoroutine(Squash());
        }

        private IEnumerator Squash()
        {
            var target = visual != null ? visual : transform;
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                float k = t / 0.3f;
                float y = k < 0.3f ? Mathf.Lerp(1f, 0.55f, k / 0.3f) : Mathf.Lerp(0.55f, 1f, (k - 0.3f) / 0.7f) + Mathf.Sin(k * Mathf.PI * 3f) * 0.12f * (1f - k);
                target.localScale = new Vector3(1f + (1f - y) * 0.5f, y, 1f);
                yield return null;
            }
            target.localScale = Vector3.one;
        }
    }
}
