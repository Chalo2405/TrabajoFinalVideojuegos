// ============================================================================
// Pone el degradado nocturno de la guía visual (#1B1F3B -> #3B3F75) en la Image
// del objeto. Se usa de fondo en las escenas de prueba de la interfaz.
// ============================================================================
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    [RequireComponent(typeof(Image))]
    public class UIGradientBackdrop : MonoBehaviour
    {
        private void Awake()
        {
            var img = GetComponent<Image>();
            img.sprite = UIKit.VerticalGradient(WordRunnerPalette.SkyTop, WordRunnerPalette.SkyBottom);
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = false;
        }
    }
}
