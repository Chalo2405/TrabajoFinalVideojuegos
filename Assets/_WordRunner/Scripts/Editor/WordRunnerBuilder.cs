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

            // Niveles: primero los LevelData (para el gizmo del mapa), luego los mapas.
            var l1 = CreateLevelData("Level_01", "level_01", "Nivel 1 · Bosque nocturno", CefrLevel.A1,
                new[] { "s_001", "s_002", "s_003" }, Level01().spawnPoints, 150f, "music_level_01");
            var l2 = CreateLevelData("Level_02", "level_02", "Nivel 2 · El parque", CefrLevel.A2,
                new[] { "s_007", "s_005", "s_012" }, Level02().spawnPoints, 150f, "music_level_02");
            l1.tilemapPrefab = ContentFactory.CreateMapPrefab(Level01(), prefabs, groundTile, platformTile, l1);
            l2.tilemapPrefab = ContentFactory.CreateMapPrefab(Level02(), prefabs, groundTile, platformTile, l2);
            EditorUtility.SetDirty(l1); EditorUtility.SetDirty(l2);

            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.levels.Add(l1);
            catalog.levels.Add(l2);
            BuilderUtil.CreateOrReplaceAsset(catalog, $"{BuilderUtil.ResourcesLevels}/LevelCatalog.asset");

            CreateGameplayScene(prefabs, volume, l1);
            CreateBootstrapScene();
            MenuProgressionBuilder.CreateMainMenuScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene($"{BuilderUtil.Scenes}/Gameplay.unity");
            Debug.Log("[Builder] Contenido construido: prefabs, Level_01, Level_02, escenas Bootstrap y Gameplay.");
        }

        // =====================================================================
        // Datos de los niveles (posiciones en celdas del tilemap, 1 celda = 1 unidad)
        // =====================================================================
        private static ContentFactory.MapSpec Level01()
        {
            var s = new ContentFactory.MapSpec { name = "Level_01_Map", width = 78, height = 18 };
            s.ground.AddRange(new[] { (-4, 0, 14), (0, 14, 3), (17, 30, 3), (30, 38, 5), (45, 52, 3), (52, 60, 4), (60, 78, 3), (78, 82, 14) });
            s.platforms.AddRange(new[] { (6, 5, 3), (9, 8, 2), (23, 5, 3), (32, 7, 3), (54, 6, 3), (64, 5, 3) });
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

        private static ContentFactory.MapSpec Level02()
        {
            var s = new ContentFactory.MapSpec { name = "Level_02_Map", width = 66, height = 16 };
            s.ground.AddRange(new[] { (-4, 0, 14), (0, 20, 3), (23, 40, 3), (43, 56, 4), (56, 66, 3), (66, 70, 14) });
            s.platforms.AddRange(new[] { (8, 5, 3), (15, 6, 3), (33, 5, 3), (47, 6, 3) });
            s.spikes.AddRange(new[] { (29, 3), (30, 3) });
            s.checkpoints.Add(new Vector2(24.5f, 3f));
            s.lamps.AddRange(new[] { new Vector2(6.5f, 3f), new Vector2(26.5f, 3f), new Vector2(45.5f, 4f), new Vector2(59.5f, 3f) });
            s.deco.AddRange(new (string, Vector2)[]
            {
                ("deco_sign", new Vector2(4.5f, 3f)), ("deco_bush", new Vector2(11f, 3f)), ("deco_bush", new Vector2(36f, 3f)),
                ("deco_bush", new Vector2(53f, 4f)), ("deco_flower", new Vector2(14f, 3f)), ("deco_flower", new Vector2(32f, 3f)),
                ("deco_flower", new Vector2(57.5f, 3f)),
            });
            s.playerStart = new Vector2(2.5f, 3f);
            s.door = new Vector2(62.5f, 3f);
            s.spawnPoints = new[]
            {
                new Vector2(5f, 4.1f), new Vector2(9f, 7.1f), new Vector2(13f, 4.1f), new Vector2(16f, 8.1f),
                new Vector2(18.5f, 4.1f), new Vector2(26f, 4.1f), new Vector2(34f, 7.1f), new Vector2(37.5f, 4.1f),
                new Vector2(45f, 5.1f), new Vector2(48f, 8.1f), new Vector2(52.5f, 5.1f),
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
        public static void BatchBuildAll() => RunBatch(() => { PlaceholderArtGenerator.GenerateAll(); BuildContent(); });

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
