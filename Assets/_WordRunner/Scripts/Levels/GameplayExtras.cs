// ============================================================================
// Instala en la escena Gameplay los sistemas de la entrega final que no dependen
// de la construcción de la escena (así funcionan aunque la escena sea antigua):
//   - LearningDirector  (RF5/RF6/RF11) junto al LevelLoader
//   - TtsSpeaker        (RF10) voz con resaltado
//   - PerformanceAudio  (RF13) snapshots del mixer según el desempeño
//   - DifficultyHud     (RF6)  insignia del nivel de inglés, vidas y ayuda adaptativa
//   - LevelFailedScreen        pantalla "¡Sin vidas!"
//   - CharacterSkin            el personaje elegido en la tienda
// Si la escena ya los trae, no se duplican.
// ============================================================================
using UnityEngine;
using UnityEngine.SceneManagement;
using WordRunner.Characters;
using WordRunner.Learning;
using WordRunner.Speech;
using WordRunner.UI;

namespace WordRunner.Levels
{
    public static class GameplayExtras
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Install(); // la escena con la que arrancó el juego
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install();

        public static void Install()
        {
            var loader = Object.FindFirstObjectByType<LevelLoader>();
            if (loader == null) return; // no es una escena de juego

            if (Object.FindFirstObjectByType<LearningDirector>() == null) loader.gameObject.AddComponent<LearningDirector>();
            if (Object.FindFirstObjectByType<TtsSpeaker>() == null) TtsSpeaker.Ensure();
            if (Object.FindFirstObjectByType<PerformanceAudio>() == null) loader.gameObject.AddComponent<PerformanceAudio>();
            if (Object.FindFirstObjectByType<DifficultyHud>() == null)
                UIKit.CreateCanvas("DifficultyHud", 12).gameObject.AddComponent<DifficultyHud>();
            if (Object.FindFirstObjectByType<LevelFailedScreen>() == null)
                UIKit.CreateCanvas("LevelFailedScreen", 40).gameObject.AddComponent<LevelFailedScreen>();
            var player = Object.FindFirstObjectByType<WordRunner.Player.PlayerController>();
            if (player != null && player.GetComponentInChildren<CharacterSkin>() == null)
            {
                // El SpriteRenderer que anima el Animator (el cambio de piel se aplica sobre él).
                var animator = player.GetComponentInChildren<Animator>();
                var host = animator != null ? animator.gameObject : player.GetComponentInChildren<SpriteRenderer>()?.gameObject;
                if (host != null && host.GetComponent<SpriteRenderer>() != null) host.AddComponent<CharacterSkin>();
            }
        }
    }
}
