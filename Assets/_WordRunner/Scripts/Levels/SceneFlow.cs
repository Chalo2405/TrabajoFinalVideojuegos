// ============================================================================
// Navegación entre escenas con fundido. API estática para todo el equipo:
//   SceneFlow.LoadMainMenu();      SceneFlow.LoadLevel(nivelDeIngles);
//   SceneFlow.RestartLevel();      SceneFlow.LoadNextLevel();
// Escenas esperadas en Build Settings: Bootstrap, MainMenu (de B), Gameplay.
//
// Con la dificultad dinámica un "nivel" es un NIVEL DE INGLÉS (0 = A1 · Inicial ...
// 5 = A2 · Avanzado), no un mapa fijo: cada partida se genera al momento.
//   LoadLevel(n)    -> empezar en el nivel n (Seleccionar nivel)
//   LoadNextLevel() -> nueva partida con el nivel que el jugador tenga ahora
//   RestartLevel()  -> nueva partida empezando en el mismo nivel que la anterior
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

        /// <summary>Nivel de inglés con el que empezó la partida actual (-1 = aún no hay partida).</summary>
        public static int CurrentLevelIndex { get; private set; } = -1;
        /// <summary>Nivel pedido para la próxima partida (-1 = el que tenga guardado el jugador).</summary>
        public static int RequestedTier { get; private set; } = -1;
        public static bool IsLoading { get; private set; }

        /// <summary>Solo pruebas: forzar el mapa (índice en LevelCatalog) y la semilla aleatoria (0 = aleatoria).</summary>
        public static int ForcedMapIndex { get; set; } = -1;
        public static int StageSeed { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CurrentLevelIndex = -1; RequestedTier = -1; IsLoading = false;
            ForcedMapIndex = -1; StageSeed = 0;
        }

        public static bool MainMenuAvailable => Application.CanStreamedLevelBeLoaded(MainMenuScene);

        /// <summary>Lo usa Bootstrap: menú si existe, si no una partida.</summary>
        public static void LoadMainMenuOrFirstLevel()
        {
            if (MainMenuAvailable) LoadMainMenu();
            else LoadNextLevel();
        }

        public static void LoadMainMenu() => Load(MainMenuScene);

        /// <summary>Partida empezando en un nivel de inglés concreto.</summary>
        public static void LoadLevel(int tier)
        {
            RequestedTier = Mathf.Max(0, tier);
            Load(GameplayScene);
        }

        /// <summary>Nueva partida con el mismo nivel de inicio que la anterior (contenido nuevo).</summary>
        public static void RestartLevel()
        {
            RequestedTier = CurrentLevelIndex;
            Load(GameplayScene);
        }

        /// <summary>Siguiente partida: el nivel lo decide la dificultad dinámica.</summary>
        public static void LoadNextLevel()
        {
            RequestedTier = -1;
            Load(GameplayScene);
        }

        /// <summary>El LevelLoader registra con qué nivel empezó la partida.</summary>
        public static void NotifyLevelStarted(int tier)
        {
            CurrentLevelIndex = tier;
            RequestedTier = -1; // la petición ya se usó
        }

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
