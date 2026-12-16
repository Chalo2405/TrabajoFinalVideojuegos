// ============================================================================
// Tienda - Genera el pixel art de los personajes (16x16, pivote en los pies, 16 PPU,
// filtro Point: igual que el jugador original) y el CharacterCatalog con su nivel
// mínimo y su precio. Cada personaje tiene los 8 fotogramas de las animaciones
// (idle x2, run x2, jump, fall, land, hurt), cambiando ojos y patas como el original.
//
//   Malvavisco (base) · Rana Saltarina · Michi, el gatito naranja · Pingüi
//   Conejita Lila · Robi
//
// Menú: WordRunner > Personajes > Generar personajes y catálogo.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WordRunner.Characters;
using WordRunner.Core;

namespace WordRunner.EditorTools
{
    public static class CharacterArtGenerator
    {
        public const string Folder = BuilderUtil.ArtGenerated + "/Characters";
        public const string CatalogPath = BuilderUtil.Root + "/Resources/Characters/CharacterCatalog.asset";

        private static Color32 Hex(string h) => (Color32)WordRunnerPalette.Hex(h);
        private static readonly Color32 Outline = new(0x1B, 0x1F, 0x3B, 255);

        /// <summary>Un personaje: cuerpo en ASCII con {E1}/{E2} (ojos) y la paleta de cada letra.</summary>
        private sealed class Design
        {
            public string id, nameEs, description;
            public int level, price;
            public Color accent;
            public string[] body;                                  // filas de arriba a abajo, sin las patas
            public Dictionary<string, (string e1, string e2)> eyes; // open, blink, up, hurt (filas completas)
            public Dictionary<char, Color32> palette;
        }

        // Patas (la última fila, apoyada en el suelo): igual que el personaje original.
        private static readonly Dictionary<string, string> Feet = new()
        {
            { "idle", ".....ff..ff....." },
            { "run0", "....ff....ff...." },
            { "run1", "......ffff......" },
            { "jump", "......ffff......" },
            { "fall", "...ff......ff..." },
            { "land", "....fff..fff...." },
            { "hurt", "....ff....ff...." },
        };

        // (nombre del fotograma, expresión de los ojos, patas) en el orden de CharacterCatalog.FrameNames.
        private static readonly (string frame, string eyes, string feet)[] Frames =
        {
            ("idle_0", "open", "idle"), ("idle_1", "blink", "idle"), ("run_0", "open", "run0"), ("run_1", "open", "run1"),
            ("jump", "up", "jump"), ("fall", "open", "fall"), ("land", "blink", "land"), ("hurt", "hurt", "hurt"),
        };

        [MenuItem("WordRunner/Personajes/Generar personajes y catálogo")]
        public static void GenerateMenu() => Generate();

        public static void Batch()
        {
            try { Generate(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static CharacterCatalog Generate()
        {
            BuilderUtil.EnsureFolder(Folder);
            BuilderUtil.EnsureFolder(BuilderUtil.Root + "/Resources/Characters");
            var catalog = ScriptableObject.CreateInstance<CharacterCatalog>();

            // Personaje base: reutiliza los sprites del jugador original (los usa el Animator).
            var blob = new CharacterDefinition
            {
                id = CharacterCatalog.DefaultId, nameEs = "Malvavisco", requiredLevel = 1, price = 0,
                description = "El corredor original: suave, rápido y valiente.", accent = WordRunnerPalette.Determiner,
                frames = new Sprite[CharacterCatalog.FrameCount]
            };
            for (int i = 0; i < CharacterCatalog.FrameCount; i++) blob.frames[i] = BuilderUtil.Sprite("player_" + CharacterCatalog.FrameNames[i]);
            catalog.characters.Add(blob);

            foreach (var d in Designs())
            {
                var def = new CharacterDefinition
                {
                    id = d.id, nameEs = d.nameEs, description = d.description, requiredLevel = d.level, price = d.price,
                    accent = d.accent, frames = new Sprite[CharacterCatalog.FrameCount]
                };
                for (int i = 0; i < Frames.Length; i++)
                {
                    var (frame, eyes, feet) = Frames[i];
                    def.frames[i] = Draw(d, $"{d.id}_{frame}", eyes, Feet[feet]);
                }
                catalog.characters.Add(def);
            }

            var saved = BuilderUtil.CreateOrReplaceAsset(catalog, CatalogPath);
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Personajes] {saved.characters.Count} personajes generados en {Folder}");
            return saved;
        }

        private static Sprite Draw(Design d, string name, string eyes, string feet)
        {
            var rows = new List<string>();
            foreach (var r in d.body)
                rows.Add(r == "{E1}" ? d.eyes[eyes].e1 : r == "{E2}" ? d.eyes[eyes].e2 : r);
            rows.Add(feet);
            while (rows.Count < 16) rows.Insert(0, "................");

            var px = new Color32[16 * 16];
            for (int r = 0; r < 16; r++)
            {
                string row = rows[r];
                if (row.Length != 16) throw new InvalidOperationException($"{name}: la fila {r} mide {row.Length} (\"{row}\")");
                for (int x = 0; x < 16; x++)
                {
                    char ch = row[x];
                    if (ch == '.') continue;
                    Color32 c = ch == 'o' || ch == 'e' ? Outline : d.palette.TryGetValue(ch, out var pc) ? pc : Outline;
                    px[(15 - r) * 16 + x] = c;
                }
            }
            return Save(px, name);
        }

        private static Sprite Save(Color32[] px, string name)
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            string assetPath = $"{Folder}/{name}.png";
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

            var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PlaceholderArtGenerator.PPU;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = new Vector2(0.5f, 0f);
            s.spriteMeshType = SpriteMeshType.Tight;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        // =====================================================================
        // Diseños (16 columnas por fila; 'o' contorno, 'e' ojo, 'f' patas)
        // =====================================================================
        private static (string, string) Inner10(string a, string b) => ($"..ob{a}bo..", $"..ob{b}bo..");

        private static IEnumerable<Design> Designs()
        {
            Color32 white = Hex("#FFFFFF");

            // --- Rana Saltarina ---
            yield return new Design
            {
                id = "frog", nameEs = "Rana Saltarina", level = 2, price = 60, accent = WordRunnerPalette.Adjective,
                description = "Salta de palabra en palabra sin mojarse.",
                palette = new() { { 'b', Hex("#6BCB77") }, { 'l', Hex("#D8F5C8") }, { 'c', Hex("#FF8FAB") }, { 'W', white }, { 'f', Hex("#3E8F3A") } },
                eyes = new()
                {
                    { "open", ("..oWWWo..oWWWo..", "..oWeWo..oWeWo..") },
                    { "blink", ("..obbbo..obbbo..", "..oeeeo..oeeeo..") },
                    { "up", ("..oWeWo..oWeWo..", "..oWWWo..oWWWo..") },
                    { "hurt", ("..oeWeo..oeWeo..", "..oWeWo..oWeWo..") },
                },
                body = new[]
                {
                    "...ooo....ooo...",
                    "{E1}",
                    "{E2}",
                    "..obbbbbbbbbbo..",
                    ".obbbbbbbbbbbbo.",
                    ".obcbbbbbbbbcbo.",
                    ".obboooooooobbo.",
                    ".obbbbbbbbbbbbo.",
                    ".obllllllllllbo.",
                    "..obllllllllbo..",
                    "...oooooooooo...",
                },
            };

            // --- Michi, el gatito naranja ---
            yield return new Design
            {
                id = "cat", nameEs = "Michi", level = 3, price = 120, accent = Hex("#F4A340"),
                description = "Un gatito naranja curioso: ninguna palabra se le escapa.",
                palette = new() { { 'b', Hex("#F4A340") }, { 'd', Hex("#C96A24") }, { 'w', Hex("#FFF1DC") }, { 'p', Hex("#FF8FAB") }, { 'W', white }, { 'f', Hex("#C96A24") } },
                eyes = new()
                {
                    { "open", Inner10("eWbbbbeW", "eebbbbee") },
                    { "blink", Inner10("bbbbbbbb", "eebbbbee") },
                    { "up", Inner10("WebbbbWe", "eebbbbee") },
                    { "hurt", Inner10("ebebbebe", "bebbbbeb") },
                },
                body = new[]
                {
                    "...o........o...",
                    "..obo......obo..",
                    "..obpoooooopbo..",
                    "..obbbdbbdbbbo..",
                    "..obbbbbbbbbbo..",
                    "{E1}",
                    "{E2}",
                    "..obbwwppwwbbo..",
                    "..odbbwwwwbbdo..",
                    "..obbbwwwwbbbo..",
                    "...obbbbbbbbo...",
                    "....oooooooo....",
                },
            };

            // --- Pingüi ---
            yield return new Design
            {
                id = "penguin", nameEs = "Pingüi", level = 4, price = 200, accent = WordRunnerPalette.Noun,
                description = "Elegante y tranquilo, nunca resbala con la gramática.",
                palette = new() { { 'b', Hex("#3A3F6B") }, { 'w', Hex("#F8F9FA") }, { 'y', Hex("#FFB703") }, { 'f', Hex("#FFB703") } },
                eyes = new()
                {
                    { "open", ("...obwewwewbo...", "...obwwwwwwbo...") },
                    { "blink", ("...obwwwwwwbo...", "...obweewwebo...") },
                    { "up", ("...obewwwwebo...", "...obwwwwwwbo...") },
                    { "hurt", ("...obewwwwebo...", "...obwewwewbo...") },
                },
                body = new[]
                {
                    ".....oooooo.....",
                    "....obbbbbbo....",
                    "...obbbbbbbbo...",
                    "{E1}",
                    "{E2}",
                    "...obwwyywwbo...",
                    "..obbwwwwwwbbo..",
                    ".obbbwwwwwwbbbo.",
                    "..obbwwwwwwbbo..",
                    "...obwwwwwwbo...",
                    "....oooooooo....",
                },
            };

            // --- Conejita Lila ---
            yield return new Design
            {
                id = "bunny", nameEs = "Conejita Lila", level = 5, price = 300, accent = WordRunnerPalette.Determiner,
                description = "Orejas largas para escuchar cada palabra en inglés.",
                palette = new() { { 'b', Hex("#D6C8FF") }, { 'p', Hex("#FF8FAB") }, { 'c', Hex("#FFB3C6") }, { 'w', white }, { 'W', white }, { 'f', Hex("#9B8AD8") } },
                eyes = new()
                {
                    { "open", Inner10("eWbbbbeW", "eebbbbee") },
                    { "blink", Inner10("bbbbbbbb", "eebbbbee") },
                    { "up", Inner10("WebbbbWe", "eebbbbee") },
                    { "hurt", Inner10("ebebbebe", "bebbbbeb") },
                },
                body = new[]
                {
                    "....oo....oo....",
                    "...obpo..opbo...",
                    "...obpo..opbo...",
                    "...obpo..opbo...",
                    "..obbboooobbbo..",
                    "..obbbbbbbbbbo..",
                    "{E1}",
                    "{E2}",
                    "..obcbbppbbcbo..",
                    "..obbbbwwbbbbo..",
                    "...obbbbbbbbo...",
                    "....oooooooo....",
                },
            };

            // --- Robi ---
            yield return new Design
            {
                id = "robot", nameEs = "Robi", level = 6, price = 450, accent = WordRunnerPalette.Preposition,
                description = "Un robot que procesa oraciones a toda velocidad.",
                palette = new() { { 'b', Hex("#C9CEDB") }, { 'd', Hex("#7D8399") }, { 'v', Hex("#1B1F3B") }, { 'g', Hex("#5EEAD4") },
                                  { 'r', Hex("#E63946") }, { 'y', Hex("#FFB703") }, { 'f', Hex("#7D8399") } },
                eyes = new()
                {
                    { "open", ("...ovgvvvvgvo...", "...ovvvvvvvvo...") },
                    { "blink", ("...ovvvvvvvvo...", "...ovggvvggvo...") },
                    { "up", ("...ogvvvvvvgo...", "...ovvvvvvvvo...") },
                    { "hurt", ("...ovrvvvvrvo...", "...ovvrvvrvvo...") },
                },
                body = new[]
                {
                    ".......rr.......",
                    ".......oo.......",
                    "....oooooooo....",
                    "...obbbbbbbbo...",
                    "{E1}",
                    "{E2}",
                    "...obbbbbbbbo...",
                    "..oobddddddboo..",
                    "..obbdyddydbbo..",
                    "...obddddddbo...",
                    "...obbbbbbbbo...",
                    "....oooooooo....",
                },
            };
        }
    }
}
