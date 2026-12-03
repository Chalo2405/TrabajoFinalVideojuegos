// ============================================================================
// Elige los clips de sonido: los de Kenney (CC0, Interface Sounds e Impact Sounds) si están
// importados en Audio/Kenney, y si no los clips generados del proyecto.
//   WordRunner > UI > 8. Asignar sonidos de Kenney   vuelve a asignarlos a mano.
// Procedencia y licencia: Audio/Kenney/LEEME.md.
// ============================================================================
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WordRunner.UI;

namespace WordRunner.EditorTools
{
    public static class SoundSetup
    {
        public const string KenneyFolder = BuilderUtil.Root + "/Audio/Kenney";

        /// <summary>Clip de Kenney con ese nombre de archivo (sin extensión), o null si no está importado.</summary>
        public static AudioClip Kenney(string fileName)
        {
            if (!AssetDatabase.IsValidFolder(KenneyFolder)) return null;
            return AssetDatabase.FindAssets($"{fileName} t:AudioClip", new[] { KenneyFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileNameWithoutExtension(p) == fileName)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .FirstOrDefault();
        }

        /// <summary>Kenney si existe; si no, el clip generado.</summary>
        public static AudioClip Pick(string kenneyName, string generatedName) =>
            Kenney(kenneyName) ?? BuilderUtil.Clip(generatedName);

        [MenuItem("WordRunner/UI/8. Asignar sonidos de Kenney", priority = 67)]
        public static void AssignKenneyMenu() => AssignAll();

        /// <summary>Asigna los sonidos al UITheme y al FeedbackManager de las escenas (sobrescribe los actuales).</summary>
        public static void AssignAll()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(BuilderUtil.Root + "/Resources/UI/UITheme.asset");
            if (theme != null)
            {
                Set(theme, "moveClip", Pick("tick_001", "sfx_discard"));
                Set(theme, "confirmClip", Pick("click_002", "sfx_pickup"));
                Set(theme, "backClip", Pick("back_001", "sfx_reject"));
                Set(theme, "starClip", Pick("pluck_001", "sfx_checkpoint"));
                Set(theme, "coinClip", Pick("tick_002", "sfx_pickup"));
                Set(theme, "levelUpClip", Pick("confirmation_003", "sfx_level_complete"));
                EditorUtility.SetDirty(theme);
            }

            foreach (var name in new[] { "Gameplay", UIFeedbackBuilder.TestSceneName })
            {
                string path = $"{BuilderUtil.Scenes}/{name}.unity";
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var feedback = Object.FindFirstObjectByType<FeedbackManager>();
                if (feedback != null)
                {
                    UIFeedbackBuilder.AssignFeedbackClips(feedback);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Sonido] Clips asignados" + (Kenney("tick_001") != null ? " (Kenney)." : " (generados: no hay clips de Kenney en Audio/Kenney)."));
        }

        private static void Set(Object target, string field, AudioClip clip)
        {
            if (clip != null) BuilderUtil.SetField(target, field, clip);
        }
    }
}
