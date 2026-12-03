// ============================================================================
// Constructor de los menús y la progresión (menú WordRunner > UI).
//   3. Construir escena MainMenu               : menú principal con todas sus pantallas.
//   4. Construir escena Progression_Test       : XP, monedas, LEVEL UP y nivel completado
//                                                aislados (F7 / F8 / F9).
//   5. Añadir progresión y pausa a Gameplay    : ProgressionManager, XPHud, LevelUpBanner,
//                                                LevelCompleteScreen y PauseMenu.
//   6. Crear assets de progresión y tema       : ProgressionConfig y UITheme (si faltan).
// "Construir todo" ya genera MainMenu y añade todo esto a Gameplay.
// Los componentes crean su interfaz por código al iniciar, así que las escenas solo
// contienen un Canvas y unos pocos objetos.
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Progression;
using WordRunner.UI;
using Object = UnityEngine.Object;

namespace WordRunner.EditorTools
{
    public static class MenuProgressionBuilder
    {
        public const string MainMenuSceneName = "MainMenu";
        public const string ProgressionTestSceneName = "Progression_Test";
        private const string ConfigPath = BuilderUtil.Root + "/Resources/Progression/ProgressionConfig.asset";
        private const string ThemePath = BuilderUtil.Root + "/Resources/UI/UITheme.asset";

        // =====================================================================
        // Menú
        // =====================================================================
        [MenuItem("WordRunner/UI/3. Construir escena MainMenu", priority = 62)]
        public static void BuildMainMenuMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateMainMenuScene();
        }

        [MenuItem("WordRunner/UI/4. Construir escena Progression_Test", priority = 63)]
        public static void BuildProgressionTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateProgressionTestScene();
        }

        /// <summary>Crea y guarda Progression_Test.unity (sin preguntar; sustituye la escena abierta).</summary>
        public static void CreateProgressionTestScene()
        {
            CreateAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            var canvas = UIKit.CreateCanvas("UI_Canvas", 0);
            var background = UIKit.CreateRect("Background", canvas.transform);
            UIKit.Stretch(background);
            background.gameObject.AddComponent<Image>();
            background.gameObject.AddComponent<UIGradientBackdrop>();

            new GameObject("ProgressionManager").AddComponent<ProgressionManager>();
            AddProgressionUi(canvas.transform);

            // Solo las teclas F7-F9: aquí no hay HUD de oración.
            var trigger = new GameObject("DebugEventTrigger").AddComponent<DebugEventTrigger>();
            BuilderUtil.SetBool(trigger, "enableSentenceKeys", false);

            SaveScene(scene, ProgressionTestSceneName);
            Debug.Log("[UI] Escena Progression_Test creada. Pulsa Play y usa F7 (oración), F8 (nivel completado) y F9 (+100 XP).");
        }

        [MenuItem("WordRunner/UI/5. Añadir progresión y pausa a Gameplay", priority = 64)]
        public static void AddToGameplayScene()
        {
            string path = $"{BuilderUtil.Scenes}/Gameplay.unity";
            if (!File.Exists(path)) { Debug.LogError($"[UI] No existe {path}"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AddToGameplaySceneNoPrompt();
        }

        /// <summary>Abre Gameplay.unity, añade progresión y pausa y la guarda (sin preguntar).</summary>
        public static void AddToGameplaySceneNoPrompt()
        {
            string path = $"{BuilderUtil.Scenes}/Gameplay.unity";
            CreateAssets();
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ApplyGameplayToOpenScene();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[UI] Progresión, pantalla de nivel completado y menú de pausa añadidos a Gameplay.");
        }

        [MenuItem("WordRunner/UI/6. Crear assets de progresión y tema", priority = 65)]
        public static void CreateAssetsMenu() => CreateAssets();

        // =====================================================================
        // Escenas
        // =====================================================================

        /// <summary>Crea Scenes/MainMenu.unity y la añade a Build Settings.</summary>
        public static void CreateMainMenuScene()
        {
            CreateAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            var canvas = UIKit.CreateCanvas("MenuCanvas", 0);
            var menu = UIKit.CreateRect("MainMenu", canvas.transform);
            UIKit.Stretch(menu);
            menu.gameObject.AddComponent<MainMenuController>();

            SaveScene(scene, MainMenuSceneName);
            WordRunnerBuilder.UpdateBuildSettings();
            Debug.Log("[UI] Escena MainMenu creada y añadida a Build Settings.");
        }

        /// <summary>
        /// Añade a la escena abierta (Gameplay): ProgressionManager, HUD de XP, banner LEVEL UP,
        /// pantalla de nivel completado y menú de pausa; y enlaza los volúmenes de las opciones.
        /// Es idempotente: se puede ejecutar varias veces.
        /// </summary>
        public static void ApplyGameplayToOpenScene()
        {
            if (Object.FindFirstObjectByType<ProgressionManager>() == null)
            {
                var systems = GameObject.Find("Systems");
                var go = new GameObject("ProgressionManager");
                if (systems != null) go.transform.SetParent(systems.transform, false);
                go.AddComponent<ProgressionManager>();
            }

            if (Object.FindFirstObjectByType<XPHud>() == null)
            {
                var canvas = UIKit.CreateCanvas("Progression_Canvas", 20);
                AddProgressionUi(canvas.transform);
                AddPauseMenu(canvas.transform);
            }

            // Volúmenes de las opciones: música y efectos del juego (el feedback crea los suyos).
            BindVolume(GameObject.Find("Music"), AudioCategory.Music);
            var gameplayAudio = Object.FindFirstObjectByType<GameplayAudio>();
            if (gameplayAudio != null) BindVolume(gameplayAudio.gameObject, AudioCategory.Sfx);

            var active = EditorSceneManager.GetActiveScene();
            if (active.IsValid()) EditorSceneManager.MarkSceneDirty(active);
        }

        // =====================================================================
        // Piezas
        // =====================================================================
        private static void AddProgressionUi(Transform canvas)
        {
            AddFullScreen<XPHud>(canvas, "XPHud");
            AddFullScreen<LevelUpBanner>(canvas, "LevelUpBanner");
            AddFullScreen<LevelCompleteScreen>(canvas, "LevelCompleteScreen");
        }

        private static void AddPauseMenu(Transform canvas) => AddFullScreen<PauseMenu>(canvas, "PauseMenu");

        private static T AddFullScreen<T>(Transform canvas, string name) where T : Component
        {
            var rt = UIKit.CreateRect(name, canvas);
            UIKit.Stretch(rt);
            return rt.gameObject.AddComponent<T>();
        }

        private static void BindVolume(GameObject go, AudioCategory category)
        {
            if (go == null || go.GetComponent<AudioSource>() == null) return;
            var binder = go.GetComponent<AudioVolumeBinder>();
            if (binder == null) binder = go.AddComponent<AudioVolumeBinder>();
            binder.Category = category;
            EditorUtility.SetDirty(binder);
        }

        private static void CreateCamera()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WordRunnerPalette.SkyTop;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void SaveScene(UnityEngine.SceneManagement.Scene scene, string name)
        {
            BuilderUtil.EnsureFolder(BuilderUtil.Scenes);
            EditorSceneManager.SaveScene(scene, $"{BuilderUtil.Scenes}/{name}.unity");
            AssetDatabase.SaveAssets();
        }

        // =====================================================================
        // Assets (solo se crean si faltan, para no pisar valores ajustados a mano)
        // =====================================================================
        public static void CreateAssets()
        {
            if (AssetDatabase.LoadAssetAtPath<ProgressionConfig>(ConfigPath) == null)
            {
                BuilderUtil.EnsureFolder(Path.GetDirectoryName(ConfigPath));
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ProgressionConfig>(), ConfigPath);
            }

            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            if (theme == null)
            {
                BuilderUtil.EnsureFolder(Path.GetDirectoryName(ThemePath));
                theme = ScriptableObject.CreateInstance<UITheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            // Sonidos provisionales (los generados del proyecto); solo se rellenan los vacíos.
            Fill(theme, "moveClip", SoundSetup.Pick("tick_001", "sfx_discard"));
            Fill(theme, "confirmClip", SoundSetup.Pick("click_002", "sfx_pickup"));
            Fill(theme, "backClip", SoundSetup.Pick("back_001", "sfx_reject"));
            Fill(theme, "starClip", SoundSetup.Pick("pluck_001", "sfx_checkpoint"));
            Fill(theme, "coinClip", SoundSetup.Pick("tick_002", "sfx_pickup"));
            Fill(theme, "levelUpClip", SoundSetup.Pick("confirmation_003", "sfx_level_complete"));
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        private static void Fill(UITheme theme, string field, AudioClip clip)
        {
            var so = new SerializedObject(theme);
            var prop = so.FindProperty(field);
            if (prop == null || prop.objectReferenceValue != null) return;
            prop.objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
