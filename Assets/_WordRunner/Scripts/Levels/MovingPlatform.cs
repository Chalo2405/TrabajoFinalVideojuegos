// ============================================================================
// Plataforma móvil entre dos puntos. Usa un Rigidbody2D Kinematic movido por
// velocidad: así PlayerController puede leer esa velocidad y "arrastrar" al
// jugador sin emparentarlo (evita problemas de escala e interpolación).
// ============================================================================
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Levels
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [Tooltip("Desplazamiento del punto B respecto a la posición inicial (A).")]
        [SerializeField] private Vector2 travel = new Vector2(4f, 0f);
        [SerializeField] private float speed = 2f;
        [Tooltip("Espera en cada extremo (s).")]
        [SerializeField] private float waitAtEnds = 0.5f;

        /// <summary>Recorrido y punto inicial (los leen el validador y el bot de pruebas).</summary>
        public Vector2 Travel => travel;
        public Vector2 PointA => Application.isPlaying ? _a : (Vector2)transform.position;

        private Rigidbody2D _rb;
        private Vector2 _a, _b;
        private bool _towardsB = true;
        private float _waitTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _a = _rb.position;
            _b = _a + travel;
        }

        private void FixedUpdate()
        {
            if (_waitTimer > 0f)
            {
                _waitTimer -= Time.fixedDeltaTime;
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 target = _towardsB ? _b : _a;
            Vector2 toTarget = target - _rb.position;
            // RF6: la velocidad del nivel de inglés acelera o frena las plataformas.
            float currentSpeed = speed * WorldSpeed.Multiplier;
            float step = currentSpeed * Time.fixedDeltaTime;

            if (toTarget.magnitude <= step)
            {
                // Llegó: ajustar la velocidad para caer justo en el punto y esperar.
                _rb.linearVelocity = toTarget / Time.fixedDeltaTime;
                _towardsB = !_towardsB;
                _waitTimer = waitAtEnds;
            }
            else
            {
                _rb.linearVelocity = toTarget.normalized * currentSpeed;
            }
        }

        public void Configure(Vector2 travelOffset, float moveSpeed) { travel = travelOffset; speed = moveSpeed; }

        private void OnDrawGizmos()
        {
            Vector2 a = Application.isPlaying ? _a : (Vector2)transform.position;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(a, a + travel);
            Gizmos.DrawWireSphere(a + travel, 0.2f);
        }
    }
}
