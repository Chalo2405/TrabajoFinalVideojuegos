// ============================================================================
// Obstáculo dañino (pinchos, zona de caída). Al tocarlo el jugador recibe daño
// (PlayerHealth lanza RaisePlayerDamaged) y vuelve al último checkpoint.
// ============================================================================
using UnityEngine;
using WordRunner.Player;

namespace WordRunner.Levels
{
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        [Tooltip("True para zonas de caída: sin retroceso, reaparición inmediata.")]
        [SerializeField] private bool instantRespawn;

        private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
        // Stay: si el jugador sigue encima al terminar la invulnerabilidad, vuelve a recibir daño.
        private void OnTriggerStay2D(Collider2D other) => TryHit(other);
        private void OnCollisionEnter2D(Collision2D collision) => TryHit(collision.collider);

        private void TryHit(Collider2D other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsInvulnerable) return;
            health.TakeHit(transform.position, instantRespawn);
        }
    }
}
