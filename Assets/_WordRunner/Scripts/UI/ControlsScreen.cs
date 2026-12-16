// ============================================================================
// Pantalla de CONTROLES (menú de pausa > Controles). Solo informativa: muestra
// cómo se juega con teclado y con mando, usando el esquema de un mando de PS5
// (Cruz, Círculo, Cuadrado, Triángulo, L1, R1, Options). No se pueden cambiar.
//
// El mando se dibuja con formas de la propia interfaz (cuerpo, empuñaduras,
// panel táctil, sticks, cruceta y botones) y los símbolos de los botones se
// generan en tiempo de ejecución (PadGlyphs), así no depende de fuentes externas.
// ============================================================================
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public class ControlsScreen : MonoBehaviour
    {
        public static readonly Color PadCross = WordRunnerPalette.Hex("#6CA0FF");
        public static readonly Color PadCircle = WordRunnerPalette.Hex("#FF5C6C");
        public static readonly Color PadSquare = WordRunnerPalette.Hex("#FF8FD1");
        public static readonly Color PadTriangle = WordRunnerPalette.Hex("#3DDC97");
        private static readonly Color KeyCap = WordRunnerPalette.Hex("#E9E9F2");
        private static readonly Color PadBody = WordRunnerPalette.Hex("#AEB3C8");
        private static readonly Color PadDark = WordRunnerPalette.Hex("#23263A");

        /// <summary>Acciones listadas (para pruebas): "Teclado: Saltar", "Mando: Saltar"...</summary>
        public List<string> Rows { get; } = new();

        public static MenuScreen Build(Transform parent, UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, "Controles", "Controles", out var content, spacing: 18f);
            var view = screen.gameObject.AddComponent<ControlsScreen>();
            // Fondo opaco: el HUD del juego no debe transparentarse detrás de la pantalla.
            var backdrop = UIKit.CreateRect("Backdrop", screen.transform);
            UIKit.Stretch(backdrop);
            backdrop.SetAsFirstSibling();
            UIKit.AddImage(backdrop, new Color(0.05f, 0.07f, 0.13f, 0.94f));

            var body = UIKit.CreateRect("Body", content);
            body.sizeDelta = new Vector2(1760f, 660f);
            view.BuildKeyboard(body);
            view.BuildGamepad(body);

            var back = MenuButton.Create(content, "Volver", onBack, new Vector2(420f, 80f));
            screen.firstSelected = back;
            return screen;
        }

        // ------------------------------------------------------------------
        // Teclado
        // ------------------------------------------------------------------
        private void BuildKeyboard(RectTransform body)
        {
            var panel = Panel(body, "Keyboard", new Vector2(-445f, 0f), new Vector2(850f, 660f), "TECLADO");
            float y = -86f;
            void Row(string action, params string[] keys)
            {
                Rows.Add("Teclado: " + action);
                var row = UIKit.CreateRect($"Row_{action}", panel);
                UIKit.Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(790f, 52f));
                float x = 0f;
                foreach (var k in keys)
                {
                    if (k == "o") { Label(row, "o", new Vector2(x, 0f), 60f, 24f, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.Center); x += 40f; continue; }
                    x += Key(row, k, x) + 8f;
                }
                Label(row, action, new Vector2(380f, 0f), 410f, 26f, WordRunnerPalette.Text, TextAlignmentOptions.Left);
                y -= 62f;
            }
            Row("Moverse", "A", "D", "o", "<", ">");
            Row("Saltar", "Espacio", "K");
            Row("Enviar la oración", "Enter", "E");
            Row("Quitar la última palabra", "Retroceso", "Q");
            Row("Modo editor (ordenar)", "Tab");
            Row("Escuchar la oración", "T");
            Row("Pausa", "Esc", "P");

            var edit = UIKit.CreateRect("EditHelp", panel);
            UIKit.Place(edit, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(790f, 100f));
            UIKit.AddImage(edit, new Color(WordRunnerPalette.Warning.r, WordRunnerPalette.Warning.g, WordRunnerPalette.Warning.b, 0.16f), 20f);
            var t = UIKit.AddText(UIKit.CreateRect("Text", edit), "", 21f, WordRunnerPalette.Text, FontStyles.Normal, TextAlignmentOptions.Center, UITheme.Current.bodyFont, wrap: true);
            UIKit.Stretch(t.rectTransform, 12f);
            t.richText = true;
            t.text = $"<color={UIKit.Hex(WordRunnerPalette.Warning)}><b>En el modo editor</b></color>: A / D eligen una palabra · Espacio la agarra o la suelta " +
                     "(agarrada, A / D la mueven) · Retroceso la devuelve al mundo · Enter envía · Tab sale";
        }

        /// <summary>Tecla dibujada como una tecla real; devuelve su ancho.</summary>
        private static float Key(RectTransform row, string key, float x)
        {
            bool arrow = key == "<" || key == ">";
            float w = arrow ? 52f : Mathf.Max(52f, 26f + key.Length * 17f);
            var cap = UIKit.CreateRect($"Key_{key}", row);
            UIKit.Place(cap, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(w, 52f));
            UIKit.AddImage(cap, new Color(0.55f, 0.58f, 0.68f, 1f), 12f);                 // sombra inferior
            var face = UIKit.CreateRect("Face", cap);
            UIKit.Stretch(face);
            face.offsetMin = new Vector2(0f, 5f);
            UIKit.AddImage(face, KeyCap, 12f);
            if (arrow)
            {
                var tri = UIKit.CreateRect("Arrow", face);
                UIKit.Place(tri, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 16f));
                UIKit.AddImage(tri, UIKit.ChipText).sprite = UIKit.TriangleDown;
                tri.localRotation = Quaternion.Euler(0f, 0f, key == "<" ? -90f : 90f);
            }
            else
            {
                var text = UIKit.AddText(UIKit.CreateRect("Text", face), key, 22f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
                UIKit.Stretch(text.rectTransform);
            }
            return w;
        }

        // ------------------------------------------------------------------
        // Mando de PS5
        // ------------------------------------------------------------------
        private void BuildGamepad(RectTransform body)
        {
            var panel = Panel(body, "Gamepad", new Vector2(445f, 0f), new Vector2(850f, 660f), "MANDO (PS5)");

            // --- Dibujo del mando ---
            var pad = UIKit.CreateRect("Controller", panel);
            UIKit.Place(pad, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(560f, 250f));
            Shape(pad, "GripL", new Vector2(-180f, -45f), new Vector2(150f, 150f), PadBody, 75f);
            Shape(pad, "GripR", new Vector2(180f, -45f), new Vector2(150f, 150f), PadBody, 75f);
            Shape(pad, "BumperL", new Vector2(-190f, 112f), new Vector2(130f, 34f), WordRunnerPalette.Hex("#8E93A8"), 16f, "L1");
            Shape(pad, "BumperR", new Vector2(190f, 112f), new Vector2(130f, 34f), WordRunnerPalette.Hex("#8E93A8"), 16f, "R1");
            Shape(pad, "Body", new Vector2(0f, 10f), new Vector2(540f, 190f), PadBody, 70f);
            Shape(pad, "Touchpad", new Vector2(0f, 52f), new Vector2(200f, 96f), WordRunnerPalette.Hex("#8E93A8"), 18f);
            Shape(pad, "Options", new Vector2(128f, 70f), new Vector2(26f, 14f), PadDark, 7f);
            Shape(pad, "Create", new Vector2(-128f, 70f), new Vector2(26f, 14f), PadDark, 7f);
            Shape(pad, "StickL", new Vector2(-82f, -40f), new Vector2(66f, 66f), PadDark, 33f).GetComponent<Image>().sprite = UIKit.Circle;
            Shape(pad, "StickR", new Vector2(82f, -40f), new Vector2(66f, 66f), PadDark, 33f).GetComponent<Image>().sprite = UIKit.Circle;
            Shape(pad, "PS", new Vector2(0f, -36f), new Vector2(26f, 26f), PadDark, 13f).GetComponent<Image>().sprite = UIKit.Circle;
            // Cruceta
            Shape(pad, "DpadV", new Vector2(-190f, 18f), new Vector2(26f, 78f), WordRunnerPalette.Hex("#3A3E55"), 6f);
            Shape(pad, "DpadH", new Vector2(-190f, 18f), new Vector2(78f, 26f), WordRunnerPalette.Hex("#3A3E55"), 6f);
            // Botones de acción
            PadButton(pad, "Triangle", new Vector2(190f, 50f), PadGlyphs.Triangle, PadTriangle, 34f);
            PadButton(pad, "Circle", new Vector2(226f, 16f), PadGlyphs.Circle, PadCircle, 34f);
            PadButton(pad, "Cross", new Vector2(190f, -18f), PadGlyphs.Cross, PadCross, 34f);
            PadButton(pad, "Square", new Vector2(154f, 16f), PadGlyphs.Square, PadSquare, 34f);
            Label(pad, "OPTIONS", new Vector2(98f, 82f), 70f, 13f, PadDark, TextAlignmentOptions.Center, anchorCenter: true);

            // --- Lista de acciones ---
            float y = -340f;
            void Row(string action, string buttonLabel, Sprite glyph, Color color)
            {
                Rows.Add("Mando: " + action);
                var row = UIKit.CreateRect($"PadRow_{action}", panel);
                UIKit.Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, y), new Vector2(780f, 40f));
                if (glyph != null) PadButton(row, "Glyph", new Vector2(20f, 0f), glyph, color, 20f, leftAnchored: true);
                else
                {
                    var chip = Shape(row, "Chip", new Vector2(0f, 0f), new Vector2(170f, 34f), new Color(1f, 1f, 1f, 0.16f), 14f, buttonLabel, leftAnchored: true);
                    chip.GetComponentInChildren<TextMeshProUGUI>().color = WordRunnerPalette.Text;
                }
                Label(row, glyph != null ? buttonLabel : "", new Vector2(70f, 0f), 130f, 21f, color, TextAlignmentOptions.Left);
                Label(row, action, new Vector2(210f, 0f), 570f, 23f, WordRunnerPalette.Text, TextAlignmentOptions.Left);
                y -= 40f;
            }
            Row("Moverse (y elegir palabras en el editor)", "Stick / Cruceta", null, WordRunnerPalette.Text);
            Row("Saltar · agarrar o soltar en el editor", "Cruz", PadGlyphs.Cross, PadCross);
            Row("Enviar la oración", "Triángulo", PadGlyphs.Triangle, PadTriangle);
            Row("Quitar la última palabra", "Cuadrado", PadGlyphs.Square, PadSquare);
            Row("Volver (en los menús)", "Círculo", PadGlyphs.Circle, PadCircle);
            Row("Escuchar la oración", "L1", null, WordRunnerPalette.Text);
            Row("Modo editor (ordenar la oración)", "R1", null, WordRunnerPalette.Text);
            Row("Pausa", "OPTIONS", null, WordRunnerPalette.Text);
        }

        // ------------------------------------------------------------------
        // Ayudantes
        // ------------------------------------------------------------------
        private static RectTransform Panel(RectTransform parent, string name, Vector2 pos, Vector2 size, string title)
        {
            var p = UIKit.CreateRect(name, parent);
            UIKit.Place(p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            UIKit.AddImage(p, WordRunnerPalette.Panel, 36f);
            var t = UIKit.AddText(UIKit.CreateRect("Title", p), title, 26f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(600f, 40f));
            t.characterSpacing = 6f;
            return p;
        }

        private static RectTransform Shape(RectTransform parent, string name, Vector2 pos, Vector2 size, Color color, float round,
                                           string label = null, bool leftAnchored = false)
        {
            var rt = UIKit.CreateRect(name, parent);
            if (leftAnchored) UIKit.Place(rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), pos, size);
            else UIKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            UIKit.AddImage(rt, color, round);
            if (label != null)
            {
                var t = UIKit.AddText(UIKit.CreateRect("Text", rt), label, Mathf.Min(20f, size.y * 0.6f), PadDark, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
                UIKit.Stretch(t.rectTransform);
            }
            return rt;
        }

        /// <summary>Botón redondo oscuro con el símbolo de PlayStation en su color.</summary>
        private static void PadButton(RectTransform parent, string name, Vector2 pos, Sprite glyph, Color color, float radius, bool leftAnchored = false)
        {
            var b = Shape(parent, name, pos, new Vector2(radius * 2f, radius * 2f), PadDark, radius, null, leftAnchored);
            b.GetComponent<Image>().sprite = UIKit.Circle;
            var g = UIKit.CreateRect("Glyph", b);
            UIKit.Stretch(g, radius * 0.38f);
            var img = g.gameObject.AddComponent<Image>();
            img.sprite = glyph;
            img.color = color;
            img.preserveAspect = true;
        }

        private static TextMeshProUGUI Label(RectTransform parent, string text, Vector2 pos, float width, float size, Color color,
                                             TextAlignmentOptions align, bool anchorCenter = false)
        {
            var rt = UIKit.CreateRect("Label", parent);
            if (anchorCenter) UIKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(width, size * 1.6f));
            else UIKit.Place(rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), pos, new Vector2(width, 44f));
            var t = UIKit.AddText(rt, text, size, color, FontStyles.Bold, align, UITheme.Current.bodyFont);
            t.enableWordWrapping = false;
            return t;
        }
    }

    /// <summary>Símbolos de los botones de PlayStation dibujados por código (blancos, se tiñen con Image.color).</summary>
    public static class PadGlyphs
    {
        private static Sprite _cross, _circle, _square, _triangle;
        public static Sprite Cross => _cross != null ? _cross : (_cross = Build(CrossDist));
        public static Sprite Circle => _circle != null ? _circle : (_circle = Build(CircleDist));
        public static Sprite Square => _square != null ? _square : (_square = Build(SquareDist));
        public static Sprite Triangle => _triangle != null ? _triangle : (_triangle = Build(TriangleDist));

        private const int Size = 64;
        private const float Stroke = 4.2f;

        private static float CircleDist(Vector2 p) => Mathf.Abs(p.magnitude - 21f);
        private static float SquareDist(Vector2 p) => Mathf.Abs(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - 19f);
        private static float CrossDist(Vector2 p)
        {
            float d1 = Seg(p, new Vector2(-19f, -19f), new Vector2(19f, 19f));
            float d2 = Seg(p, new Vector2(-19f, 19f), new Vector2(19f, -19f));
            return Mathf.Min(d1, d2);
        }
        private static float TriangleDist(Vector2 p)
        {
            Vector2 a = new(0f, 22f), b = new(-22f, -16f), c = new(22f, -16f);
            return Mathf.Min(Seg(p, a, b), Mathf.Min(Seg(p, b, c), Seg(p, c, a)));
        }

        private static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        private static Sprite Build(System.Func<Vector2, float> dist)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    // 4x4 muestras por píxel para bordes suaves.
                    float cov = 0f;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                        {
                            var p = new Vector2(x + (sx + 0.5f) / 4f - Size / 2f, y + (sy + 0.5f) / 4f - Size / 2f);
                            if (dist(p) <= Stroke) cov += 1f / 16f;
                        }
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cov * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
