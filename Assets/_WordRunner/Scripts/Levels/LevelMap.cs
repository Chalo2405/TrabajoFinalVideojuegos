// ============================================================================
// Componente raíz del prefab de mapa de cada nivel (Grid + Tilemaps + decoración).
// El LevelLoader lo usa para encontrar el inicio, la puerta y los límites de cámara.
// ============================================================================
using UnityEngine;

namespace WordRunner.Levels
{
    public class LevelMap : MonoBehaviour
    {
        [Tooltip("Dónde aparece el jugador.")]
        public Transform playerStart;
        [Tooltip("Puerta de salida que se abre al completar todas las oraciones.")]
        public ExitDoor exitDoor;
        [Tooltip("Polígono que limita la cámara (CinemachineConfiner2D). Debe ser trigger y no estar en capas de suelo.")]
        public Collider2D cameraBounds;
        [Tooltip("Padre de las palabras instanciadas (opcional).")]
        public Transform wordContainer;

        [Header("Solo editor")]
        [Tooltip("LevelData para dibujar sus puntos de aparición como gizmos en la escena.")]
        public LevelData previewLevel;

        private void OnDrawGizmos()
        {
            if (previewLevel == null || previewLevel.spawnPoints == null) return;
            Gizmos.color = new Color(1f, 0.82f, 0.4f, 0.9f);
            foreach (var p in previewLevel.spawnPoints)
            {
                Gizmos.DrawWireSphere(p, 0.35f);
                Gizmos.DrawLine(p + Vector2.left * 0.2f, p + Vector2.right * 0.2f);
            }
            if (playerStart != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(playerStart.position + Vector3.up * 0.5f, new Vector3(0.8f, 1f, 0f));
            }
        }
    }
}
