// ============================================================================
// Mini sistema de tweens por corrutinas (sin dependencias externas).
// Se usa para el "juice": escalas con ease-out-back, fundidos, etc.
// ============================================================================
using System;
using System.Collections;
using UnityEngine;

namespace WordRunner.Core
{
    /// <summary>Funciones de suavizado estándar (t de 0 a 1).</summary>
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);
        public static float InQuad(float t) => t * t;
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;

        /// <summary>Se pasa un poco del objetivo y regresa: ideal para "pop".</summary>
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        /// <summary>Retrocede un poco antes de avanzar: ideal para desaparecer.</summary>
        public static float InBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return c3 * t * t * t - c1 * t * t;
        }
    }

    /// <summary>Corrutinas reutilizables de interpolación.</summary>
    public static class Tween
    {
        /// <summary>Interpola un valor 0..1 durante 'duration' segundos llamando a 'apply'.</summary>
        public static IEnumerator Run(float duration, Func<float, float> ease, Action<float> apply, bool unscaled = false)
        {
            float t = 0f;
            while (t < duration)
            {
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                apply(ease(Mathf.Clamp01(t / duration)));
                yield return null;
            }
            apply(ease(1f));
        }

        /// <summary>Escala un transform de 'from' a 'to'.</summary>
        public static IEnumerator Scale(Transform target, Vector3 from, Vector3 to, float duration, Func<float, float> ease)
        {
            return Run(duration, ease, k =>
            {
                if (target != null) target.localScale = Vector3.LerpUnclamped(from, to, k);
            });
        }
    }
}
