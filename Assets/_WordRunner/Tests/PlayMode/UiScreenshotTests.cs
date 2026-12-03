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

        [TearDown] public void Teardown() => UiTestSupport.EndIsolatedProfile("level_01", "debug_level");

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
            ProgressStore.Current.SaveStars("level_01", 2);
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
            GameManager.Instance.SetPaused(true);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("31_gameplay_pausa");
        }
    }
}
