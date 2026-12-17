// ============================================================================
// Checkpoint: al cruzarlo se convierte en el punto de reaparición del jugador.
// Cuenta SIEMPRE la última bandera tocada, aunque ya estuviera activa: al volver atrás
// por una palabra, una caída no devuelve al jugador a una bandera lejana.
// ============================================================================
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WordRunner.Core;
using WordRunner.Player;

namespace WordRunner.Levels
{
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer flagRenderer;
        [SerializeField] private Sprite inactiveSprite;
        [SerializeField] private Sprite activeSprite;
        [SerializeField] private Light2D flagLight;
        [SerializeField] private ParticleSystem activateParticles;
        [Tooltip("Desplazamiento del punto de reaparición respecto al checkpoint.")]
        [SerializeField] private Vector2 respawnOffset = new Vector2(0f, 0.1f);

        public bool IsActive { get; private set; }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void Start()
        {
            if (flagRenderer != null && inactiveSprite != null) flagRenderer.sprite = inactiveSprite;
            if (flagLight != null) flagLight.enabled = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;

            health.SetRespawnPoint((Vector2)transform.position + respawnOffset);
            if (IsActive) return; // la bandera ya está izada: solo se actualiza el punto de reaparición
            IsActive = true;
            if (flagRenderer != null && activeSprite != null) flagRenderer.sprite = activeSprite;
            if (flagLight != null) flagLight.enabled = true;
            if (activateParticles != null) activateParticles.Play();
            if (flagRenderer != null) StartCoroutine(Tween.Scale(flagRenderer.transform, new Vector3(0.6f, 1.4f, 1f), Vector3.one, 0.4f, Ease.OutBack));
        }
    }
}
