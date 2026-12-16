// ============================================================================
// RF1 - Control de plataformas con Rigidbody2D.
// - Aceleración / desaceleración horizontal
// - Jump buffer, coyote time, salto variable, multiplicador de caída
// - Ground check por LayerMask (con soporte de plataformas móviles)
// Toda la configuración vive en PlayerMovementConfig (ScriptableObject).
// La animación NO se gestiona aquí: PlayerAnimationController lee el estado.
// ============================================================================
using System;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig config;

        // ---- Estado público de solo lectura (lo usa la animación) ----
        public bool IsGrounded { get; private set; }
        public Vector2 Velocity => _rb.linearVelocity;
        public float MoveInput { get; private set; }
        public int FacingDirection { get; private set; } = 1;
        public bool ControlEnabled => _controlLocks == 0;
        public PlayerMovementConfig Config => config;

        // ---- Eventos locales (solo para componentes del propio jugador) ----
        public event Action Jumped;
        public event Action<float> Landed; // velocidad de impacto (positiva)

        private Rigidbody2D _rb;
        private float _lastGroundedTime = -999f;
        private float _lastJumpPressedTime = -999f;
        private bool _isJumping;          // subiendo por un salto (para el corte de salto)
        private bool _jumpHeld;
        private int _controlLocks;        // contador: pausa, daño, fin de nivel...
        private Rigidbody2D _groundBody;  // plataforma móvil bajo los pies
        private float _previousFallSpeed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f; // la gravedad se aplica manualmente para poder variarla
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (config == null)
            {
                Debug.LogWarning("[PlayerController] Falta PlayerMovementConfig; se usan valores por defecto.");
                config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            }
        }

        private void OnEnable()
        {
            GameEvents.PauseToggled += OnPauseToggled;
            GameEvents.LevelCompleted += OnLevelCompleted;
            GameEvents.EditModeChanged += OnEditModeChanged;
        }

        private void OnDisable()
        {
            GameEvents.PauseToggled -= OnPauseToggled;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GameEvents.EditModeChanged -= OnEditModeChanged;
        }

        // En el modo editor de la oración el jugador se queda quieto (A / D mueven palabras).
        private void OnEditModeChanged(bool editing) => SetControlLock(editing);

        private void OnPauseToggled(bool paused) => SetControlLock(paused);
        private void OnLevelCompleted(LevelResult _) => SetControlLock(true);

        /// <summary>Bloquea (true) o libera (false) el control. Es acumulativo.</summary>
        public void SetControlLock(bool locked)
        {
            _controlLocks = Mathf.Max(0, _controlLocks + (locked ? 1 : -1));
            if (!ControlEnabled) { MoveInput = 0f; _jumpHeld = false; }
        }

        // ------------------------------------------------------------------
        // Update: leer input (se hace por frame para no perder pulsaciones)
        // ------------------------------------------------------------------
        private void Update()
        {
            if (!ControlEnabled) return;

            var move = InputHub.Move;
            var jump = InputHub.Jump;
            if (move == null || jump == null) return;

            float x = move.ReadValue<Vector2>().x;
            MoveInput = Mathf.Abs(x) < 0.2f ? 0f : Mathf.Sign(x) * Mathf.Clamp01(Mathf.Abs(x));
            if (MoveInput != 0f) FacingDirection = MoveInput > 0f ? 1 : -1;

            if (jump.WasPressedThisFrame()) _lastJumpPressedTime = Time.time;
            _jumpHeld = jump.IsPressed();
        }

        // ------------------------------------------------------------------
        // FixedUpdate: física
        // ------------------------------------------------------------------
        private void FixedUpdate()
        {
            bool wasGrounded = IsGrounded;
            CheckGround();

            if (IsGrounded)
            {
                _lastGroundedTime = Time.time;
                if (!wasGrounded && _rb.linearVelocity.y <= 0.01f)
                {
                    _isJumping = false;
                    Landed?.Invoke(_previousFallSpeed);
                }
            }

            Vector2 v = _rb.linearVelocity;
            Vector2 groundVel = _groundBody != null ? _groundBody.linearVelocity : Vector2.zero;

            // --- Horizontal: acelerar hacia la velocidad objetivo ---
            float target = MoveInput * config.maxRunSpeed + groundVel.x;
            bool accelerating = Mathf.Abs(MoveInput) > 0.01f;
            float rate = IsGrounded
                ? (accelerating ? config.groundAcceleration : config.groundDeceleration)
                : (accelerating ? config.airAcceleration : config.airDeceleration);
            // Giro rápido: si el input va contra la velocidad actual, acelerar más.
            if (accelerating && Mathf.Sign(MoveInput) != Mathf.Sign(v.x - groundVel.x) && Mathf.Abs(v.x - groundVel.x) > 0.1f)
                rate *= config.turnBoost;
            v.x = Mathf.MoveTowards(v.x, target, rate * Time.fixedDeltaTime);

            // --- Salto con buffer + coyote time ---
            bool buffered = Time.time - _lastJumpPressedTime <= config.jumpBuffer;
            bool coyote = Time.time - _lastGroundedTime <= config.coyoteTime;
            if (ControlEnabled && buffered && coyote && !_isJumping)
            {
                v.y = config.JumpVelocity + Mathf.Max(0f, groundVel.y);
                _isJumping = true;
                _lastJumpPressedTime = -999f; // consumir el buffer
                _lastGroundedTime = -999f;    // consumir el coyote
                IsGrounded = false;
                Jumped?.Invoke();
            }

            // --- Salto variable: al soltar el botón mientras sube, se corta ---
            if (_isJumping && !_jumpHeld && v.y > 0f)
            {
                v.y *= config.jumpCutMultiplier;
                _isJumping = false;
            }

            // --- Gravedad manual con multiplicadores ---
            if (IsGrounded && !_isJumping)
            {
                // Pegarse al suelo / plataforma móvil.
                v.y = Mathf.Min(v.y, groundVel.y);
            }
            else
            {
                float g = config.Gravity;
                if (v.y < 0f) g *= config.fallGravityMultiplier;
                else if (Mathf.Abs(v.y) < config.apexThreshold && _jumpHeld) g *= config.apexGravityMultiplier;
                v.y -= g * Time.fixedDeltaTime;
                v.y = Mathf.Max(v.y, -config.maxFallSpeed);
            }

            if (v.y < 0f) _previousFallSpeed = -v.y;
            _rb.linearVelocity = v;
        }

        /// <summary>Ancho máximo de la caja de suelo (algo menos que la cápsula de 0.62).</summary>
        public const float MaxGroundCheckWidth = 0.5f;

        /// <summary>Detecta el suelo con una caja bajo los pies, filtrada por LayerMask.</summary>
        private void CheckGround()
        {
            Vector2 center = (Vector2)transform.position + config.groundCheckOffset;
            // La caja nunca es más ancha que el cuerpo: así una pared no cuenta como suelo (sin escalar paredes).
            var size = new Vector2(Mathf.Min(config.groundCheckSize.x, MaxGroundCheckWidth), config.groundCheckSize.y);
            Collider2D hit = Physics2D.OverlapBox(center, size, 0f, config.groundLayers);
            Rigidbody2D body = hit != null ? hit.attachedRigidbody : null;
            bool movingGround = body != null && body.bodyType == RigidbodyType2D.Kinematic;
            float groundVelY = movingGround ? body.linearVelocity.y : 0f;
            // Si subimos más rápido que el suelo (p. ej. atravesando una plataforma one-way) no hay suelo.
            IsGrounded = hit != null && _rb.linearVelocity.y <= groundVelY + 0.1f;
            _groundBody = IsGrounded && movingGround ? body : null;
        }

        /// <summary>Aplica un impulso externo (p. ej. retroceso al recibir daño).</summary>
        public void ApplyKnockback(Vector2 velocity)
        {
            _isJumping = false;
            _rb.linearVelocity = velocity;
        }

        /// <summary>Teletransporta al jugador (checkpoints) y limpia su estado.</summary>
        public void TeleportTo(Vector2 position)
        {
            _rb.position = position;
            transform.position = position;
            _rb.linearVelocity = Vector2.zero;
            _isJumping = false;
            _lastJumpPressedTime = -999f;
        }

        private void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = IsGrounded ? Color.green : Color.red;
            Gizmos.DrawWireCube((Vector2)transform.position + config.groundCheckOffset, config.groundCheckSize);
        }
    }
}
