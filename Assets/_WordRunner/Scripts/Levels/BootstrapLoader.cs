// ============================================================================
// Escena Bootstrap: primer escena del build. Inicializa servicios y salta al
// menú principal (si existe) o directamente al primer nivel.
// ============================================================================
using UnityEngine;
using WordRunner.Core;
using WordRunner.Words;

namespace WordRunner.Levels
{
    public class BootstrapLoader : MonoBehaviour
    {
        [Tooltip("Pequeña espera para que se vea el logo/fondo de arranque.")]
        [SerializeField] private float delay = 0.3f;

        private void Start()
        {
            Application.targetFrameRate = 120;
            ScreenFader.SetAlpha(0f);

            // Precarga de datos compartidos (falla aquí y no en mitad del juego).
            var problems = WordCatalog.Default.Validate();
            foreach (var p in problems) Debug.LogWarning("[Catalog] " + p);
            _ = InputHub.Asset;

            Invoke(nameof(Go), delay);
        }

        private void Go() => SceneFlow.LoadMainMenuOrFirstLevel();
    }
}
