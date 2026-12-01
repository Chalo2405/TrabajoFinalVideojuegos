// ============================================================================
// Puerta de salida: cerrada (luz roja) hasta completar las oraciones,
// luego se abre (luz verde, partículas, "pop") y al cruzarla termina el nivel.
// ============================================================================
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WordRunner.Core;
using WordRunner.Player;

namespace WordRunner.Levels
{
    [RequireComponent(typeof(Collider2D))]
    public class ExitDoor : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer doorRenderer;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Light2D doorLight;
        [SerializeField] private ParticleSystem openParticles;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openClip;

        public bool IsOpen { get; private set; }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        public void SetOpen(bool open, bool instant)
        {
            IsOpen = open;
            if (doorRenderer != null) doorRenderer.sprite = open ? openSprite : closedSprite;
            if (doorLight != null) doorLight.color = open ? WordRunnerPalette.Correct : WordRunnerPalette.Error;
            if (instant || !open) return;

            if (openParticles != null) openParticles.Play();
            if (audioSource != null && openClip != null) audioSource.PlayOneShot(openClip);
            if (doorRenderer != null) StartCoroutine(Pop(doorRenderer.transform));
        }

        private IEnumerator Pop(Transform t)
        {
            Vector3 baseScale = Vector3.one;
            yield return Tween.Scale(t, baseScale * 0.7f, baseScale, 0.45f, Ease.OutBack);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsOpen) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            if (GameManager.Instance != null) GameManager.Instance.CompleteLevel();
        }
    }
}
