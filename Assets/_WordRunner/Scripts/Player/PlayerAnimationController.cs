// ============================================================================
// Puente entre PlayerController y el Animator (separación de responsabilidades).
// - Envía parámetros a la máquina de estados (Idle, Run, Jump, Fall, Land, Hurt)
// - Squash & stretch procedural en el hijo "Visual"
// - Partículas de polvo al correr, saltar y aterrizar
// ============================================================================
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimationController : MonoBehaviour
    {
        // Nombres de parámetros del Animator (hash para no crear strings cada frame)
        public static readonly int SpeedHash    = Animator.StringToHash("Speed");
        public static readonly int VelYHash     = Animator.StringToHash("VelY");
        public static readonly int GroundedHash = Animator.StringToHash("Grounded");
        public static readonly int LandHash     = Animator.StringToHash("Land");
        public static readonly int HurtHash     = Animator.StringToHash("Hurt");

        [Header("Referencias")]
        [SerializeField] private Animator animator;
        [Tooltip("Hijo que contiene el SpriteRenderer. Se escala para squash & stretch y se voltea.")]
        [SerializeField] private Transform visual;
        [SerializeField] private ParticleSystem dustParticles;

        [Header("Squash & Stretch")]
        [SerializeField] private Vector2 jumpStretch = new Vector2(0.75f, 1.3f);
        [SerializeField] private Vector2 landSquash = new Vector2(1.35f, 0.7f);
        [Tooltip("Velocidad con la que la escala vuelve a (1,1).")]
        [SerializeField] private float scaleRecoverSpeed = 12f;
        [Tooltip("Velocidad de caída mínima para que el aterrizaje cuente como 'fuerte'.")]
        [SerializeField] private float hardLandingSpeed = 6f;

        [Header("Polvo al correr")]
        [SerializeField] private float runDustInterval = 0.18f;

        private PlayerController _controller;
        private Vector2 _scale = Vector2.one;
        private float _runDustTimer;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (visual == null && animator != null) visual = animator.transform;
        }

        private void OnEnable()
        {
            _controller.Jumped += OnJumped;
            _controller.Landed += OnLanded;
            GameEvents.PlayerDamaged += OnDamaged;
        }

        private void OnDisable()
        {
            _controller.Jumped -= OnJumped;
            _controller.Landed -= OnLanded;
            GameEvents.PlayerDamaged -= OnDamaged;
        }

        private void Update()
        {
            // --- Parámetros del Animator ---
            if (animator != null)
            {
                animator.SetFloat(SpeedHash, Mathf.Abs(_controller.MoveInput));
                animator.SetFloat(VelYHash, _controller.Velocity.y);
                animator.SetBool(GroundedHash, _controller.IsGrounded);
            }

            // --- Recuperar escala y voltear según dirección ---
            _scale = Vector2.Lerp(_scale, Vector2.one, scaleRecoverSpeed * Time.deltaTime);
            if (visual != null)
                visual.localScale = new Vector3(_scale.x * _controller.FacingDirection, _scale.y, 1f);

            // --- Polvo mientras corre ---
            if (_controller.IsGrounded && Mathf.Abs(_controller.MoveInput) > 0.1f)
            {
                _runDustTimer -= Time.deltaTime;
                if (_runDustTimer <= 0f)
                {
                    EmitDust(2);
                    _runDustTimer = runDustInterval;
                }
            }
        }

        private void OnJumped()
        {
            _scale = jumpStretch;
            EmitDust(6);
        }

        private void OnLanded(float impactSpeed)
        {
            // Squash proporcional a la fuerza del impacto.
            float k = Mathf.Clamp01(impactSpeed / hardLandingSpeed);
            _scale = Vector2.Lerp(Vector2.one, landSquash, k);
            if (animator != null && k > 0.3f) animator.SetTrigger(LandHash);
            EmitDust(Mathf.RoundToInt(Mathf.Lerp(3, 10, k)));
        }

        private void OnDamaged()
        {
            if (animator != null) animator.SetTrigger(HurtHash);
            _scale = new Vector2(1.3f, 0.75f);
        }

        private void EmitDust(int count)
        {
            if (dustParticles != null) dustParticles.Emit(count);
        }
    }
}
