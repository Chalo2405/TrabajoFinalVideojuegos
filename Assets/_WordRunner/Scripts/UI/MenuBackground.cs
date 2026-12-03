// ============================================================================
// RF14 - Fondo animado del menú: degradado nocturno (#1B1F3B -> #3B3F75), tres capas
// de colinas con parallax (más lejos = más lento) y palabras de colores flotando
// despacio entre ellas. Todo se genera por código.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Words;

namespace WordRunner.UI
{
    public class MenuBackground : MonoBehaviour
    {
        private const float TileWidth = 1920f;
        private const int Tiles = 3;

        private sealed class Layer { public RectTransform[] tiles; public float speed; public float offset; }
        private sealed class Floater { public RectTransform rt; public float vx, vy, minX, maxX, bobAmplitude, bobSpeed, phase, baseY, width; }

        [SerializeField] private int floatingWords = 16;

        private readonly List<Layer> _layers = new();
        private readonly List<Floater> _floaters = new();
        private RectTransform _rect;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            UIKit.Stretch(_rect);

            var sky = UIKit.CreateRect("Sky", _rect);
            UIKit.Stretch(sky);
            var skyImage = UIKit.AddImage(sky, Color.white);
            skyImage.sprite = UIKit.VerticalGradient(WordRunnerPalette.SkyTop, WordRunnerPalette.SkyBottom);

            AddLayer("HillsFar", new Color(0.20f, 0.22f, 0.45f, 1f), 11, 560f, 0.55f, 0.16f, 14f);
            BuildFloatingWords();
            AddLayer("HillsMid", new Color(0.13f, 0.15f, 0.33f, 1f), 23, 400f, 0.5f, 0.2f, 34f);
            AddLayer("HillsNear", new Color(0.07f, 0.09f, 0.21f, 1f), 37, 250f, 0.45f, 0.22f, 70f);
        }

        private void AddLayer(string name, Color color, int seed, float height, float height01, float variation, float speed)
        {
            var sprite = UIKit.Hills(color, seed, height01, variation);
            var layer = new Layer { tiles = new RectTransform[Tiles], speed = speed };
            for (int i = 0; i < Tiles; i++)
            {
                var rt = UIKit.CreateRect($"{name}_{i}", _rect);
                UIKit.Place(rt, Vector2.zero, Vector2.zero, new Vector2(i * TileWidth, 0f), new Vector2(TileWidth, height));
                var image = UIKit.AddImage(rt, Color.white);
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                layer.tiles[i] = rt;
            }
            _layers.Add(layer);
        }

        private void BuildFloatingWords()
        {
            // Palabras cortas: así caben en las bandas laterales sin tapar el logo ni los botones.
            var words = WordCatalog.Default.AllWords.Where(w => w.text.Length <= 7).ToList();
            if (words.Count == 0) return;
            var rng = new System.Random(7);
            var picks = words.OrderBy(_ => rng.Next()).Take(floatingWords).ToList();

            float halfW = Mathf.Max(_rect.rect.width, TileWidth) * 0.5f;
            float halfH = Mathf.Max(_rect.rect.height, 1080f) * 0.5f;
            for (int i = 0; i < picks.Count; i++)
            {
                var word = picks[i];
                float depth = 0.6f + (float)rng.NextDouble() * 0.7f; // 0.6 lejos .. 1.3 cerca

                var rt = UIKit.CreateRect($"Word_{word.text}", _rect);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                Color color = WordRunnerPalette.ForPos(word.pos);
                color.a = Mathf.Lerp(0.4f, 0.8f, (depth - 0.6f) / 0.7f);
                UIKit.AddImage(rt, color, 30f);

                var label = UIKit.CreateRect("Label", rt);
                UIKit.Stretch(label);
                var text = UIKit.AddText(label, word.text, 46f * depth, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
                float width = Mathf.Clamp(text.GetPreferredValues(word.text, 1000f, 100f).x + 56f * depth, 100f, 320f);
                rt.sizeDelta = new Vector2(width, 78f * depth);

                // Banda izquierda o derecha, fuera de la columna central (|x| >= 600 + media palabra).
                float inner = 600f + width * 0.5f;
                float outer = Mathf.Max(inner + 40f, halfW - width * 0.5f);
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * Mathf.Lerp(inner, outer, (float)rng.NextDouble());
                // Alturas repartidas por banda (más una pequeña variación) para que no se amontonen.
                float slot = ((i / 2) + 0.5f) / Mathf.Ceil(picks.Count / 2f);
                float y = Mathf.Lerp(-halfH + 200f, halfH - 100f, slot) + ((float)rng.NextDouble() - 0.5f) * 60f;
                rt.anchoredPosition = new Vector2(x, y);
                _floaters.Add(new Floater
                {
                    rt = rt, width = width, baseY = y, minX = Mathf.Min(side * inner, side * outer), maxX = Mathf.Max(side * inner, side * outer),
                    vx = (6f + (float)rng.NextDouble() * 10f) * depth * (rng.Next(2) == 0 ? 1f : -1f),
                    vy = (4f + (float)rng.NextDouble() * 7f) * depth,
                    bobAmplitude = 10f + (float)rng.NextDouble() * 16f,
                    bobSpeed = 0.35f + (float)rng.NextDouble() * 0.5f,
                    phase = (float)rng.NextDouble() * 6.28f
                });
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            foreach (var layer in _layers)
            {
                layer.offset = (layer.offset + layer.speed * dt) % TileWidth;
                for (int i = 0; i < layer.tiles.Length; i++)
                    layer.tiles[i].anchoredPosition = new Vector2(i * TileWidth - layer.offset, 0f);
            }

            float halfH = Mathf.Max(_rect.rect.height, 1080f) * 0.5f;
            foreach (var f in _floaters)
            {
                var p = f.rt.anchoredPosition;
                p.x += f.vx * dt;
                if (p.x < f.minX) { p.x = f.minX; f.vx = Mathf.Abs(f.vx); }
                else if (p.x > f.maxX) { p.x = f.maxX; f.vx = -Mathf.Abs(f.vx); }

                // Sube despacio y reaparece abajo cuando sale por arriba.
                f.baseY += f.vy * dt;
                if (f.baseY > halfH + 80f) f.baseY = -halfH + 120f;
                p.y = f.baseY + Mathf.Sin(Time.unscaledTime * f.bobSpeed + f.phase) * f.bobAmplitude;
                f.rt.anchoredPosition = p;
            }
        }
    }
}
