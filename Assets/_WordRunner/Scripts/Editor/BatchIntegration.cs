// ============================================================================
// Integración completa de la interfaz en un solo paso (sin diálogos; para modo batch):
//   Unity.exe -batchmode -projectPath . -executeMethod WordRunner.EditorTools.BatchIntegration.Run -quit
// Guarda sprites, prefabs, fuente, assets y escenas, y NO regenera mapas, prefabs de jugabilidad
// ni la escena Gameplay desde cero: solo le añade (si faltan) el HUD, el feedback, la progresión y
// la pausa. Las escenas MainMenu, UI_Feedback_Test y Progression_Test sí se crean de nuevo.
// ============================================================================
using System;
using UnityEditor;
using UnityEngine;

namespace WordRunner.EditorTools
{
    public static class BatchIntegration
    {
        [MenuItem("WordRunner/UI/10. Integración completa (todo lo anterior)", priority = 69)]
        public static void RunMenu() => RunAll();

        public static void Run()
        {
            try
            {
                RunAll();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void RunAll()
        {
            MenuProgressionBuilder.CreateAssets();
            UIAssetBuilder.CreateFredokaFontAsset();
            UIAssetBuilder.SaveSprites();
            UIAssetBuilder.SavePrefabs();

            UIFeedbackBuilder.CreateTestScene();
            MenuProgressionBuilder.CreateProgressionTestScene();
            MenuProgressionBuilder.CreateMainMenuScene();      // también actualiza Build Settings

            UIFeedbackBuilder.AddToGameplaySceneNoPrompt();
            MenuProgressionBuilder.AddToGameplaySceneNoPrompt();
            SoundSetup.AssignAll();
            // RF13: el Audio Mixer se crea solo si falta (así conserva su GUID entre integraciones).
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(AudioMixerBuilder.MixerPath) == null) AudioMixerBuilder.Create();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Integración] Escenas, prefabs, fuente y assets de UI guardados.");
        }
    }
}
