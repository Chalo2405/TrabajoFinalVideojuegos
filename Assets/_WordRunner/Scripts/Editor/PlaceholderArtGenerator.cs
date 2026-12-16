// ============================================================================
// Genera arte pixel y sonidos PLACEHOLDER por código, para que el proyecto
// funcione de punta a punta sin descargar nada. Cuando importen los packs de
// Kenney (CC0), basta con reemplazar los sprites en prefabs, Rule Tile y clips.
// Los PNG se guardan en Art/Generated (16 PPU, Point, sin compresión).
// Los WAV se guardan en Audio/Generated.
// ============================================================================
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.EditorTools
{
    internal static class PlaceholderArtGenerator
    {
        public const int PPU = 16;

        // ---------------- Paleta del arte ----------------
        private static readonly Color32 Clear = new(0, 0, 0, 0);
        private static readonly Color32 Outline = Hex("#1B1F3B");
        private static readonly Color32 GrassLight = Hex("#9BE564");
        private static readonly Color32 Grass = Hex("#5BBF4A");
        private static readonly Color32 GrassDark = Hex("#3E8F3A");
        private static readonly Color32 Dirt = Hex("#7A4E2D");
        private static readonly Color32 DirtDark = Hex("#5E3A20");
        private static readonly Color32 DirtLight = Hex("#94623A");
        private static readonly Color32 Wood = Hex("#B9773E");
        private static readonly Color32 WoodDark = Hex("#7C4A22");
        private static readonly Color32 WoodLight = Hex("#DE9A57");
        private static readonly Color32 Metal = Hex("#C9CEDB");
        private static readonly Color32 MetalDark = Hex("#7D8399");

        private static Color32 Hex(string h) => (Color32)WordRunnerPalette.Hex(h);

        // =====================================================================
        // Lienzo de píxeles
        // =====================================================================
        private sealed class Canvas
        {
            public readonly int W, H;
            public readonly Color32[] Px;
            public Canvas(int w, int h) { W = w; H = h; Px = new Color32[w * h]; }

            // (x, y) con y=0 abajo, como las texturas de Unity.
            public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c; }
            public Color32 Get(int x, int y) => Px[y * W + x];
            public void Rect(int x0, int y0, int w, int h, Color32 c)
            {
                for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) Set(x, y, c);
            }

            /// <summary>Dibuja arte ASCII: la primera fila del array es la de ARRIBA.</summary>
            public void Ascii(string[] rows, Func<char, Color32?> palette, int offX = 0, int offY = 0)
            {
                for (int r = 0; r < rows.Length; r++)
                {
                    int y = H - 1 - r - offY;
                    for (int x = 0; x < rows[r].Length; x++)
                    {
                        var c = palette(rows[r][x]);
                        if (c.HasValue) Set(x + offX, y, c.Value);
                    }
                }
            }
        }

        private static void Save(Canvas c, string name, Vector2 pivot, Vector4 border = default,
                                 bool repeat = false, bool fullRect = false)
        {
            BuilderUtil.EnsureFolder(BuilderUtil.ArtGenerated);
            var tex = new Texture2D(c.W, c.H, TextureFormat.RGBA32, false);
            tex.SetPixels32(c.Px);
            tex.Apply();
            string assetPath = $"{BuilderUtil.ArtGenerated}/{name}.png";
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

            var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteBorder = border;
            s.spriteMeshType = fullRect || border != Vector4.zero ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            s.spriteGenerateFallbackPhysicsShape = true;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
        }

        // =====================================================================
        // Entrada
        // =====================================================================
        public static void GenerateAll()
        {
            var rng = new System.Random(1234);
            GenerateTiles(rng);
            GenerateProps();
            GeneratePlayer();
            GenerateBackgrounds(rng);
            GenerateAudio();
            AssetDatabase.Refresh();
            Debug.Log("[Builder] Arte y audio placeholder generados.");
        }

        // ---------------- Tiles ----------------
        private static void GenerateTiles(System.Random rng)
        {
            // Tierra
            var dirt = new Canvas(16, 16);
            dirt.Rect(0, 0, 16, 16, Dirt);
            for (int i = 0; i < 18; i++) dirt.Set(rng.Next(16), rng.Next(16), rng.Next(2) == 0 ? DirtDark : DirtLight);
            Save(dirt, "tile_dirt", new Vector2(0.5f, 0.5f));

            // Hierba (superficie): tierra + 4-5 filas de césped arriba con borde irregular
            var grass = new Canvas(16, 16);
            grass.Rect(0, 0, 16, 16, Dirt);
            for (int i = 0; i < 14; i++) grass.Set(rng.Next(16), rng.Next(11), rng.Next(2) == 0 ? DirtDark : DirtLight);
            for (int x = 0; x < 16; x++)
            {
                int depth = 4 + ((x * 7 + 3) % 3 == 0 ? 1 : 0);
                for (int y = 15; y > 15 - depth; y--) grass.Set(x, y, Grass);
                grass.Set(x, 15 - depth, GrassDark);
                grass.Set(x, 15, GrassLight);
            }
            Save(grass, "tile_grass", new Vector2(0.5f, 0.5f));

            // Plataforma de madera (one-way): solo la mitad superior tiene píxeles
            var plank = new Canvas(16, 16);
            plank.Rect(0, 10, 16, 6, Wood);
            plank.Rect(0, 15, 16, 1, WoodLight);
            plank.Rect(0, 10, 16, 1, WoodDark);
            plank.Set(3, 12, WoodDark); plank.Set(12, 13, WoodDark);
            plank.Rect(0, 11, 1, 4, WoodDark); plank.Rect(15, 11, 1, 4, WoodDark);
            Save(plank, "tile_platform", new Vector2(0.5f, 0.5f));

            // Plataforma móvil (3 tiles de ancho, medio tile de alto)
            var mov = new Canvas(48, 8);
            mov.Rect(0, 0, 48, 8, MetalDark);
            mov.Rect(1, 1, 46, 6, Metal);
            mov.Rect(1, 6, 46, 1, Color.white);
            for (int x = 4; x < 48; x += 8) { mov.Set(x, 3, MetalDark); mov.Set(x + 1, 3, MetalDark); }
            mov.Rect(0, 0, 48, 1, Outline);
            Save(mov, "platform_moving", new Vector2(0.5f, 0.5f));
        }

        // ---------------- Objetos ----------------
        private static void GenerateProps()
        {
            // Pinchos (mitad inferior)
            var spikes = new Canvas(16, 16);
            for (int k = 0; k < 4; k++)
            {
                int cx = k * 4 + 2;
                for (int y = 0; y < 8; y++)
                {
                    int half = Mathf.Max(0, (8 - y) / 4);
                    for (int x = cx - half - 1; x <= cx + half; x++) spikes.Set(x, y, y > 5 ? Color.white : Metal);
                    spikes.Set(cx - half - 2, y, MetalDark);
                }
            }
            spikes.Rect(0, 0, 16, 2, MetalDark);
            Save(spikes, "spikes", new Vector2(0.5f, 0.5f));

            // Puerta cerrada / abierta (16x32, pivote abajo)
            Color32 stone = Hex("#5A5F7A"), stoneDark = Hex("#3C405A"), doorWood = Hex("#8C5A2B"), inside = Hex("#0B0E1F");
            var doorClosed = new Canvas(16, 32);
            var doorOpen = new Canvas(16, 32);
            foreach (var d in new[] { doorClosed, doorOpen })
            {
                d.Rect(1, 0, 14, 26, stone);
                for (int x = 3; x < 13; x++) d.Set(x, 26 + (x > 4 && x < 11 ? 2 : 1), stone);
                d.Rect(2, 26, 12, 2, stone);
                d.Rect(1, 0, 1, 26, stoneDark); d.Rect(14, 0, 1, 26, stoneDark);
            }
            doorClosed.Rect(3, 0, 10, 25, doorWood);
            for (int y = 0; y < 25; y += 4) doorClosed.Rect(3, y, 10, 1, WoodDark);
            doorClosed.Rect(10, 11, 2, 2, Hex("#FFD166"));
            doorOpen.Rect(3, 0, 10, 25, inside);
            doorOpen.Rect(5, 2, 6, 20, Hex("#2EC4B6"));
            doorOpen.Rect(6, 4, 4, 16, Hex("#BFFCF4"));
            Save(doorClosed, "door_closed", new Vector2(0.5f, 0f));
            Save(doorOpen, "door_open", new Vector2(0.5f, 0f));

            // Bandera de checkpoint
            var flagOff = new Canvas(16, 32);
            var flagOn = new Canvas(16, 32);
            foreach (var f in new[] { flagOff, flagOn })
            {
                f.Rect(4, 0, 2, 30, MetalDark);
                f.Rect(3, 0, 4, 2, Outline);
            }
            for (int y = 0; y < 8; y++)
            {
                int len = 9 - y / 2;
                flagOff.Rect(6, 21 + y, len, 1, Hex("#6C7293"));
                flagOn.Rect(6, 21 + y, len, 1, Hex("#2EC4B6"));
            }
            flagOn.Rect(6, 28, 8, 1, Hex("#BFFCF4"));
            Save(flagOff, "flag_off", new Vector2(0.5f, 0f));
            Save(flagOn, "flag_on", new Vector2(0.5f, 0f));

            // Globo de palabra (9-slice): panel #0D1B2A con borde claro
            var bubble = new Canvas(24, 16);
            Color32 panel = new(0x0D, 0x1B, 0x2A, 220), rim = new(255, 255, 255, 150);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 24; x++)
                {
                    int dx = Mathf.Min(x, 23 - x), dy = Mathf.Min(y, 15 - y);
                    bool corner = dx + dy < 3;
                    if (corner) continue;
                    bool edge = dx == 0 || dy == 0 || dx + dy == 3;
                    bubble.Set(x, y, edge ? rim : panel);
                }
            Save(bubble, "word_bubble", new Vector2(0.5f, 0.5f), new Vector4(6, 6, 6, 6));

            // Punto suave para partículas
            var dot = new Canvas(8, 8);
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(4, 4)) / 4f;
                    byte a = (byte)(Mathf.Clamp01(1f - d) * 255);
                    dot.Set(x, y, new Color32(255, 255, 255, a));
                }
            Save(dot, "particle_dot", new Vector2(0.5f, 0.5f));

            // Decoración: arbusto, farol, flor, cartel
            var bush = new Canvas(16, 8);
            bush.Ascii(new[]
            {
                "....gggg..ggg...",
                "..gggGGgggGggg..",
                ".gGggggGgggggGg.",
                "gggGgggggGggggGg",
                "gGgggGggggggGggg",
                "ggggggggGggggggg",
                "dggggdggggggdggd",
                "dddddddddddddddd",
            }, ch => ch switch { 'g' => Grass, 'G' => GrassLight, 'd' => GrassDark, _ => null });
            Save(bush, "deco_bush", new Vector2(0.5f, 0f));

            var lamp = new Canvas(8, 24);
            lamp.Rect(3, 0, 2, 18, Outline);
            lamp.Rect(2, 0, 4, 2, Outline);
            lamp.Rect(1, 18, 6, 1, Outline);
            lamp.Rect(1, 19, 6, 4, Hex("#FFD166"));
            lamp.Rect(2, 20, 4, 2, Hex("#FFF3C4"));
            lamp.Rect(1, 23, 6, 1, Outline);
            Save(lamp, "deco_lamp", new Vector2(0.5f, 0f));

            var flower = new Canvas(8, 8);
            flower.Ascii(new[]
            {
                "..p..p..",
                ".pyp.pyp",
                "..p..p..",
                "..g..g..",
                ".gg..g..",
                "..g.gg..",
                "..g..g..",
                "..g..g..",
            }, ch => ch switch { 'p' => Hex("#FF8FAB"), 'y' => Hex("#FFD166"), 'g' => Grass, _ => null });
            Save(flower, "deco_flower", new Vector2(0.5f, 0f));

            var sign = new Canvas(16, 16);
            sign.Rect(7, 0, 2, 10, WoodDark);
            sign.Rect(1, 8, 13, 6, Wood);
            sign.Rect(1, 13, 13, 1, WoodLight);
            sign.Rect(1, 8, 13, 1, WoodDark);
            for (int i = 0; i < 3; i++) sign.Rect(5 + i, 10 + (i == 1 ? 0 : 0), 1, 2, Outline);
            sign.Rect(14, 9, 1, 4, Wood); sign.Set(15, 11, Wood);
            Save(sign, "deco_sign", new Vector2(0.5f, 0f));

            // Trampolín (16x12): almohadilla roja, muelle metálico y base.
            var spring = new Canvas(16, 12);
            spring.Ascii(new[]
            {
                ".oooooooooooooo.",
                "orrrrrrrrrrrrrro",
                "oRRRRRRRRRRRRRRo",
                ".oooooooooooooo.",
                "....ommmmmmo....",
                ".....oddddo.....",
                "....ommmmmmo....",
                ".....oddddo.....",
                "....ommmmmmo....",
                "..oooooooooooo..",
                "..oMMMMMMMMMMo..",
                "..oooooooooooo..",
            }, ch => ch switch
            {
                'o' => Outline, 'r' => Hex("#F25F5C"), 'R' => Hex("#C2403D"),
                'm' => Metal, 'd' => MetalDark, 'M' => MetalDark, _ => (Color32?)null
            });
            Save(spring, "spring", new Vector2(0.5f, 0f));
        }

        // ---------------- Personaje (16x16, pivote en los pies) ----------------
        private static readonly string[] BodyTop =
        {
            "................",
            ".....oooooo.....",
            "....obbbbbbo....",
            "...obbbbbbbbo...",
            "...obbbbbbbbo...",
        };

        private static string[] Frame(string eyes1, string eyes2, string feet, bool lowered = false)
        {
            var rows = new System.Collections.Generic.List<string>(BodyTop)
            {
                eyes1,
                eyes2,
                "...ocbbbbbbco...",
                "...obbbbbbbbo...",
                "...osssssssso...",
                "...obbbbbbbbo...",
                "....obbbbbbo....",
                ".....oooooo.....",
                feet,
            };
            if (lowered) { rows.RemoveAt(0); rows.Insert(0, "................"); rows.Insert(0, "................"); rows.RemoveAt(rows.Count - 2); }
            while (rows.Count < 16) rows.Insert(0, "................");
            return rows.ToArray();
        }

        private static void GeneratePlayer()
        {
            Color32? Pal(char ch) => ch switch
            {
                'o' => Outline,
                'b' => Hex("#EDE7FF"),
                'c' => Hex("#FF8FAB"),
                'e' => Outline,
                'w' => Color.white,
                's' => Hex("#FFB703"),
                _ => null
            };

            const string eyesOpen1 = "...obbewbbewo...";
            const string eyesOpen2 = "...obbeebbeeo...";
            const string eyesBlink1 = "...obbbbbbbbo...";
            const string eyesBlink2 = "...obeebbeebo...";
            const string eyesUp1 = "...obbwebbweo...";
            const string eyesHurt1 = "...obebbbebbo...";
            const string eyesHurt2 = "...obbebbbebo...";

            var frames = new (string name, string[] rows)[]
            {
                ("player_idle_0", Frame(eyesOpen1, eyesOpen2, ".....oo..oo.....")),
                ("player_idle_1", Frame(eyesBlink1, eyesBlink2, ".....oo..oo.....")),
                ("player_run_0",  Frame(eyesOpen1, eyesOpen2, "....oo....oo....")),
                ("player_run_1",  Frame(eyesOpen1, eyesOpen2, "......oooo......")),
                ("player_jump",   Frame(eyesUp1, eyesOpen2, "......oooo......")),
                ("player_fall",   Frame(eyesOpen1, eyesOpen2, "...oo......oo...")),
                ("player_land",   Frame(eyesBlink1, eyesBlink2, "....ooo..ooo....")),
                ("player_hurt",   Frame(eyesHurt1, eyesHurt2, "....oo....oo....")),
            };
            foreach (var (name, rows) in frames)
            {
                var c = new Canvas(16, 16);
                c.Ascii(rows, Pal);
                Save(c, name, new Vector2(0.5f, 0f));
            }
        }

        // ---------------- Fondos parallax (tileables en X) ----------------
        private static void GenerateBackgrounds(System.Random rng)
        {
            Color top = WordRunnerPalette.SkyTop, bottom = WordRunnerPalette.SkyBottom;

            // Cielo: degradado #1B1F3B -> #3B3F75 con estrellas
            var sky = new Canvas(64, 256);
            for (int y = 0; y < 256; y++)
            {
                Color32 c = Color.Lerp(bottom, top, y / 255f);
                sky.Rect(0, y, 64, 1, c);
            }
            for (int i = 0; i < 70; i++)
            {
                int x = rng.Next(64), y = 60 + rng.Next(196);
                byte b = (byte)(150 + rng.Next(105));
                sky.Set(x, y, new Color32(b, b, 255, 255));
            }
            Save(sky, "bg_sky", new Vector2(0.5f, 0.5f), repeat: true, fullRect: true);

            // Perspectiva atmosférica: lo lejano más claro (cerca del cielo), lo cercano más oscuro.
            SaveSilhouette("bg_mountains", 128, 72, Hex("#5A5FA8"), rng, baseH: 26, amps: new[] { 18f, 9f, 4f }, freqs: new[] { 1, 3, 7 });
            SaveSilhouette("bg_hills", 128, 56, Hex("#3A3E82"), rng, baseH: 22, amps: new[] { 8f, 5f, 2f }, freqs: new[] { 2, 4, 9 });

            // Árboles cercanos (pinos)
            var trees = new Canvas(128, 56);
            Color32 treeCol = Hex("#1E2152");
            trees.Rect(0, 0, 128, 10, treeCol);
            int[] treeX = { 6, 24, 37, 58, 71, 92, 110, 121 };
            foreach (int tx in treeX)
            {
                int h = 26 + rng.Next(20);
                for (int y = 0; y < h; y++)
                {
                    int half = Mathf.Max(1, (h - y) / 3);
                    for (int x = tx - half; x <= tx + half; x++) trees.Set((x + 128) % 128, y + 6, treeCol);
                }
            }
            Save(trees, "bg_trees", new Vector2(0.5f, 0f), repeat: true, fullRect: true);

            // --- Fondos por tema (un cielo propio por mapa y siluetas neutras que se tiñen) ---
            SaveSky("bg_sky_sunset", Hex("#3B2A5A"), Hex("#FF9E7A"), rng, 25, new Color32(255, 230, 200, 255));
            SaveSky("bg_sky_dawn", Hex("#173350"), Hex("#7FD8E0"), rng, 45, new Color32(220, 250, 255, 255));
            SaveSky("bg_sky_day", Hex("#4A5BB0"), Hex("#C8B6FF"), rng, 15, new Color32(255, 255, 255, 255));
            SaveSky("bg_sky_cave", Hex("#0B061C"), Hex("#2A1650"), rng, 60, new Color32(120, 240, 255, 255));
            SaveSky("bg_sky_pink", Hex("#5E4A9C"), Hex("#FFC8E8"), rng, 35, new Color32(255, 240, 250, 255));
            var white = new Color32(255, 255, 255, 255);
            SaveSilhouette("bg_mountains_n", 128, 72, white, new System.Random(11), baseH: 26, amps: new[] { 18f, 9f, 4f }, freqs: new[] { 1, 3, 7 });
            SaveSilhouette("bg_hills_n", 128, 56, white, new System.Random(12), baseH: 22, amps: new[] { 8f, 5f, 2f }, freqs: new[] { 2, 4, 9 });
            var treesN = new Canvas(128, 56);
            treesN.Rect(0, 0, 128, 10, white);
            var trng = new System.Random(13);
            foreach (int tx in treeX)
            {
                int h = 26 + trng.Next(20);
                for (int y = 0; y < h; y++)
                {
                    int half = Mathf.Max(1, (h - y) / 3);
                    for (int x = tx - half; x <= tx + half; x++) treesN.Set((x + 128) % 128, y + 6, white);
                }
            }
            Save(treesN, "bg_trees_n", new Vector2(0.5f, 0f), repeat: true, fullRect: true);
        }

        /// <summary>Cielo en degradado (abajo -> arriba) con estrellas o destellos.</summary>
        private static void SaveSky(string name, Color32 top, Color32 bottom, System.Random rng, int stars, Color32 star)
        {
            var sky = new Canvas(64, 256);
            for (int y = 0; y < 256; y++) sky.Rect(0, y, 64, 1, Color32.Lerp(bottom, top, y / 255f));
            for (int i = 0; i < stars; i++)
            {
                int x = rng.Next(64), y = 90 + rng.Next(166);
                sky.Set(x, y, star);
            }
            Save(sky, name, new Vector2(0.5f, 0.5f), repeat: true, fullRect: true);
        }

        private static void SaveSilhouette(string name, int w, int h, Color32 col, System.Random rng, int baseH, float[] amps, int[] freqs)
        {
            var c = new Canvas(w, h);
            var phases = new float[amps.Length];
            for (int i = 0; i < phases.Length; i++) phases[i] = (float)rng.NextDouble() * Mathf.PI * 2f;
            for (int x = 0; x < w; x++)
            {
                float height = baseH;
                for (int i = 0; i < amps.Length; i++)
                    height += amps[i] * Mathf.Sin(2f * Mathf.PI * freqs[i] * x / w + phases[i]);
                int hh = Mathf.Clamp(Mathf.RoundToInt(height), 1, h);
                c.Rect(x, 0, 1, hh, col);
            }
            Save(c, name, new Vector2(0.5f, 0f), repeat: true, fullRect: true);
        }

        // =====================================================================
        // Audio (WAV 16-bit mono)
        // =====================================================================
        private const int SampleRate = 22050;

        private static void GenerateAudio()
        {
            BuilderUtil.EnsureFolder(BuilderUtil.AudioGenerated);
            WriteWav("sfx_pickup", Synth(0.16f, t => Square(Mathf.Lerp(880, 1320, Step(t, 0.06f)), t) * Env(t, 0.16f, 0.005f)));
            WriteWav("sfx_reject", Synth(0.12f, t => Square(220, t) * Env(t, 0.12f, 0.005f) * 0.6f));
            WriteWav("sfx_discard", Synth(0.14f, t => Square(Mathf.Lerp(600, 280, t / 0.14f), t) * Env(t, 0.14f, 0.005f)));
            WriteWav("sfx_jump", Synth(0.12f, t => Square(Mathf.Lerp(320, 720, t / 0.12f), t) * Env(t, 0.12f, 0.003f) * 0.6f));
            WriteWav("sfx_correct", Synth(0.5f, t => Arp(t, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.1f) * Env(t, 0.5f, 0.005f)));
            WriteWav("sfx_wrong", Synth(0.38f, t => (Square(150, t) + Square(158, t)) * 0.5f * Env(t, 0.38f, 0.01f)));
            WriteWav("sfx_hurt", Synth(0.28f, t => (Noise() * 0.5f + Square(Mathf.Lerp(260, 90, t / 0.28f), t) * 0.5f) * Env(t, 0.28f, 0.002f)));
            WriteWav("sfx_door", Synth(0.7f, t => Arp(t, new[] { 392f, 523.25f, 659.25f, 783.99f, 1046.5f }, 0.12f) * Env(t, 0.7f, 0.005f)));
            WriteWav("sfx_checkpoint", Synth(0.3f, t => Arp(t, new[] { 659.25f, 987.77f }, 0.1f) * Env(t, 0.3f, 0.005f)));
            WriteWav("sfx_level_complete", Synth(1.2f, t => Arp(t, new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f, 1318.5f }, 0.15f) * Env(t, 1.2f, 0.005f)));
            WriteWav("music_level_01", Music(new[] { 220f, 174.61f, 261.63f, 196f }, 92));
            WriteWav("music_level_02", Music(new[] { 261.63f, 220f, 174.61f, 196f }, 104));
        }

        private static readonly System.Random NoiseRng = new(99);
        private static float Noise() => (float)NoiseRng.NextDouble() * 2f - 1f;
        private static float Step(float t, float at) => t < at ? 0f : 1f;
        private static float Square(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t) >= 0 ? 0.35f : -0.35f;
        private static float Sine(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);
        private static float Env(float t, float dur, float attack) =>
            Mathf.Clamp01(t / attack) * Mathf.Clamp01(1f - t / dur);
        private static float Arp(float t, float[] notes, float noteLen)
        {
            int i = Mathf.Min(notes.Length - 1, (int)(t / noteLen));
            return Square(notes[i], t) * 0.8f;
        }

        private static float[] Synth(float duration, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = f(i / (float)SampleRate);
            return data;
        }

        /// <summary>Bucle musical suave: acordes de pad + arpegio, 8 compases.</summary>
        private static float[] Music(float[] roots, int bpm)
        {
            float beat = 60f / bpm;
            int bars = 8;
            float dur = bars * 4 * beat;
            return Synth(dur, t =>
            {
                int bar = (int)(t / (4 * beat)) % bars;
                float root = roots[bar % roots.Length];
                float pad = (Sine(root, t) + Sine(root * 1.25f, t) + Sine(root * 1.5f, t)) * 0.08f;
                float sixteenth = beat / 2f;
                int step = (int)(t / sixteenth);
                float local = t - step * sixteenth;
                float[] arpRatios = { 2f, 2.5f, 3f, 4f, 3f, 2.5f };
                float note = root * arpRatios[step % arpRatios.Length];
                float pluck = Sine(note, t) * Mathf.Exp(-local * 9f) * 0.12f;
                float bass = Sine(root / 2f, t) * 0.1f * (local < sixteenth * 0.9f && step % 4 == 0 ? 1f : 0.4f);
                return pad + pluck + bass;
            });
        }

        private static void WriteWav(string name, float[] samples)
        {
            string assetPath = $"{BuilderUtil.AudioGenerated}/{name}.wav";
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            using (var fs = new FileStream(full, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                int byteCount = samples.Length * 2;
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + byteCount);
                bw.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1);           // PCM
                bw.Write((short)1);           // mono
                bw.Write(SampleRate);
                bw.Write(SampleRate * 2);     // byte rate
                bw.Write((short)2);           // block align
                bw.Write((short)16);          // bits
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(byteCount);
                foreach (var s in samples) bw.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32000));
            }
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
