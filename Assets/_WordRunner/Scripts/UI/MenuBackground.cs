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
        private sealed class Floater { public RectTransform rt; public float vx, bobAmplitude, bobSpeed, phase, baseY, width; }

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
            var words = WordCatalog.Default.AllWords;
            if (words.Count == 0) return;
            var rng = new System.Random(7);
            var picks = words.OrderBy(_ => rng.Next()).Take(floatingWords).ToList();

            Rect area = _rect.rect;
            float halfW = Mathf.Max(area.width, TileWidth) * 0.5f;
            for (int i = 0; i < picks.Count; i++)
            {
                var word = picks[i];
                float depth = 0.6f + (float)rng.NextDouble() * 0.7f; // 0.6 lejos .. 1.3 cerca

                var rt = UIKit.CreateRect($"Word_{word.text}", _rect);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                Color color = WordRunnerPalette.ForPos(word.pos);
                color.a = Mathf.Lerp(0.45f, 0.9f, (depth - 0.6f) / 0.7f);
                UIKit.AddImage(rt, color, 30f);

                var label = UIKit.CreateRect("Label", rt);
                UIKit.Stretch(label);
                var text = UIKit.AddText(label, word.text, 46f * depth, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
                float width = Mathf.Clamp(text.GetPreferredValues(word.text, 1000f, 100f).x + 56f * depth, 100f, 420f);
                rt.sizeDelta = new Vector2(width, 78f * depth);

                float x = Mathf.Lerp(-halfW, halfW, (float)rng.NextDouble());
                float y = Mathf.Lerp(-120f, 460f, (float)rng.NextDouble());
                rt.anchoredPosition = new Vector2(x, y);
                _floaters.Add(new Floater
                {
                    rt = rt, width = width, baseY = y,
                    vx = (8f + (float)rng.NextDouble() * 14f) * depth * (rng.Next(2) == 0 ? 1f : -1f),
                    bobAmplitude = 14f + (float)rng.NextDouble() * 22f,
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

            float halfW = Mathf.Max(_rect.rect.width, TileWidth) * 0.5f;
            foreach (var f in _floaters)
            {
                var p = f.rt.anchoredPosition;
                p.x += f.vx * dt;
                if (p.x > halfW + f.width) p.x = -halfW - f.width;
                else if (p.x < -halfW - f.width) p.x = halfW + f.width;
                p.y = f.baseY + Mathf.Sin(Time.unscaledTime * f.bobSpeed + f.phase) * f.bobAmplitude;
                f.rt.anchoredPosition = p;
            }
        }
    }
}
