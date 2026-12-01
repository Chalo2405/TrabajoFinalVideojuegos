// ============================================================================
// Fundido a negro global para transiciones (escenas, respawn).
// Se crea solo la primera vez que se usa y persiste entre escenas.
// Usa tiempo no escalado para funcionar también con el juego en pausa.
// ============================================================================
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WordRunner.Core
{
    public class ScreenFader : MonoBehaviour
    {
        private static ScreenFader _instance;
        private Image _image;

        /// <summary>Instancia perezosa (crea un Canvas overlay con orden alto).</summary>
        public static ScreenFader Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("[ScreenFader]");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<ScreenFader>();
                    _instance.Build();
                }
                return _instance;
            }
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000; // por encima de cualquier HUD
            var imgGo = new GameObject("Black", typeof(RectTransform));
            imgGo.transform.SetParent(transform, false);
            var rt = (RectTransform)imgGo.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            _image = imgGo.AddComponent<Image>();
            _image.color = new Color(0.04f, 0.05f, 0.1f, 0f);
            _image.raycastTarget = false;
        }

        /// <summary>Oscurece la pantalla (alpha 0 -> 1).</summary>
        public static IEnumerator FadeOut(float duration) => Instance.FadeTo(1f, duration);

        /// <summary>Aclara la pantalla (alpha 1 -> 0).</summary>
        public static IEnumerator FadeIn(float duration) => Instance.FadeTo(0f, duration);

        /// <summary>Fija la opacidad sin animación (útil al cargar escena ya en negro).</summary>
        public static void SetAlpha(float a)
        {
            var c = Instance._image.color; c.a = a; Instance._image.color = c;
        }

        private IEnumerator FadeTo(float target, float duration)
        {
            float start = _image.color.a;
            yield return Tween.Run(duration, Ease.InOutSine, k =>
            {
                var c = _image.color;
                c.a = Mathf.Lerp(start, target, k);
                _image.color = c;
            }, unscaled: true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;
    }
}
