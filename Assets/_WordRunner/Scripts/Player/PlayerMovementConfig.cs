// ============================================================================
// Todos los valores de movimiento ajustables desde el Inspector.
// Crear: Assets > Create > WordRunner > Player Movement Config
// ============================================================================
using UnityEngine;

namespace WordRunner.Player
{
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "WordRunner/Player Movement Config")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Horizontal")]
        [Tooltip("Velocidad máxima horizontal (unidades/s).")]
        public float maxRunSpeed = 7.5f;
        [Tooltip("Aceleración en el suelo (unidades/s²).")]
        public float groundAcceleration = 70f;
        [Tooltip("Desaceleración en el suelo al soltar el control.")]
        public float groundDeceleration = 80f;
        [Tooltip("Aceleración en el aire (control aéreo).")]
        public float airAcceleration = 45f;
        [Tooltip("Desaceleración en el aire.")]
        public float airDeceleration = 30f;
        [Tooltip("Multiplicador extra de aceleración al cambiar de dirección (giro rápido).")]
        public float turnBoost = 1.6f;

        [Header("Salto")]
        [Tooltip("Altura máxima del salto en unidades (manteniendo el botón).")]
        public float jumpHeight = 3.6f;
        [Tooltip("Tiempo en llegar al punto más alto del salto (s). Junto con la altura define la gravedad.")]
        public float timeToApex = 0.38f;
        [Tooltip("Ventana de jump buffer: se recuerda la pulsación este tiempo antes de tocar el suelo.")]
        public float jumpBuffer = 0.12f;
        [Tooltip("Coyote time: se puede saltar este tiempo después de dejar el borde.")]
        public float coyoteTime = 0.10f;
        [Tooltip("Al soltar el botón subiendo, la velocidad vertical se multiplica por este valor (salto variable).")]
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.45f;

        [Header("Caída")]
        [Tooltip("Multiplicador de gravedad al caer (caída más ágil).")]
        public float fallGravityMultiplier = 1.8f;
        [Tooltip("Velocidad máxima de caída.")]
        public float maxFallSpeed = 18f;
        [Tooltip("Multiplicador de gravedad cerca del ápice para un 'flotado' breve (1 = desactivado).")]
        public float apexGravityMultiplier = 0.6f;
        [Tooltip("Rango de velocidad vertical considerado 'ápice'.")]
        public float apexThreshold = 1.2f;

        [Header("Suelo")]
        [Tooltip("Capas consideradas suelo (Ground, Platform).")]
        public LayerMask groundLayers = 1 << 6;
        [Tooltip("Caja de detección de suelo. Debe ser MÁS ESTRECHA que el cuerpo (0.62): si fuera más ancha, al pegarse a una pared la tocaría y el jugador podría escalarla saltando.")]
        public Vector2 groundCheckSize = new Vector2(0.5f, 0.08f);
        [Tooltip("Desplazamiento de la caja respecto al pivote del jugador.")]
        public Vector2 groundCheckOffset = new Vector2(0f, -0.02f);

        [Header("Daño")]
        [Tooltip("Impulso de retroceso al recibir daño.")]
        public Vector2 hurtKnockback = new Vector2(4f, 7f);
        [Tooltip("Segundos sin control tras el golpe antes de reaparecer.")]
        public float hurtStunTime = 0.45f;
        [Tooltip("Segundos de invulnerabilidad tras reaparecer.")]
        public float invulnerableTime = 1.2f;

        /// <summary>Gravedad derivada de altura y tiempo al ápice: g = 2h / t².</summary>
        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);

        /// <summary>Velocidad inicial del salto: v = g * t.</summary>
        public float JumpVelocity => Gravity * timeToApex;
    }
}
