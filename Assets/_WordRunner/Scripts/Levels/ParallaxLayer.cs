// ============================================================================
// Capa de parallax: se desplaza una fracción del movimiento de la cámara.
// factor 0 = se mueve con el mundo (primer plano), 1 = pegada a la cámara (cielo).
//
// Posición = posiciónBase + (cámara - cámaraDeReferencia) * factor
// La "cámara de referencia" es dónde se diseñó la capa (normalmente el inicio
// del jugador). Así el resultado no depende del orden de inicialización.
// Usar SpriteRenderer en Draw Mode = Tiled con ancho grande para cubrir el nivel.
// ============================================================================
using UnityEngine;

namespace WordRunner.Levels
{
    public class ParallaxLayer : MonoBehaviour
    {
        [Tooltip("Fracción del movimiento de cámara que sigue la capa en X.")]
        [Range(0f, 1f)] [SerializeField] private float factorX = 0.5f;
        [Tooltip("Fracción del movimiento de cámara que sigue la capa en Y.")]
        [Range(0f, 1f)] [SerializeField] private float factorY = 0.3f;
        [Tooltip("Posición de cámara para la que se diseñó la capa. Si está desactivado se usa la posición inicial de la cámara.")]
        [SerializeField] private bool useReferenceCamera = true;
        [SerializeField] private Vector2 referenceCameraPosition = new Vector2(2.5f, 3.5f);

        private Transform _cam;
        private Vector3 _basePos;
        private Vector2 _ref;

        private void Start()
        {
            if (Camera.main == null) { enabled = false; return; }
            _cam = Camera.main.transform;
            _basePos = transform.position;
            _ref = useReferenceCamera ? referenceCameraPosition : (Vector2)_cam.position;
        }

        private void LateUpdate()
        {
            Vector2 delta = (Vector2)_cam.position - _ref;
            transform.position = new Vector3(
                _basePos.x + delta.x * factorX,
                _basePos.y + delta.y * factorY,
                _basePos.z);
        }

        /// <summary>Configura la capa por código (lo usa el constructor de niveles).</summary>
        public void Configure(float x, float y, Vector2 referenceCamera)
        {
            factorX = x; factorY = y;
            useReferenceCamera = true;
            referenceCameraPosition = referenceCamera;
        }
    }
}
