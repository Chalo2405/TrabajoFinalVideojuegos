// ============================================================================
// Navegación entre escenas con fundido. API estática para todo el equipo:
//   SceneFlow.LoadMainMenu();      SceneFlow.LoadLevel(0);
//   SceneFlow.RestartLevel();      SceneFlow.LoadNextLevel();
// Escenas esperadas en Build Settings: Bootstrap, MainMenu (de B), Gameplay.
// ============================================================================
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using WordRunner.Core;

namespace WordRunner.Levels
{
    public static class SceneFlow
    {
        public const string BootstrapScene = "Bootstrap";
        public const string MainMenuScene = "MainMenu";
        public const string GameplayScene = "Gameplay";

        /// <summary>Índice del nivel elegido (en LevelCatalog). -1 = usar el nivel por defecto de la escena.</summary>
        public static int CurrentLevelIndex { get; private set; } = -1;
        public static bool IsLoading { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { CurrentLevelIndex = -1; IsLoading = false; }

        public static bool MainMenuAvailable => Application.CanStreamedLevelBeLoaded(MainMenuScene);

        /// <summary>Lo usa Bootstrap: menú si existe, si no el primer nivel.</summary>
        public static void LoadMainMenuOrFirstLevel()
        {
            if (MainMenuAvailable) LoadMainMenu();
            else LoadLevel(0);
        }

        public static void LoadMainMenu() => Load(MainMenuScene);

        public static void LoadLevel(int index)
        {
            CurrentLevelIndex = index;
            Load(GameplayScene);
        }

        public static void RestartLevel() => Load(GameplayScene);

        /// <summary>Carga el siguiente nivel del catálogo; si no hay más, vuelve al menú (o al primero).</summary>
        public static void LoadNextLevel()
        {
            var catalog = LevelCatalog.Instance;
            int next = Mathf.Max(0, CurrentLevelIndex) + 1;
            if (catalog != null && next < catalog.Count) LoadLevel(next);
            else LoadMainMenuOrFirstLevel();
        }

        /// <summary>Permite que el LevelLoader registre qué nivel se está jugando cuando se abre Gameplay directo.</summary>
        public static void NotifyLevelStarted(int index) => CurrentLevelIndex = index;

        private static void Load(string scene)
        {
            if (IsLoading) return;
            ScreenFader.Instance.StartCoroutine(LoadRoutine(scene));
        }

        private static IEnumerator LoadRoutine(string scene)
        {
            IsLoading = true;
            yield return ScreenFader.FadeOut(0.35f);
            Time.timeScale = 1f; // por si se sale desde la pausa
            var op = SceneManager.LoadSceneAsync(scene);
            if (op == null)
            {
                Debug.LogError($"[SceneFlow] La escena '{scene}' no está en Build Settings.");
                yield return ScreenFader.FadeIn(0.2f);
                IsLoading = false;
                yield break;
            }
            while (!op.isDone) yield return null;
            yield return ScreenFader.FadeIn(0.45f);
            IsLoading = false;
        }
    }
}
