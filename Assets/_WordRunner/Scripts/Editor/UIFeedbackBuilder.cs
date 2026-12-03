// ============================================================================
// Constructor del HUD de la oración y del feedback (menú WordRunner > UI).
//   1. Construir escena UI_Feedback_Test : escena aislada para probar el HUD y el
//      feedback con el DebugEventTrigger (F1-F6), sin el núcleo jugable.
//   2. Añadir HUD y feedback a Gameplay : coloca el HUD en la escena Gameplay y quita
//      el DebugHUD temporal. WordRunnerBuilder también lo llama al reconstruir.
//
// El HUD y el FeedbackManager construyen su interfaz por código al iniciar, así que
// en la escena solo hay un Canvas con dos objetos y sus referencias.
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.UI;
using Object = UnityEngine.Object;

namespace WordRunner.EditorTools
{
    public static class UIFeedbackBuilder
    {
        public const string TestSceneName = "UI_Feedback_Test";

        [MenuItem("WordRunner/UI/1. Construir escena UI_Feedback_Test", priority = 60)]
        public static void BuildTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateTestScene();
        }

        /// <summary>Crea y guarda UI_Feedback_Test.unity (sin preguntar; sustituye la escena abierta).</summary>
        public static void CreateTestScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Cámara (necesaria para el AudioListener y para que Game View no salga vacía).
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WordRunnerPalette.SkyTop;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            // Canvas con fondo nocturno y los dos sistemas de interfaz.
            var canvas = UIKit.CreateCanvas("UI_Canvas", 0);
            var background = UIKit.CreateRect("Background", canvas.transform);
            UIKit.Stretch(background);
            background.gameObject.AddComponent<Image>();
            background.gameObject.AddComponent<UIGradientBackdrop>();

            AddFeedbackUi(canvas.transform);
            new GameObject("DebugEventTrigger").AddComponent<DebugEventTrigger>();

            BuilderUtil.EnsureFolder(BuilderUtil.Scenes);
            string path = $"{BuilderUtil.Scenes}/{TestSceneName}.unity";
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UI] Escena creada: {path}. Pulsa Play y usa F1-F6.");
        }

        [MenuItem("WordRunner/UI/2. Añadir HUD y feedback a Gameplay", priority = 61)]
        public static void AddToGameplayScene()
        {
            string path = $"{BuilderUtil.Scenes}/Gameplay.unity";
            if (!File.Exists(path)) { Debug.LogError($"[UI] No existe {path}"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AddToGameplaySceneNoPrompt();
        }

        /// <summary>Abre Gameplay.unity, añade el HUD y el feedback y la guarda (sin preguntar).</summary>
        public static void AddToGameplaySceneNoPrompt()
        {
            string path = $"{BuilderUtil.Scenes}/Gameplay.unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ApplyToOpenScene();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[UI] HUD y feedback añadidos a Gameplay.");
        }

        /// <summary>
        /// Añade el HUD y el feedback a la escena abierta (si no están) y retira el DebugHUD.
        /// Es idempotente: se puede ejecutar varias veces.
        /// </summary>
        public static void ApplyToOpenScene()
        {
            if (Object.FindFirstObjectByType<SentenceHUD>() == null)
            {
                var canvas = UIKit.CreateCanvas("HUD_Canvas", 10);
                AddFeedbackUi(canvas.transform);
            }

            // El HUD definitivo sustituye al HUD de depuración.
            var debugHud = Object.FindFirstObjectByType<DebugHUD>();
            if (debugHud != null) Object.DestroyImmediate(debugHud.gameObject);

            // El FeedbackManager ya reproduce los sonidos de acierto y error de cada oración;
            // se quitan de GameplayAudio para que no suenen dos veces.
            var audio = Object.FindFirstObjectByType<GameplayAudio>();
            if (audio != null)
            {
                BuilderUtil.SetField(audio, "correctClip", null);
                BuilderUtil.SetField(audio, "wrongClip", null);
            }

            var active = EditorSceneManager.GetActiveScene();
            if (active.IsValid()) EditorSceneManager.MarkSceneDirty(active);
        }

        /// <summary>Crea SentenceHUD y FeedbackManager bajo un Canvas y asigna sus referencias y sonidos.</summary>
        public static void AddFeedbackUi(Transform canvasTransform)
        {
            var hudRt = UIKit.CreateRect("SentenceHUD", canvasTransform);
            UIKit.Stretch(hudRt);
            var hud = hudRt.gameObject.AddComponent<SentenceHUD>();

            var feedbackRt = UIKit.CreateRect("FeedbackManager", canvasTransform);
            UIKit.Stretch(feedbackRt);
            var feedback = feedbackRt.gameObject.AddComponent<FeedbackManager>();
            BuilderUtil.SetField(feedback, "hud", hud);

            // Sonidos provisionales (los generados del proyecto). Para usar los de Kenney basta con
            // arrastrar los clips a estos mismos campos del FeedbackManager.
            AssignFeedbackClips(feedback);
        }

        /// <summary>Clips de acierto, intercambio, grave y pop (Kenney si está importado, si no los generados).</summary>
        public static void AssignFeedbackClips(FeedbackManager feedback)
        {
            BuilderUtil.SetField(feedback, "success.clip", SoundSetup.Pick("confirmation_001", "sfx_correct"));
            BuilderUtil.SetField(feedback, "swap.clip", SoundSetup.Pick("switch_001", "sfx_discard"));
            BuilderUtil.SetField(feedback, "missing.clip", SoundSetup.Pick("impactSoft_heavy_000", "sfx_wrong"));
            BuilderUtil.SetField(feedback, "extra.clip", SoundSetup.Pick("impactSoft_medium_000", "sfx_pickup"));
        }
    }
}
