// ============================================================================
// Confeti hecho con Images de UI (los ParticleSystem no se dibujan en un Canvas
// Screen Space Overlay). Se reutilizan las piezas, así que no genera basura.
// Lo usa el feedback de oración correcta y se puede reutilizar en otras pantallas.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public class UIConfetti : MonoBehaviour
    {
        [SerializeField] private float gravity = 1700f;
        [SerializeField] private float drag = 1.1f;
        [SerializeField] private Vector2 lifeRange = new Vector2(1.1f, 1.9f);

        private sealed class Piece
        {
            public RectTransform rt;
            public Image image;
            public Vector2 position, velocity;
            public float rotation, angularVelocity, age, life;
            public Color color;
            public bool active;
        }

        private readonly List<Piece> _pieces = new();
        private static readonly Color[] Colors =
        {
            WordRunnerPalette.Correct, WordRunnerPalette.Pronoun, WordRunnerPalette.Noun, WordRunnerPalette.Verb,
            WordRunnerPalette.Be, WordRunnerPalette.Adjective, WordRunnerPalette.Determiner, WordRunnerPalette.Adverb
        };

        /// <summary>Lanza confeti desde un punto en coordenadas locales de este RectTransform.</summary>
        public void Burst(Vector2 localOrigin, int count = 50, float power = 1000f, float spreadDegrees = 70f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Acquire();
                float angle = (90f + Random.Range(-spreadDegrees, spreadDegrees)) * Mathf.Deg2Rad;
                float speed = power * Random.Range(0.45f, 1f);
                p.position = localOrigin + new Vector2(Random.Range(-40f, 40f), Random.Range(-10f, 10f));
                p.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                p.rotation = Random.Range(0f, 360f);
                p.angularVelocity = Random.Range(-540f, 540f);
                p.age = 0f;
                p.life = Random.Range(lifeRange.x, lifeRange.y);
                p.color = Colors[Random.Range(0, Colors.Length)];
                p.rt.sizeDelta = new Vector2(Random.Range(12f, 22f), Random.Range(8f, 14f));
                p.rt.anchoredPosition = p.position;
                p.rt.localRotation = Quaternion.Euler(0f, 0f, p.rotation);
                p.image.color = p.color;
                p.active = true;
                p.rt.gameObject.SetActive(true);
            }
        }

        /// <summary>Lanza confeti desde el centro de otro elemento de UI.</summary>
        public void BurstFrom(RectTransform source, int count = 50, float power = 1000f, float spreadDegrees = 70f)
        {
            var self = (RectTransform)transform;
            Vector3 world = source.TransformPoint(source.rect.center);
            // Las piezas se anclan al centro de este rect, así que se resta su centro.
            Vector2 local = (Vector2)self.InverseTransformPoint(world) - self.rect.center;
            Burst(local, count, power, spreadDegrees);
        }

        private Piece Acquire()
        {
            foreach (var p in _pieces) if (!p.active) return p;

            var rt = UIKit.CreateRect("Confetti", transform);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            var piece = new Piece { rt = rt, image = UIKit.AddImage(rt, Color.white, 3f) };
            rt.gameObject.SetActive(false);
            _pieces.Add(piece);
            return piece;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var p in _pieces)
            {
                if (!p.active) continue;
                p.age += dt;
                if (p.age >= p.life)
                {
                    p.active = false;
                    p.rt.gameObject.SetActive(false);
                    continue;
                }
                p.velocity.y -= gravity * dt;
                p.velocity *= Mathf.Max(0f, 1f - drag * dt);
                p.position += p.velocity * dt;
                p.rotation += p.angularVelocity * dt;
                p.rt.anchoredPosition = p.position;
                p.rt.localRotation = Quaternion.Euler(0f, 0f, p.rotation);

                // Se desvanece durante el último tercio de su vida.
                float fade = Mathf.Clamp01((p.life - p.age) / (p.life * 0.33f));
                var c = p.color; c.a = fade;
                p.image.color = c;
            }
        }
    }
}
