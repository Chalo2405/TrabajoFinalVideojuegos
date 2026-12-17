// ============================================================================
// Constructor automático del proyecto (menú "WordRunner").
//   WordRunner > Construir todo       -> todo de una vez (recomendado)
//   1. Configurar proyecto            -> capas, URP 2D, Force Text, build settings
//   2. Importar TMP Essentials        -> fuentes por defecto de TextMeshPro
//   3. Generar arte placeholder       -> PNG/WAV en Art/Generated y Audio/Generated
//   4. Construir contenido            -> prefabs, mapas, LevelData y escenas
// También se puede ejecutar en modo batch (ver README):
//   -executeMethod WordRunner.EditorTools.WordRunnerBuilder.BatchBuildAll
// ============================================================================
using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Player;
using WordRunner.UI;
using WordRunner.Words;
using Object = UnityEngine.Object;

namespace WordRunner.EditorTools
{
    public static class WordRunnerBuilder
    {
        // =====================================================================
        // Menú
        // =====================================================================
        [MenuItem("WordRunner/Construir todo", priority = 0)]
        public static void BuildAll()
        {
            ConfigureProject();
            if (!ImportTMPEssentials())
            {
                // La importación de paquetes es asíncrona: hay que esperar a que termine.
                EditorUtility.DisplayDialog("WordRunner",
                    "Se está importando TMP Essential Resources.\nCuando termine, ejecuta otra vez WordRunner > Construir todo.", "OK");
                return;
            }
            PlaceholderArtGenerator.GenerateAll();
            CharacterArtGenerator.Generate();
            BuildContent();
            Debug.Log("[Builder] ✔ Proyecto WordRunner construido. Abre Scenes/Bootstrap y pulsa Play.");
        }

        [MenuItem("WordRunner/1. Configurar proyecto", priority = 20)]
        public static void ConfigureProject()
        {
            SetupLayers();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            VersionControlSettings.mode = "Visible Meta Files";

            PlayerSettings.companyName = "WordRunnerTeam";
            PlayerSettings.productName = "WordRunner";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;

            var urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>($"{BuilderUtil.Settings}/UniversalRP.asset");
            if (urp != null)
            {
                GraphicsSettings.defaultRenderPipeline = urp;
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = urp;
                }
                if (urp is UniversalRenderPipelineAsset u) { u.supportsHDR = true; EditorUtility.SetDirty(u); }
            }
            else Debug.LogWarning("[Builder] No se encontró Settings/UniversalRP.asset");

            // La zona de cámara no colisiona con nada.
            for (int i = 0; i < 32; i++) Physics2D.IgnoreLayerCollision(BuilderUtil.CameraBoundsLayer, i, true);

            AssetDatabase.SaveAssets();
            Debug.Log("[Builder] Proyecto configurado (capas, URP 2D, Force Text, Visible Meta Files).");
        }

        private static void SetupLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            void SetLayer(int index, string name)
            {
                var p = layers.GetArrayElementAtIndex(index);
                if (string.IsNullOrEmpty(p.stringValue) || p.stringValue == name) p.stringValue = name;
                else Debug.LogWarning($"[Builder] La capa {index} ya se llama '{p.stringValue}'; se esperaba '{name}'.");
            }
            SetLayer(BuilderUtil.GroundLayer, "Ground");
            SetLayer(BuilderUtil.PlayerLayer, "Player");
            SetLayer(BuilderUtil.PickupLayer, "Pickup");
            SetLayer(BuilderUtil.HazardLayer, "Hazard");
            SetLayer(BuilderUtil.CameraBoundsLayer, "CameraBounds");
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("WordRunner/2. Importar TMP Essentials", priority = 21)]
        public static void ImportTMPEssentialsMenu() => ImportTMPEssentials();

        /// <summary>
        /// Comprueba TMP Essentials. Si faltan, lanza su importación (ASÍNCRONA) y devuelve false:
        /// hay que volver a ejecutar el paso cuando Unity termine de importar.
        /// (El repositorio ya incluye Assets/TextMesh Pro, así que normalmente no hace falta.)
        /// </summary>
        public static bool ImportTMPEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null) return true;
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            if (info == null) { Debug.LogError("[Builder] No se encontró el paquete com.unity.ugui"); return false; }
            string pkg = Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            if (!File.Exists(pkg)) { Debug.LogError($"[Builder] No existe {pkg}"); return false; }
            AssetDatabase.ImportPackage(pkg, false);
            Debug.Log("[Builder] Importando TMP Essential Resources (asíncrono)...");
            return false;
        }

        [MenuItem("WordRunner/3. Generar arte placeholder", priority = 22)]
        public static void GenerateArtMenu() => PlaceholderArtGenerator.GenerateAll();

        [MenuItem("WordRunner/4. Construir prefabs, niveles y escenas", priority = 23)]
        public static void BuildContent()
        {
            // Escena temporal vacía para construir prefabs sin ensuciar otras escenas.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cfg = ContentFactory.CreateMovementConfig();
            var noFriction = ContentFactory.CreateNoFriction();
            var particleMat = ContentFactory.CreateParticleMaterial();
            var groundTile = ContentFactory.CreateGroundRuleTile();
            var platformTile = ContentFactory.CreatePlatformTile();
            var animator = ContentFactory.CreatePlayerAnimator();
            var volume = CreateVolumeProfile();
            var prefabs = ContentFactory.CreatePrefabs(cfg, noFriction, particleMat, animator);

            // Un mapa por nivel de inglés (mapa 1 = A1 · Inicial ... mapa 6 = A2 · Avanzado).
            // Las oraciones de cada LevelData solo se usan sin dificultad dinámica: en el juego
            // normal salen siempre al azar del catálogo.
            var maps = new (ContentFactory.MapSpec spec, string title, CefrLevel cefr, string[] sentences, string music)[]
            {
                (Map1Pradera(), "Pradera del atardecer", CefrLevel.A1, new[] { "s_001", "s_002", "s_003" }, "music_level_01"),
                (Map2Bosque(), "Bosque nocturno", CefrLevel.A1, new[] { "s_004", "s_005", "s_006" }, "music_level_02"),
                (Map3Acantilado(), "Acantilado de las estrellas", CefrLevel.A1, new[] { "s_007", "s_008", "s_009" }, "music_level_01"),
                (Map4Parque(), "Parque de los puentes", CefrLevel.A2, new[] { "s_010", "s_011", "s_012" }, "music_level_02"),
                (Map5Cavernas(), "Cavernas de cristal", CefrLevel.A2, new[] { "s_013", "s_014", "s_015" }, "music_level_01"),
                (Map6Torre(), "Torre del cielo", CefrLevel.A2, new[] { "s_016", "s_017", "s_018" }, "music_level_02"),
            };
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            for (int i = 0; i < maps.Length; i++)
            {
                var m = maps[i];
                string n = (i + 1).ToString("00");
                var data = CreateLevelData($"Level_{n}", $"level_{n}", $"Nivel {i + 1} · {m.title}", m.cefr, m.sentences, m.spec.spawnPoints, 150f, m.music);
                data.tilemapPrefab = ContentFactory.CreateMapPrefab(m.spec, prefabs, groundTile, platformTile, data);
                EditorUtility.SetDirty(data);
                catalog.levels.Add(data);
            }
            BuilderUtil.CreateOrReplaceAsset(catalog, $"{BuilderUtil.ResourcesLevels}/LevelCatalog.asset");

            CreateGameplayScene(prefabs, volume, catalog.levels[0]);
            CreateBootstrapScene();
            MenuProgressionBuilder.CreateMainMenuScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene($"{BuilderUtil.Scenes}/Gameplay.unity");
            Debug.Log("[Builder] Contenido construido: prefabs, 6 mapas (Level_01..Level_06), escenas Bootstrap y Gameplay.");
        }

        // =====================================================================
        // Datos de los niveles (posiciones en celdas del tilemap, 1 celda = 1 unidad)
        // =====================================================================
        // ---------------------------------------------------------------------
        // Mapa 2 · Bosque nocturno (A1 · Básico): pinchos, una plataforma móvil y faroles.
        // ---------------------------------------------------------------------
        private static ContentFactory.MapSpec Map2Bosque()
        {
            var s = new ContentFactory.MapSpec { name = "Level_02_Map", width = 78, height = 18 };
            s.ground.AddRange(new[] { (-4, 0, 14), (0, 14, 3), (17, 30, 3), (30, 38, 5), (45, 52, 3), (52, 60, 4), (60, 78, 3), (78, 82, 14) });
            // (40, 2, 3): paso fijo sobre el foso, para poder VOLVER sin depender de la plataforma móvil.
            s.platforms.AddRange(new[] { (6, 5, 3), (9, 8, 2), (23, 5, 3), (32, 7, 3), (40, 2, 3), (54, 6, 3), (64, 5, 3) });
            s.spikes.AddRange(new[] { (21, 3), (22, 3), (48, 3), (49, 3) });
            s.checkpoints.AddRange(new[] { new Vector2(31.5f, 5f), new Vector2(53.5f, 4f) });
            s.movers.Add((new Vector2(39.5f, 4.75f), new Vector2(4f, 0f), 2.2f));
            s.lamps.AddRange(new[] { new Vector2(9.5f, 3f), new Vector2(27.5f, 3f), new Vector2(36.5f, 5f), new Vector2(58.5f, 4f), new Vector2(71.5f, 3f) });
            s.deco.AddRange(new (string, Vector2)[]
            {
                ("deco_sign", new Vector2(4.5f, 3f)), ("deco_bush", new Vector2(1.5f, 3f)), ("deco_bush", new Vector2(19f, 3f)),
                ("deco_bush", new Vector2(34f, 5f)), ("deco_bush", new Vector2(51f, 3f)), ("deco_bush", new Vector2(62f, 3f)),
                ("deco_bush", new Vector2(69f, 3f)), ("deco_flower", new Vector2(12f, 3f)), ("deco_flower", new Vector2(28.5f, 3f)),
                ("deco_flower", new Vector2(46.5f, 3f)), ("deco_flower", new Vector2(65.5f, 3f)), ("deco_flower", new Vector2(73.5f, 3f)),
            });
            s.playerStart = new Vector2(2.5f, 3f);
            s.door = new Vector2(75.5f, 3f);
            // Altura: superficie + 1.1 para recogerlas caminando; en plataformas, (y+1) + 1.1.
            s.spawnPoints = new[]
            {
                new Vector2(4f, 4.1f), new Vector2(11.5f, 4.1f), new Vector2(7f, 7.1f), new Vector2(10f, 10.1f),
                new Vector2(19.5f, 4.1f), new Vector2(24f, 7.1f), new Vector2(27f, 4.1f), new Vector2(33f, 9.1f),
                new Vector2(35.5f, 6.1f), new Vector2(46.5f, 4.1f), new Vector2(51f, 4.1f), new Vector2(55f, 8.1f),
                new Vector2(58.5f, 5.1f),
            };
            return s;
        }

        private static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>Los 6 mapas en orden de nivel de inglés (los usa también el MapValidator).</summary>
        internal static ContentFactory.MapSpec[] AllMapSpecs() =>
            new[] { Map1Pradera(), Map2Bosque(), Map3Acantilado(), Map4Parque(), Map5Cavernas(), Map6Torre() };

        // ---------------------------------------------------------------------
        // Mapa 1 · Pradera del atardecer (A1 · Inicial): suave y sin pinchos, colinas
        // bajas y plataformas a poca altura. Pensado para aprender a moverse.
        // ---------------------------------------------------------------------
        private static ContentFactory.MapSpec Map1Pradera()
        {
            var s = new ContentFactory.MapSpec { name = "Level_01_Map", width = 60, height = 16 };
            s.theme = new ContentFactory.MapTheme
            {
                skySprite = "bg_sky_sunset", neutralLayers = true,
                mountains = WordRunnerPalette.Hex("#C77D8E"), hills = WordRunnerPalette.Hex("#8E4F7A"), trees = WordRunnerPalette.Hex("#4A2A55"),
                light = C(1f, 0.86f, 0.76f), lightIntensity = 0.78f, lamp = C(1f, 0.78f, 0.45f)
            };
            s.ground.AddRange(new[] { (-4, 0, 14), (0, 14, 3), (14, 22, 4), (22, 30, 3), (30, 36, 4), (36, 44, 5), (44, 56, 3), (56, 60, 3), (60, 64, 14) });
            s.platforms.AddRange(new[] { (6, 5, 3), (17, 6, 3), (26, 6, 3), (39, 7, 3), (48, 5, 4) });
            s.checkpoints.Add(new Vector2(30.5f, 4f));
            s.lamps.AddRange(new[] { new Vector2(12.5f, 3f), new Vector2(34.5f, 4f), new Vector2(52.5f, 3f) });
            s.deco.AddRange(new (string, Vector2)[]
            {
                ("deco_sign", new Vector2(4.5f, 3f)), ("deco_flower", new Vector2(2f, 3f)), ("deco_flower", new Vector2(8.5f, 3f)),
                ("deco_flower", new Vector2(11f, 3f)), ("deco_bush", new Vector2(15.5f, 4f)), ("deco_flower", new Vector2(20f, 4f)),
                ("deco_flower", new Vector2(23.5f, 3f)), ("deco_bush", new Vector2(28f, 3f)), ("deco_flower", new Vector2(32f, 4f)),
                ("deco_flower", new Vector2(37f, 5f)), ("deco_bush", new Vector2(42.5f, 5f)), ("deco_flower", new Vector2(45.5f, 3f)),
                ("deco_flower", new Vector2(51f, 3f)), ("deco_bush", new Vector2(54.5f, 3f)),
            });
            s.playerStart = new Vector2(2.5f, 3f);
            s.door = new Vector2(57.5f, 3f);
            s.spawnPoints = new[]
            {
                new Vector2(5f, 4.1f), new Vector2(10f, 4.1f), new Vector2(7f, 7.1f), new Vector2(16f, 5.1f),
                new Vector2(18.5f, 8.1f), new Vector2(24f, 4.1f), new Vector2(27.5f, 8.1f), new Vector2(33f, 5.1f),
                new Vector2(38f, 6.1f), new Vector2(40.5f, 9.1f), new Vector2(46f, 4.1f), new Vector2(49.5f, 7.1f),
                new Vector2(53f, 4.1f),
            };
            return s;
        }

        // ---------------------------------------------------------------------
        // Mapa 3 · Acantilado de las estrellas (A1 · Avanzado): escalada vertical por
        // escalones y plataformas hasta una cima, y un valle con pinchos y trampolines.
        // ---------------------------------------------------------------------
        private static ContentFactory.MapSpec Map3Acantilado()
        {
            var s = new ContentFactory.MapSpec { name = "Level_03_Map", width = 56, height = 26 };
            s.theme = new ContentFactory.MapTheme
            {
                skySprite = "bg_sky_dawn", neutralLayers = true,
                mountains = WordRunnerPalette.Hex("#5FA3B8"), hills = WordRunnerPalette.Hex("#3E7A94"), trees = WordRunnerPalette.Hex("#23465E"),
                light = C(0.82f, 0.95f, 1f), lightIntensity = 0.62f, lamp = C(0.6f, 1f, 0.9f)
            };
            s.ground.AddRange(new[] { (-4, 0, 16), (0, 56, 3), (56, 60, 16) });
            s.blocks.AddRange(new[] { (12, 3, 3, 2), (15, 3, 3, 4), (18, 3, 3, 6) });
            // (25, 5, 2) y (22, 8, 2): escalera para VOLVER a subir al acantilado desde el valle.
            s.platforms.AddRange(new[] { (25, 5, 2), (22, 8, 2), (22, 11, 3), (17, 14, 3), (22, 17, 3), (27, 19, 5), (33, 16, 3), (37, 13, 3), (43, 7, 3), (50, 7, 3) });
            s.springs.AddRange(new[] { new Vector2(44.5f, 3f), new Vector2(51.5f, 3f) });
            s.spikes.AddRange(new[] { (40, 3), (41, 3), (47, 3), (48, 3) });
            s.checkpoints.AddRange(new[] { new Vector2(29.5f, 20f), new Vector2(37.5f, 3f) });
            s.lamps.AddRange(new[] { new Vector2(8.5f, 3f), new Vector2(28.5f, 20f), new Vector2(33.5f, 3f), new Vector2(53.5f, 3f) });
            s.deco.AddRange(new (string, Vector2)[]
            {
                ("deco_sign", new Vector2(4.5f, 3f)), ("deco_bush", new Vector2(2f, 3f)), ("deco_flower", new Vector2(10f, 3f)),
                ("deco_flower", new Vector2(19.5f, 9f)), ("deco_bush", new Vector2(24f, 3f)), ("deco_flower", new Vector2(31f, 20f)),
                ("deco_flower", new Vector2(36f, 3f)), ("deco_bush", new Vector2(45.5f, 8f)), ("deco_flower", new Vector2(51f, 8f)),
            });
            s.playerStart = new Vector2(2.5f, 3f);
            s.door = new Vector2(54.5f, 3f);
            s.spawnPoints = new[]
            {
                new Vector2(6f, 4.1f), new Vector2(13.5f, 6.1f), new Vector2(16.5f, 8.1f), new Vector2(19.5f, 10.1f),
                new Vector2(23.5f, 13.1f), new Vector2(18.5f, 16.1f), new Vector2(23.5f, 19.1f), new Vector2(29.5f, 21.1f),
                new Vector2(34.5f, 18.1f), new Vector2(38.5f, 15.1f), new Vector2(26f, 4.1f), new Vector2(33f, 4.1f),
                new Vector2(44.5f, 9.1f), new Vector2(51.5f, 9.1f),
            };
            return s;
        }

        // ---------------------------------------------------------------------
        // Mapa 4 · Parque de los puentes (A2 · Inicial): fosos que se cruzan saltando a
        // plataformas pequeñas o subiendo a plataformas móviles.
        // ---------------------------------------------------------------------
        private static ContentFactory.MapSpec Map4Parque()
        {
            var s = new ContentFactory.MapSpec { name = "Level_04_Map", width = 80, height = 18 };
            s.theme = new ContentFactory.MapTheme
            {
                skySprite = "bg_sky_day", neutralLayers = true,
                mountains = WordRunnerPalette.Hex("#9A8FE0"), hills = WordRunnerPalette.Hex("#7268C4"), trees = WordRunnerPalette.Hex("#463F8F"),
                light = C(0.96f, 0.96f, 1f), lightIntensity = 0.82f, lamp = C(1f, 0.85f, 0.6f)
            };
            s.ground.AddRange(new[] { (-4, 0, 14), (0, 14, 3), (18, 28, 3), (33, 42, 4), (48, 58, 3), (64, 80, 3), (80, 84, 14) });
            s.platforms.AddRange(new[] { (15, 4, 2), (5, 5, 3), (21, 5, 3), (36, 6, 3), (51, 5, 3), (68, 5, 3), (71, 8, 3) });
            s.movers.AddRange(new[]
            {
                (new Vector2(30.5f, 3.75f), new Vector2(2f, 0f), 2f),
                (new Vector2(44.5f, 4.25f), new Vector2(2.5f, 0f), 2.2f),
                (new Vector2(60.5f, 3.75f), new Vector2(2.5f, 0f), 2.4f),
            });
            s.spikes.AddRange(new[] { (24, 3), (25, 3), (54, 3), (74, 3) });
            s.checkpoints.AddRange(new[] { new Vector2(19.5f, 3f), new Vector2(49.5f, 3f), new Vector2(65.5f, 3f) });
            s.lamps.AddRange(new[] { new Vector2(9.5f, 3f), new Vector2(26.5f, 3f), new Vector2(39.5f, 4f), new Vector2(56.5f, 3f), new Vector2(76.5f, 3f) });
            s.deco.AddRange(new (string, Vector2)[]
            {
                ("deco_sign", new Vector2(4.5f, 3f)), ("deco_bush", new Vector2(1.5f, 3f)), ("deco_flower", new Vector2(12f, 3f)),
                ("deco_bush", new Vector2(22f, 3f)), ("deco_flower", new Vector2(34f, 4f)), ("deco_bush", new Vector2(40.5f, 4f)),
                ("deco_flower", new Vector2(50f, 3f)), ("deco_bush", new Vector2(66.5f, 3f)), ("deco_flower", new Vector2(70f, 3f)),
            });
            s.playerStart = new Vector2(2.5f, 3f);
            s.door = new Vector2(77.5f, 3f);
            s.spawnPoints = new[]
            {
                new Vector2(4f, 4.1f), new Vector2(6.5f, 7.1f), new Vector2(11f, 4.1f), new Vector2(16f, 6.1f),
                new Vector2(20f, 4.1f), new Vector2(22.5f, 7.1f), new Vector2(30.5f, 5.6f), new Vector2(35f, 5.1f),
                new Vector2(37.5f, 8.1f), new Vector2(40.5f, 5.1f), new Vector2(50f, 4.1f), new Vector2(52.5f, 7.1f),
                new Vector2(56.5f, 4.1f), new Vector2(66f, 4.1f), new Vector2(69.5f, 7.1f), new Vector2(72.5f, 10.1f),
                new Vector2(76f, 4.1f),
            };
            return s;
        }

        // ---------------------------------------------------------------------
        // Mapa 5 · Cavernas de cristal (A2 · Intermedio): techos bajos, un pasillo de
        // pinchos, un ascensor hasta una cornisa y trampolines hacia una isla.
        // ---------------------------------------------------------------------
        private static ContentFactory.MapSpec Map5Cavernas()
        {
            var s = new ContentFactory.MapSpec { name = "Level_05_Map", width = 76, height = 22 };
            s.theme = new ContentFactory.MapTheme
            {
                skySprite = "bg_sky_cave", neutralLayers = true,
                mountains = WordRunnerPalette.Hex("#4B2E7A"), hills = WordRunnerPalette.Hex("#36205E"), trees = WordRunnerPalette.Hex("#1E1238"),
                tiles = C(0.76f, 0.72f, 1f), platforms = C(0.82f, 0.78f, 1f),
                light = C(0.56f, 0.46f, 1f), lightIntensity = 0.34f, lamp = C(0.4f, 0.95f, 1f)
            };
            s.ground.AddRange(new[] { (-4, 0, 16), (0, 20, 3), (20, 26, 5), (26, 40, 3), (40, 52, 3), (52, 58, 7), (58, 76, 3), (76, 80, 16) });
            s.blocks.AddRange(new[] { (6, 10, 10, 2), (27, 8, 12, 2), (44, 9, 8, 2), (69, 11, 5, 2) });
            // (18, 7, 2) y (16, 10, 2): subida desde el escalón de piedra a la isla alta del comienzo.
            s.platforms.AddRange(new[] { (6, 4, 2), (9, 6, 3), (18, 7, 2), (16, 10, 2), (49, 4, 2), (61, 7, 3), (65, 10, 3) });
            s.movers.Add((new Vector2(42.5f, 3.75f), new Vector2(0f, 8f), 2.2f));
            s.springs.Add(new Vector2(62.5f, 3f));
            s.spikes.AddRange(new[] { (29, 3), (30, 3), (34, 3), (35, 3), (47, 3), (48, 3), (71, 3), (72, 3) });
            s.checkpoints.AddRange(new[] { new Vector2(21.5f, 5f), new Vector2(53.5f, 7f), new Vector2(59.5f, 3f) });
            s.lamps.AddRange(new[] { new Vector2(3.5f, 3f), new Vector2(17.5f, 3f), new Vector2(24.5f, 5f), new Vector2(38.5f, 3f),
                                     new Vector2(56.5f, 7f), new Vector2(67.5f, 3f), new Vector2(73.5f, 13f) });
            s.deco.AddRange(new (string, Vector2)[]
            {
                ("deco_sign", new Vector2(5f, 3f)), ("deco_bush", new Vector2(14f, 3f)), ("deco_flower", new Vector2(32f, 3f)),
                ("deco_bush", new Vector2(7.5f, 12f)), ("deco_flower", new Vector2(13f, 12f)),
                ("deco_flower", new Vector2(45f, 11f)), ("deco_bush", new Vector2(55f, 7f)), ("deco_flower", new Vector2(70.5f, 13f)),
            });
            s.playerStart = new Vector2(2.5f, 3f);
            s.door = new Vector2(74.5f, 3f);
            s.spawnPoints = new[]
            {
                new Vector2(4f, 4.1f), new Vector2(10.5f, 8.1f), new Vector2(10.5f, 13.1f), new Vector2(13f, 4.1f), new Vector2(18f, 4.1f),
                new Vector2(23f, 6.1f), new Vector2(27.5f, 4.1f), new Vector2(32f, 4.1f), new Vector2(37.5f, 4.1f),
                new Vector2(46f, 12.1f), new Vector2(49.5f, 12.1f), new Vector2(50f, 6.1f), new Vector2(55f, 8.1f),
                new Vector2(62f, 9.1f), new Vector2(66.5f, 12.1f), new Vector2(71.5f, 14.1f), new Vector2(59.5f, 4.1f),
                new Vector2(67f, 4.1f),
            };
            return s;
        }

        // ---------------------------------------------------------------------
        // Mapa 6 · Torre del cielo (A2 · Avanzado): islas flotantes sobre el vacío,
        // plataformas móviles, un ascensor y un trampolín. El reto final.
        // ---------------------------------------------------------------------
        private static ContentFactory.MapSpec Map6Torre()
        {
            var s = new ContentFactory.MapSpec { name = "Level_06_Map", width = 84, height = 26 };
            s.theme = new ContentFactory.MapTheme
            {
                skySprite = "bg_sky_pink", neutralLayers = true,
                mountains = WordRunnerPalette.Hex("#E0A8D8"), hills = WordRunnerPalette.Hex("#B97FC0"), trees = WordRunnerPalette.Hex("#7A4F92"),
                tiles = C(1f, 0.93f, 0.97f), platforms = C(1f, 0.9f, 0.96f),
                light = C(1f, 0.9f, 0.97f), lightIntensity = 0.82f, lamp = C(1f, 0.6f, 0.85f)
            };
            s.ground.AddRange(new[] { (-4, 0, 16), (0, 10, 4), (78, 84, 4), (84, 88, 16) });
            s.blocks.AddRange(new[] { (13, 3, 5, 2), (20, 5, 4, 2), (33, 6, 5, 2), (53, 4, 6, 2), (61, 6, 4, 2), (74, 6, 4, 2) });
            // (78, 5, 2): escalón para VOLVER de la zona de la puerta a la última isla.
            s.platforms.AddRange(new[] { (35, 12, 3), (40, 14, 3), (45, 12, 3), (78, 5, 2) });
            s.movers.AddRange(new[]
            {
                (new Vector2(27.5f, 7.75f), new Vector2(3f, 0f), 2.2f),
                (new Vector2(50.5f, 6f), new Vector2(0f, 6f), 2f),
                (new Vector2(68f, 9.75f), new Vector2(4f, 0f), 2.6f),
            });
            s.springs.Add(new Vector2(36.5f, 8f));
            s.spikes.AddRange(new[] { (56, 6) });
            s.checkpoints.AddRange(new[] { new Vector2(34.5f, 8f), new Vector2(62.5f, 8f) });
            s.lamps.AddRange(new[] { new Vector2(6.5f, 4f), new Vector2(21.5f, 7f), new Vector2(41.5f, 15f), new Vector2(54.5f, 6f), new Vector2(80.5f, 4f) });
            s.deco.AddRange(new (string, Vector2)[]
            {
                ("deco_sign", new Vector2(4.5f, 4f)), ("deco_flower", new Vector2(15f, 5f)), ("deco_flower", new Vector2(22.5f, 7f)),
                ("deco_bush", new Vector2(37f, 8f)), ("deco_flower", new Vector2(57.5f, 6f)), ("deco_flower", new Vector2(64f, 8f)),
                ("deco_bush", new Vector2(76f, 8f)), ("deco_flower", new Vector2(79.5f, 4f)),
            });
            s.playerStart = new Vector2(2.5f, 4f);
            s.door = new Vector2(81.5f, 4f);
            s.spawnPoints = new[]
            {
                new Vector2(5f, 5.1f), new Vector2(8f, 5.1f), new Vector2(15.5f, 6.1f), new Vector2(22f, 8.1f),
                new Vector2(27.5f, 9.6f), new Vector2(30f, 9.6f), new Vector2(34.5f, 9.1f), new Vector2(36.5f, 14.1f),
                new Vector2(41.5f, 16.1f), new Vector2(46.5f, 14.1f), new Vector2(54.5f, 7.1f), new Vector2(57.5f, 7.1f),
                new Vector2(63f, 9.1f), new Vector2(68f, 11.6f), new Vector2(76f, 9.1f), new Vector2(80f, 5.1f),
            };
            return s;
        }

        private static LevelData CreateLevelData(string file, string id, string displayName, CefrLevel level,
                                                 string[] sentences, Vector2[] spawns, float par, string music)
        {
            var d = ScriptableObject.CreateInstance<LevelData>();
            d.id = id;
            d.displayName = displayName;
            d.cefrLevel = level;
            d.sentenceIds = sentences.ToList();
            d.spawnPoints = spawns;
            d.distractorCount = 2;
            d.parTimeSeconds = par;
            d.music = BuilderUtil.Clip(music);
            d.musicVolume = 0.35f;
            return BuilderUtil.CreateOrReplaceAsset(d, $"{BuilderUtil.LevelsData}/{file}.asset");
        }

        // =====================================================================
        // Post-procesado
        // =====================================================================
        private static VolumeProfile CreateVolumeProfile()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            BuilderUtil.CreateOrReplaceAsset(profile, $"{BuilderUtil.Settings}/PP_Gameplay.asset");

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.9f);
            bloom.threshold.Override(0.8f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.85f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(WordRunnerPalette.SkyTop);

            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // =====================================================================
        // Escenas
        // =====================================================================
        private static Camera CreateMainCamera(Vector3 pos)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = pos;
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WordRunnerPalette.SkyTop;
            camGo.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            return cam;
        }

        private static void CreateGameplayScene(ContentFactory.PrefabSet prefabs, VolumeProfile profile, LevelData defaultLevel)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Cámara principal + Cinemachine ---
            var cam = CreateMainCamera(new Vector3(2.5f, 4.5f, -10f));
            cam.gameObject.AddComponent<CinemachineBrain>();

            var vcamGo = new GameObject("CM PlayerCamera");
            vcamGo.transform.position = new Vector3(2.5f, 4.5f, -10f);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var lens = LensSettings.Default;
            lens.OrthographicSize = 6f;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 100f;
            vcam.Lens = lens;
            var composer = vcamGo.AddComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 10f;
            composer.Damping = new Vector3(0.6f, 0.45f, 0f);
            var comp = composer.Composition;
            comp.ScreenPosition = new Vector2(0f, -0.1f);   // jugador un poco por debajo del centro
            comp.DeadZone.Enabled = true;
            comp.DeadZone.Size = new Vector2(0.12f, 0.18f);
            composer.Composition = comp;
            var look = composer.Lookahead;
            look.Enabled = true;
            look.Time = 0.35f;
            look.Smoothing = 8f;
            look.IgnoreY = true;
            composer.Lookahead = look;
            var confiner = vcamGo.AddComponent<CinemachineConfiner2D>();
            confiner.Damping = 0.3f;
            var listener = vcamGo.AddComponent<CinemachineImpulseListener>();
            listener.Gain = 1f;
            listener.Use2DDistance = true;

            // --- Volumen global (Bloom suave + Vignette leve) ---
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            // --- Jugador ---
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.player);
            player.transform.position = new Vector3(2.5f, 3.05f, 0f);
            vcam.Follow = player.transform;

            // --- Sistemas ---
            var systems = new GameObject("Systems");
            var gmGo = BuilderUtil.Child(systems, "GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            var sbGo = BuilderUtil.Child(systems, "SentenceBuilder");
            var sb = sbGo.AddComponent<SentenceBuilder>();
            BuilderUtil.SetField(gm, "sentenceBuilder", sb);

            var musicGo = BuilderUtil.Child(systems, "Music");
            var music = musicGo.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;

            var sfxGo = BuilderUtil.Child(systems, "GameplayAudio");
            sfxGo.AddComponent<AudioSource>().playOnAwake = false;
            var sfx = sfxGo.AddComponent<GameplayAudio>();
            BuilderUtil.SetField(sfx, "player", player.GetComponent<PlayerController>());
            BuilderUtil.SetField(sfx, "jumpClip", BuilderUtil.Clip("sfx_jump"));
            BuilderUtil.SetField(sfx, "discardClip", BuilderUtil.Clip("sfx_discard"));
            BuilderUtil.SetField(sfx, "correctClip", BuilderUtil.Clip("sfx_correct"));
            BuilderUtil.SetField(sfx, "wrongClip", BuilderUtil.Clip("sfx_wrong"));
            BuilderUtil.SetField(sfx, "hurtClip", BuilderUtil.Clip("sfx_hurt"));
            BuilderUtil.SetField(sfx, "levelCompleteClip", BuilderUtil.Clip("sfx_level_complete"));

            var shakeGo = BuilderUtil.Child(systems, "CameraShaker");
            var impulse = shakeGo.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseDuration = 0.18f;
            shakeGo.AddComponent<CameraShaker>();

            var loaderGo = BuilderUtil.Child(systems, "LevelLoader");
            var loader = loaderGo.AddComponent<LevelLoader>();
            BuilderUtil.SetField(loader, "defaultLevel", defaultLevel);
            BuilderUtil.SetField(loader, "gameManager", gm);
            BuilderUtil.SetField(loader, "player", player.GetComponent<PlayerController>());
            BuilderUtil.SetField(loader, "virtualCamera", vcam);
            BuilderUtil.SetField(loader, "confiner", confiner);
            BuilderUtil.SetField(loader, "musicSource", music);
            BuilderUtil.SetField(loader, "wordPickupPrefab", prefabs.wordPickup.GetComponent<WordPickup>());

            // HUD de la oración + feedback (sustituyen al DebugHUD temporal).
            UIFeedbackBuilder.ApplyToOpenScene();
            // Progresión (XP, monedas), pantalla de nivel completado y menú de pausa.
            MenuProgressionBuilder.ApplyGameplayToOpenScene();

            BuilderUtil.EnsureFolder(BuilderUtil.Scenes);
            EditorSceneManager.SaveScene(scene, $"{BuilderUtil.Scenes}/Gameplay.unity");
        }

        private static void CreateBootstrapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMainCamera(new Vector3(0f, 0f, -10f));

            var titleGo = new GameObject("Title");
            var title = titleGo.AddComponent<TextMeshPro>();
            title.text = "WordRunner";
            title.fontSize = 14f;
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.Center;
            title.color = WordRunnerPalette.Pronoun;
            title.rectTransform.sizeDelta = new Vector2(16f, 3f);

            new GameObject("Bootstrap").AddComponent<BootstrapLoader>();
            EditorSceneManager.SaveScene(scene, $"{BuilderUtil.Scenes}/Bootstrap.unity");
        }

        /// <summary>Bootstrap primero; MainMenu (de B) si existe; Gameplay.</summary>
        [MenuItem("WordRunner/Actualizar Build Settings", priority = 40)]
        public static void UpdateBuildSettings()
        {
            string[] order = { "Bootstrap", "MainMenu", "Gameplay" };
            var scenes = order
                .Select(n => AssetDatabase.FindAssets($"t:Scene {n}")
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == n))
                .Where(p => p != null)
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToList();
            // Conserva otras escenas que el equipo haya añadido.
            foreach (var existing in EditorBuildSettings.scenes)
                if (scenes.All(s => s.path != existing.path)) scenes.Add(existing);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // =====================================================================
        // Modo batch (línea de comandos)
        // =====================================================================
        public static void BatchConfigure() => RunBatch(() => { ConfigureProject(); ImportTMPEssentials(); });
        public static void BatchBuildAll() => RunBatch(() => { PlaceholderArtGenerator.GenerateAll(); CharacterArtGenerator.Generate(); BuildContent(); });

        private static void RunBatch(Action action)
        {
            try
            {
                action();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
