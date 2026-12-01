// ============================================================================
// Recibe golpes de obstáculos y devuelve al jugador al último checkpoint.
// Flujo: golpe -> RaisePlayerDamaged -> retroceso -> fundido -> checkpoint
//        -> parpadeo de invulnerabilidad.
// ============================================================================
using System.Collections;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float blinkInterval = 0.08f;

        private PlayerController _controller;
        private Vector2 _respawnPoint;
        private bool _busy;
        private float _invulnerableUntil;

        public bool IsInvulnerable => _busy || Time.time < _invulnerableUntil;
        public Vector2 RespawnPoint => _respawnPoint;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            _respawnPoint = transform.position;
        }

        /// <summary>Lo llaman los Checkpoint al cruzarlos.</summary>
        public void SetRespawnPoint(Vector2 point) => _respawnPoint = point;

        /// <summary>Lo llaman los obstáculos. 'source' sirve para calcular el retroceso.</summary>
        public void TakeHit(Vector2 source, bool instant = false)
        {
            if (IsInvulnerable) return;
            StartCoroutine(HitRoutine(source, instant));
        }

        private IEnumerator HitRoutine(Vector2 source, bool instant)
        {
            _busy = true;
            GameEvents.RaisePlayerDamaged();
            _controller.SetControlLock(true);

            var cfg = _controller.Config;
            if (!instant)
            {
                float dir = Mathf.Sign(transform.position.x - source.x);
                if (dir == 0f) dir = -_controller.FacingDirection;
                _controller.ApplyKnockback(new Vector2(cfg.hurtKnockback.x * dir, cfg.hurtKnockback.y));
                yield return new WaitForSeconds(cfg.hurtStunTime);
            }

            // Fundido corto (si existe ScreenFader) y vuelta al checkpoint.
            yield return ScreenFader.FadeOut(0.2f);
            _controller.TeleportTo(_respawnPoint);
            yield return ScreenFader.FadeIn(0.25f);

            _controller.SetControlLock(false);
            _busy = false;
            _invulnerableUntil = Time.time + cfg.invulnerableTime;

            // Parpadeo mientras dura la invulnerabilidad.
            while (Time.time < _invulnerableUntil)
            {
                if (spriteRenderer != null) spriteRenderer.enabled = !spriteRenderer.enabled;
                yield return new WaitForSeconds(blinkInterval);
            }
            if (spriteRenderer != null) spriteRenderer.enabled = true;
        }
    }
}
