// ============================================================================
// Utilidades de interfaz compartidas por el HUD y el feedback.
//   - Sprites generados por código (rectángulo redondeado, triángulo, degradado)
//     para no depender de arte externo.
//   - Fábricas pequeñas de RectTransform, Image y TextMeshPro.
//   - Canvas con el escalado de la guía visual (1920x1080, match 0.5).
// Los sprites se crean una sola vez y se reutilizan.
// ============================================================================
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class UIKit
    {
        /// <summary>Texto oscuro de los chips (contrasta con los colores pastel de las categorías).</summary>
        public static readonly Color ChipText = new Color(0.05f, 0.105f, 0.165f, 1f);

        // Textura del rectángulo redondeado: 64x64 con esquinas de 24 px (9-slice).
        private const int RoundedSize = 64;
        private const int RoundedRadius = 24;

        private static Sprite _rounded;
        private static Sprite _triangleDown;
        private static Sprite _circle;
        private static Sprite _ring;
        private static Sprite _star;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ResetCache();

        /// <summary>Olvida los sprites en memoria (el Editor lo usa tras guardar los PNG en Resources).</summary>
        public static void ResetCache()
        {
            _rounded = null; _triangleDown = null; _circle = null; _ring = null; _star = null;
        }

        // ------------------------------------------------------------------
        // Sprites
        // Los cinco sprites básicos se guardan como PNG en Resources/UI/Sprites (los crea
        // WordRunner > UI > 7. Guardar sprites y prefabs de UI) para que los prefabs de UI los
        // referencien. Si todavía no existen, se generan por código con el mismo aspecto.
        // ------------------------------------------------------------------

        /// <summary>Nombres (sin extensión) de los sprites básicos guardados en Resources/UI/Sprites.</summary>
        public static readonly string[] BuiltinSpriteNames = { "ui_rounded", "ui_triangle_down", "ui_circle", "ui_ring", "ui_star" };

        private static Sprite Load(string name) => Resources.Load<Sprite>("UI/Sprites/" + name);

        /// <summary>Genera (siempre por código) uno de los sprites básicos; su textura es legible para exportarla a PNG.</summary>
        public static Sprite BuildBuiltin(string name) => name switch
        {
            "ui_rounded" => BuildRounded(),
            "ui_triangle_down" => BuildTriangleDown(),
            "ui_circle" => BuildCircle(),
            "ui_ring" => BuildRing(),
            _ => BuildStar()
        };

        /// <summary>Rectángulo con esquinas redondeadas listo para Image.Type = Sliced.</summary>
        public static Sprite Rounded => _rounded != null ? _rounded : (_rounded = Load("ui_rounded") ?? BuildRounded());

        /// <summary>Triángulo con la punta hacia abajo (cabeza de flecha).</summary>
        public static Sprite TriangleDown => _triangleDown != null ? _triangleDown : (_triangleDown = Load("ui_triangle_down") ?? BuildTriangleDown());

        /// <summary>Círculo lleno (insignias, monedas).</summary>
        public static Sprite Circle => _circle != null ? _circle : (_circle = Load("ui_circle") ?? BuildCircle());

        /// <summary>Anillo (arco del candado, marcos circulares).</summary>
        public static Sprite Ring => _ring != null ? _ring : (_ring = Load("ui_ring") ?? BuildRing());

        /// <summary>Estrella de cinco puntas.</summary>
        public static Sprite Star => _star != null ? _star : (_star = Load("ui_star") ?? BuildStar());

        private static Sprite BuildCircle() => BuildShape("UI_Circle", 128, (x, y) =>
        {
            float d = new Vector2(x - 64f, y - 64f).magnitude - 62f;
            return Mathf.Clamp01(0.5f - d);
        });

        private static Sprite BuildRing() => BuildShape("UI_Ring", 128, (x, y) =>
        {
            float r = new Vector2(x - 64f, y - 64f).magnitude;
            float d = Mathf.Max(r - 62f, 44f - r);
            return Mathf.Clamp01(0.5f - d);
        });

        private static Sprite BuildStar() => BuildShape("UI_Star", 128, StarCoverage);

        private static float StarCoverage(float px, float py)
        {
            // Supermuestreo 3x3 para suavizar los bordes del polígono.
            const int n = 3;
            int inside = 0;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    if (InsideStar(px - 0.5f + (i + 0.5f) / n, py - 0.5f + (j + 0.5f) / n)) inside++;
            return inside / (float)(n * n);
        }

        private static bool InsideStar(float x, float y)
        {
            // Polígono de 10 vértices (radios 62 y 25) con una punta hacia arriba.
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float radius = i % 2 == 0 ? 62f : 25f;
                pts[i] = new Vector2(64f + Mathf.Cos(angle) * radius, 60f + Mathf.Sin(angle) * radius);
            }
            bool inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                if ((pts[i].y > y) != (pts[j].y > y) &&
                    x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                    inside = !inside;
            }
            return inside;
        }

        /// <summary>Crea un sprite cuadrado a partir de una función de cobertura (0..1) por píxel.</summary>
        private static Sprite BuildShape(string name, int size, System.Func<float, float, float> coverage)
        {
            var tex = NewTexture(size, size, name);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(coverage(x + 0.5f, y + 0.5f) * 255f));
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>
        /// Silueta de colinas que se repite sin cortes en horizontal (capas del parallax del menú).
        /// 'seed' cambia la forma; 'height01' es la altura media (0..1) y 'variation' cuánto suben y bajan.
        /// </summary>
        public static Sprite Hills(Color color, int seed, float height01, float variation)
        {
            const int width = 512, height = 256;
            var tex = NewTexture(width, height, "UI_Hills");
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color32[width * height];
            var rng = new System.Random(seed);
            float p1 = (float)rng.NextDouble() * 6.28f, p2 = (float)rng.NextDouble() * 6.28f, p3 = (float)rng.NextDouble() * 6.28f;
            for (int x = 0; x < width; x++)
            {
                // Senos con periodos enteros: el borde izquierdo y el derecho coinciden.
                float t = x / (float)width * Mathf.PI * 2f;
                float h = Mathf.Sin(t * 1f + p1) * 0.5f + Mathf.Sin(t * 2f + p2) * 0.3f + Mathf.Sin(t * 5f + p3) * 0.2f;
                float top = (height01 + h * variation) * height;
                for (int y = 0; y < height; y++)
                {
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(top - y) * 255f);
                    pixels[y * width + x] = new Color32((byte)(color.r * 255f), (byte)(color.g * 255f), (byte)(color.b * 255f), a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 100f);
            sprite.name = "UI_Hills";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite BuildRounded()
        {
            var tex = NewTexture(RoundedSize, RoundedSize, "UI_Rounded");
            var pixels = new Color32[RoundedSize * RoundedSize];
            float half = RoundedSize * 0.5f;
            for (int y = 0; y < RoundedSize; y++)
            {
                for (int x = 0; x < RoundedSize; x++)
                {
                    // Distancia con signo a un rectángulo redondeado (negativa dentro).
                    float dx = Mathf.Abs(x + 0.5f - half) - (half - RoundedRadius);
                    float dy = Mathf.Abs(y + 0.5f - half) - (half - RoundedRadius);
                    float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
                    float d = outside + Mathf.Min(Mathf.Max(dx, dy), 0f) - RoundedRadius;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    pixels[y * RoundedSize + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, RoundedSize, RoundedSize), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(RoundedRadius, RoundedRadius, RoundedRadius, RoundedRadius));
            sprite.name = "UI_Rounded";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite BuildTriangleDown()
        {
            const int size = 32;
            var tex = NewTexture(size, size, "UI_TriangleDown");
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                // La punta está abajo (y = 0): el ancho crece hacia arriba.
                float halfWidth = (size * 0.5f) * ((y + 0.5f) / size);
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - size * 0.5f) - halfWidth;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "UI_TriangleDown";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>Degradado vertical (arriba -> abajo) para fondos.</summary>
        public static Sprite VerticalGradient(Color top, Color bottom)
        {
            const int height = 128;
            var tex = NewTexture(4, height, "UI_Gradient");
            var pixels = new Color[4 * height];
            for (int y = 0; y < height; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (height - 1f));
                for (int x = 0; x < 4; x++) pixels[y * 4 + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 4, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "UI_Gradient";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Texture2D NewTexture(int w, int h, string name) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        // ------------------------------------------------------------------
        // Fábricas de elementos
        // ------------------------------------------------------------------

        /// <summary>Crea un hijo con RectTransform.</summary>
        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent != null ? parent.gameObject.layer : go.layer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Estira el RectTransform para llenar a su padre.</summary>
        public static void Stretch(RectTransform rt, float margin = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }

        /// <summary>Ancla en un punto y fija pivote, posición y tamaño.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        /// <summary>Añade una Image. Si 'rounded' es mayor que 0 usa el sprite redondeado con esa esquina en píxeles.</summary>
        public static Image AddImage(RectTransform rt, Color color, float rounded = 0f)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (rounded > 0f)
            {
                img.sprite = Rounded;
                img.type = Image.Type.Sliced;
                // El sprite trae esquinas de 24 px; el multiplicador las escala.
                img.pixelsPerUnitMultiplier = RoundedRadius / rounded;
            }
            return img;
        }

        /// <summary>Añade un TextMeshProUGUI ya configurado.</summary>
        public static TextMeshProUGUI AddText(RectTransform rt, string text, float size, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Center,
            TMP_FontAsset font = null, bool wrap = false)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = align;
            t.raycastTarget = false;
            t.richText = true;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        // ------------------------------------------------------------------
        // Canvas
        // ------------------------------------------------------------------

        /// <summary>Aplica el escalado de la guía visual: 1920x1080, Match 0.5.</summary>
        public static void ConfigureScaler(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        /// <summary>Crea un Canvas overlay con su CanvasScaler configurado.</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder = 10)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            ConfigureScaler(go.AddComponent<CanvasScaler>());
            return canvas;
        }

        /// <summary>Devuelve el Canvas del que cuelga 'host' o le crea uno si no tiene.</summary>
        public static Canvas EnsureCanvas(GameObject host)
        {
            var canvas = host.GetComponentInParent<Canvas>();
            if (canvas != null) return canvas;
            canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            if (host.GetComponent<CanvasScaler>() == null) ConfigureScaler(host.AddComponent<CanvasScaler>());
            return canvas;
        }

        /// <summary>#RRGGBB para las etiquetas &lt;color&gt; de TextMeshPro.</summary>
        public static string Hex(Color c) => "#" + WordRunnerPalette.ToRichHex(c);
    }
}
