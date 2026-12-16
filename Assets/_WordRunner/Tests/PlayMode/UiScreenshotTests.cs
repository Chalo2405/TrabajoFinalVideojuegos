// ============================================================================
// Capturas de pantalla de la interfaz para revisarla a ojo. Solo se ejecutan si existe la variable
// de entorno WR_SHOTS_DIR (carpeta de salida) y Unity se abre con gráficos (sin -nographics):
//   set WR_SHOTS_DIR=C:\capturas   y   -runTests -testPlatform PlayMode -testFilter UiScreenshotTests
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Progression;
using WordRunner.UI;

namespace WordRunner.Tests
{
    public class UiScreenshotTests
    {
        private string _dir;

        [SetUp]
        public void Setup()
        {
            _dir = System.Environment.GetEnvironmentVariable("WR_SHOTS_DIR");
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore("Sin WR_SHOTS_DIR: no se hacen capturas.");
            Directory.CreateDirectory(_dir);
            UiTestSupport.BeginIsolatedProfile();
        }

        [TearDown] public void Teardown() => UiTestSupport.EndIsolatedProfile("level_01", "debug_level", "tier_0", "tier_1", "tier_2");

        /// <summary>
        /// Captura sin ventana: los Canvas pasan a "Screen Space - Camera" y se dibujan, junto con el
        /// mundo, en una RenderTexture de 1920x1080 con la cámara principal (o una propia).
        /// </summary>
        private IEnumerator Shot(string name)
        {
            yield return null;
            var cam = Camera.main;
            bool ownCamera = cam == null;
            if (ownCamera)
            {
                cam = new GameObject("ShotCamera").AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = WordRunnerPalette.SkyTop;
            }
            var rt = new RenderTexture(1920, 1080, 24);
            var previousTarget = cam.targetTexture;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas))
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = previousTarget;
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            if (ownCamera) Object.Destroy(cam.gameObject);
        }

        private static void Open(string buttonName)
        {
            var b = UiTestSupport.Find<Button>(buttonName);
            EventSystem.current.SetSelectedGameObject(b.gameObject);
            UiTestSupport.Submit(b.gameObject);
        }

        [UnityTest]
        public IEnumerator MainMenuScreens()
        {
            UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            ProgressStore.Current.SaveStars("tier_0", 3);
            ProgressStore.Current.SaveStars("tier_1", 2);
            // Perfil de ejemplo: alcanzó A1 · Avanzado, juega en A1 · Básico, con algo de práctica.
            var learning = WordRunner.Learning.LearningProfile.Current;
            learning.Data.highestTier = 2;
            learning.Difficulty.JumpToTier(1);
            learning.Data.vocabulary = new WordRunner.Learning.MasteryStat { value = 0.78f, seen = 20, correct = 16 };
            learning.Data.wordOrder = new WordRunner.Learning.MasteryStat { value = 0.52f, seen = 20, correct = 11 };
            learning.Data.patterns["S_V_O"] = new WordRunner.Learning.MasteryStat { value = 0.8f, seen = 6, correct = 5 };
            learning.Data.patterns["S_BE_ADJ"] = new WordRunner.Learning.MasteryStat { value = 0.45f, seen = 4, correct = 2 };
            learning.Data.words["w_apple"] = new WordRunner.Learning.MasteryStat { value = 0.3f, seen = 3, correct = 1 };
            learning.Data.words["w_happy"] = new WordRunner.Learning.MasteryStat { value = 0.4f, seen = 2, correct = 1 };
            learning.Data.achievements.Add("primer_paso");
            learning.Data.achievementProgress["trio_perfecto#0"] = 2;
            learning.Data.stats.stagesCompleted = 4; learning.Data.stats.sentencesCorrect = 14; learning.Data.stats.sentencesAttempted = 18;
            learning.Save();
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 4, xp = 60, coins = 180 });
            var shopSave = ProgressStore.Current.LoadCharacters();
            shopSave.owned.Add("frog");
            ProgressStore.Current.SaveCharacters(shopSave);
            yield return UiTestSupport.Load(SceneFlow.MainMenuScene);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("01_menu_principal");

            Open("Button_Seleccionar nivel");
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Shot("02_seleccion_nivel");
            yield return UiTestSupport.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.7f);

            Open("Button_Opciones");
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Shot("03_opciones");
            yield return UiTestSupport.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.7f);

            Open("Button_Perfil");
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Shot("04_perfil");
            yield return UiTestSupport.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.7f);

            // Partidas: la 1 en uso con progreso y la 2 con otra partida; la 3 vacía.
            SaveSlots.NewGame(2);
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 2, xp = 0, coins = 35 });
            SaveSlots.NewGame(1);
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 4, xp = 60, coins = 180 });
            var slotLearning = WordRunner.Learning.LearningProfile.Current;
            slotLearning.Difficulty.JumpToTier(2);
            slotLearning.Data.stats.stagesCompleted = 4;
            slotLearning.Save();
            var catSave = ProgressStore.Current.LoadCharacters();
            catSave.owned.Add("cat"); catSave.selected = "cat";
            ProgressStore.Current.SaveCharacters(catSave);
            yield return UiTestSupport.Load(SceneFlow.MainMenuScene);
            yield return new WaitForSecondsRealtime(0.8f);
            Open("Button_Partidas");
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Shot("08_partidas");
            yield return UiTestSupport.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.7f);

            Open("Button_Tienda");
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Shot("07_tienda");
            yield return UiTestSupport.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.7f);

            Open("Button_Logros");
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Shot("06_logros");
            yield return UiTestSupport.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.7f);

            // Nivel bloqueado: perfil sin progreso.
            ProgressStore.Current = new PlayerPrefsProgressStore("wr.test.shots." + System.Guid.NewGuid().ToString("N") + ".");
            yield return UiTestSupport.Load(SceneFlow.MainMenuScene);
            yield return new WaitForSecondsRealtime(0.8f);
            Open("Button_Seleccionar nivel");
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Shot("05_nivel_bloqueado");
        }

        [UnityTest]
        public IEnumerator FeedbackScreens()
        {
            yield return UiTestSupport.LoadByPath("Assets/_WordRunner/Scenes/UI_Feedback_Test.unity");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return UiTestSupport.Press(Key.F3);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("10_feedback_correcto");
            yield return new WaitForSecondsRealtime(3f);
            yield return UiTestSupport.Press(Key.F4);
            yield return new WaitForSecondsRealtime(3.2f);
            yield return Shot("11_feedback_orden");
            yield return new WaitForSecondsRealtime(3.5f);
            yield return UiTestSupport.Press(Key.F5);
            yield return new WaitForSecondsRealtime(3.2f);
            yield return Shot("12_feedback_falta");
            yield return new WaitForSecondsRealtime(3.5f);
            yield return UiTestSupport.Press(Key.F6);
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Shot("13_feedback_sobra");
        }

        [UnityTest]
        public IEnumerator ProgressionScreens()
        {
            yield return UiTestSupport.LoadByPath("Assets/_WordRunner/Scenes/Progression_Test.unity");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return UiTestSupport.Press(Key.F7);
            yield return UiTestSupport.Press(Key.F9);
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Shot("20_level_up");
            yield return new WaitForSecondsRealtime(3.5f);
            yield return UiTestSupport.Press(Key.F8);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("21_resultados_estrellas");
            yield return new WaitForSecondsRealtime(4.5f);
            yield return Shot("22_resultados_final");
        }

        [UnityTest]
        public IEnumerator GameplayScreens()
        {
            SceneManager.LoadScene(SceneFlow.GameplayScene);
            float t = 6f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) && t > 0f) { t -= Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(1.5f);
            var target = WordRunner.Words.SentenceBuilder.Active.Target;
            foreach (var w in WordRunner.Words.WordCatalog.Default.ResolveWords(target.wordIds.Take(2))) GameEvents.RaiseWordCollected(w);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("30_gameplay_hud");

            // Modo editor: palabra seleccionada y agarrada.
            var builder = WordRunner.Words.SentenceBuilder.Active;
            builder.SetEditing(true);
            builder.MoveCursor(-1);
            builder.ToggleGrab();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("32_modo_editor");
            builder.SetEditing(false);

            GameManager.Instance.SetPaused(true);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("31_gameplay_pausa");
            var controls = UiTestSupport.Find<Button>("Button_Controles");
            EventSystem.current.SetSelectedGameObject(controls.gameObject);
            UiTestSupport.Submit(controls.gameObject);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("33_controles");

            // Pantalla "¡Sin vidas!": partida nueva y tres oraciones enviadas mal.
            GameManager.Instance.SetPaused(false);
            SceneManager.LoadScene(SceneFlow.GameplayScene);
            yield return null;
            float wait = 6f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing ||
                    WordRunner.Words.SentenceBuilder.Active == null || WordRunner.Words.SentenceBuilder.Active.Target == null) && wait > 0f)
            { wait -= Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(0.8f);
            for (int i = 0; i < 3 && GameManager.Instance.State == GameState.Playing; i++)
            {
                var builderNow = WordRunner.Words.SentenceBuilder.Active;
                var tgt = builderNow != null ? builderNow.Target : null;
                if (tgt == null) break;
                GameEvents.RaiseWordCollected(WordRunner.Words.WordCatalog.Default.GetWord(tgt.wordIds[tgt.wordIds.Length - 1]));
                builderNow.Submit();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("34_sin_vidas");
        }
    }
}
