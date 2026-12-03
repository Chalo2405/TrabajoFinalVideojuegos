// ============================================================================
// RF14 - Transiciones con fundido reutilizables.
//   - Entre pantallas de un mismo menú: SwapScreens(from, to) / Fade(grupo, alfa).
//   - Entre escenas: delega en SceneFlow, que ya oscurece la pantalla con ScreenFader.
// Todo usa tiempo no escalado, así funciona con el juego en pausa.
// ============================================================================
using System.Collections;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Levels;

namespace WordRunner.UI
{
    public static class SceneTransition
    {
        public const float ScreenFade = 0.22f;

        /// <summary>Fundido de un CanvasGroup hacia 'target' (0 = invisible, 1 = visible).</summary>
        public static IEnumerator Fade(CanvasGroup group, float target, float duration = ScreenFade)
        {
            if (group == null) yield break;
            float start = group.alpha;
            yield return Tween.Run(duration, Ease.OutQuad, k => { if (group != null) group.alpha = Mathf.Lerp(start, target, k); }, unscaled: true);
        }

        /// <summary>Oculta una pantalla con fundido y muestra la otra (interactuable al terminar).</summary>
        public static IEnumerator SwapScreens(CanvasGroup from, CanvasGroup to, float duration = ScreenFade)
        {
            if (from != null)
            {
                from.interactable = false;
                from.blocksRaycasts = false;
                yield return Fade(from, 0f, duration * 0.6f);
                from.gameObject.SetActive(false);
            }
            if (to != null)
            {
                to.gameObject.SetActive(true);
                to.alpha = 0f;
                to.interactable = false;
                yield return Fade(to, 1f, duration);
                to.interactable = true;
                to.blocksRaycasts = true;
            }
        }

        // ---- Escenas (con el fundido a negro de SceneFlow) ----
        public static void ToMainMenu() => SceneFlow.LoadMainMenu();
        public static void ToLevel(int index) => SceneFlow.LoadLevel(index);
        public static void Restart() => SceneFlow.RestartLevel();
        public static void ToNextLevel() => SceneFlow.LoadNextLevel();
    }
}
