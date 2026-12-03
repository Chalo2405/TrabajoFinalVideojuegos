// ============================================================================
// Pruebas de interfaz del menú principal (RF14): logo con Fredoka, EventSystem, orden del foco,
// selección de nivel (estrellas y bloqueos), volver con Esc, opciones guardadas y vuelo a Gameplay.
// Usan un perfil aislado: nunca tocan las preferencias reales.
// ============================================================================
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Progression;
using WordRunner.UI;

namespace WordRunner.Tests
{
    public class UiMenuTests
    {
        [SetUp] public void Setup() => UiTestSupport.BeginIsolatedProfile();
        [TearDown] public void Teardown() => UiTestSupport.EndIsolatedProfile("level_01", "level_02");

        private static IEnumerator OpenMenu()
        {
            yield return UiTestSupport.Load(SceneFlow.MainMenuScene);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        [UnityTest]
        public IEnumerator Bootstrap_GoesStraightToTheMainMenu()
        {
            SceneManager.LoadScene(SceneFlow.BootstrapScene);
            float timeout = 8f;
            while (SceneManager.GetActiveScene().name != SceneFlow.MainMenuScene && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneFlow.MainMenuScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsNotNull(Object.FindFirstObjectByType<MainMenuController>());
        }

        [UnityTest]
        public IEnumerator Logo_UsesTheFredokaTitleFont()
        {
            yield return OpenMenu();
            var theme = UITheme.Current;
            Assert.IsNotNull(theme.titleFont, "El UITheme no tiene titleFont (Fredoka)");
            StringAssert.Contains("Fredoka", theme.titleFont.name);

            var logo = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None).First(t => t.text == "WordRunner");
            Assert.AreSame(theme.titleFont, logo.font, "El logo no usa Fredoka");
            Assert.IsTrue(logo.font.HasCharacter('W'), "La fuente no puede dibujar el logo");
        }

        [UnityTest]
        public IEnumerator EventSystem_IsUnique_AndWiredToTheUiActions()
        {
            yield return OpenMenu();
            var systems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            Assert.AreEqual(1, systems.Length, "Debe haber un único EventSystem");
            Assert.IsNull(systems[0].GetComponent<StandaloneInputModule>(), "No debe quedar el módulo antiguo");
            var module = systems[0].GetComponent<InputSystemUIInputModule>();
            Assert.IsNotNull(module);
            Assert.AreSame(InputHub.Asset, module.actionsAsset);
            Assert.AreEqual("UI/Navigate", module.move.action.actionMap.name + "/" + module.move.action.name);
            Assert.AreEqual("Submit", module.submit.action.name);
            Assert.AreEqual("Cancel", module.cancel.action.name);

            // Esas acciones aceptan teclado y mando.
            var paths = InputHub.Asset.FindAction("UI/Navigate").bindings.Select(b => b.path).ToList();
            Assert.IsTrue(paths.Any(p => p.Contains("<Gamepad>/dpad")) && paths.Any(p => p.Contains("<Gamepad>/leftStick")));
            Assert.IsTrue(paths.Any(p => p.Contains("<Keyboard>")) || InputHub.Asset.FindAction("UI/Navigate").bindings.Any(b => b.isComposite));
            Assert.IsTrue(InputHub.Asset.FindAction("UI/Cancel").bindings.Any(b => b.path == "<Gamepad>/buttonEast"));
            Assert.IsTrue(InputHub.Asset.FindAction("UI/Cancel").bindings.Any(b => b.path == "<Keyboard>/escape"));
        }

        [UnityTest]
        public IEnumerator MainScreen_FirstSelected_AndExplicitFocusOrder_WithWrap()
        {
            yield return OpenMenu();
            Assert.AreEqual("Button_Jugar", UiTestSupport.Selected);

            string[] order = { "Button_Seleccionar nivel", "Button_Perfil", "Button_Logros", "Button_Opciones", "Button_Salir", "Button_Jugar" };
            foreach (var expected in order)
            {
                UiTestSupport.Move(MoveDirection.Down);
                Assert.AreEqual(expected, UiTestSupport.Selected);
            }
            UiTestSupport.Move(MoveDirection.Up); // da la vuelta hacia arriba
            Assert.AreEqual("Button_Salir", UiTestSupport.Selected);
        }

        [UnityTest]
        public IEnumerator FocusedElement_ScalesTo108_AndShowsAGlow()
        {
            yield return OpenMenu();
            var focused = UiTestSupport.Find<Button>("Button_Jugar");
            var other = UiTestSupport.Find<Button>("Button_Salir");
            yield return new WaitForSecondsRealtime(0.4f);
            var visual = focused.transform.Find("Visual");
            Assert.AreEqual(FocusFx.FocusScale, visual.localScale.x, 0.01f);
            Assert.Greater(visual.Find("Glow").GetComponent<Image>().color.a, 0.5f, "El borde brillante no se ve");
            Assert.AreEqual(1f, other.transform.Find("Visual").localScale.x, 0.01f);
            Assert.AreEqual(1.08f, FocusFx.FocusScale, 0.0001f);
        }

        [UnityTest]
        public IEnumerator EveryScreen_HasAFirstSelected_AndBackWithEscape_RestoresFocus()
        {
            yield return OpenMenu();
            var manager = Object.FindFirstObjectByType<MenuManager>();

            // Seleccionar nivel / Perfil / Logros / Opciones: cada una abre con su elemento inicial y Esc vuelve.
            string[] buttons = { "Button_Seleccionar nivel", "Button_Perfil", "Button_Logros", "Button_Opciones" };
            string[] firsts = { "Card_1", "Button_Volver", "Button_Volver", "Row_Música" };
            for (int i = 0; i < buttons.Length; i++)
            {
                var opener = UiTestSupport.Find<Button>(buttons[i]);
                EventSystem.current.SetSelectedGameObject(opener.gameObject);
                UiTestSupport.Submit(opener.gameObject);
                yield return new WaitForSecondsRealtime(0.7f);
                Assert.AreEqual(2, manager.Depth, buttons[i]);
                Assert.AreEqual(firsts[i], UiTestSupport.Selected, "firstSelected de " + buttons[i]);

                yield return UiTestSupport.Press(Key.Escape);
                yield return new WaitForSecondsRealtime(0.7f);
                Assert.AreEqual(1, manager.Depth, "Esc debía volver");
                Assert.AreEqual(buttons[i], UiTestSupport.Selected, "El foco no se restauró en " + buttons[i]);
            }
        }

        [UnityTest]
        public IEnumerator LevelSelect_ShowsNameCefrStars_AndLocksLevelsUntilThePreviousIsDone()
        {
            var catalog = LevelCatalog.Instance;
            Assert.GreaterOrEqual(catalog.Count, 2);
            ProgressStore.Current.SaveStars(catalog.Get(0).id, 2);

            yield return OpenMenu();
            var opener = UiTestSupport.Find<Button>("Button_Seleccionar nivel");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);

            var card1 = UiTestSupport.Find<Button>("Card_1").transform.Find("Visual");
            Assert.AreEqual(LevelSelectScreen.CardTitle(catalog.Get(0)), card1.Find("Name").GetComponent<TextMeshProUGUI>().text);
            Assert.IsFalse(string.IsNullOrWhiteSpace(card1.Find("Name").GetComponent<TextMeshProUGUI>().text));
            Assert.AreEqual(catalog.Get(0).cefrLevel.ToString(), card1.Find("Cefr/Text").GetComponent<TextMeshProUGUI>().text);
            Assert.IsTrue(card1.Find("Stars").gameObject.activeSelf);
            Assert.IsFalse(card1.Find("Padlock").gameObject.activeSelf);
            Color gold = WordRunnerPalette.Warning;
            Assert.AreEqual(gold, card1.Find("Stars/Star0").GetComponent<Image>().color);
            Assert.AreEqual(gold, card1.Find("Stars/Star1").GetComponent<Image>().color);
            Assert.AreNotEqual(gold, card1.Find("Stars/Star2").GetComponent<Image>().color, "Solo 2 estrellas");

            // Con el nivel 1 completado, el 2 está desbloqueado.
            var card2 = UiTestSupport.Find<Button>("Card_2").transform.Find("Visual");
            Assert.IsFalse(card2.Find("Padlock").gameObject.activeSelf, "El nivel 2 debería estar desbloqueado");

            // Con un perfil sin progreso, el nivel 2 aparece bloqueado y no se puede iniciar.
            ProgressStore.Current = new PlayerPrefsProgressStore("wr.test.empty." + System.Guid.NewGuid().ToString("N") + ".");
            yield return OpenMenu();
            opener = UiTestSupport.Find<Button>("Button_Seleccionar nivel");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);

            var locked = UiTestSupport.Find<Button>("Card_2");
            Assert.IsTrue(locked.transform.Find("Visual/Padlock").gameObject.activeSelf, "Debe mostrar el candado");
            Assert.IsFalse(locked.transform.Find("Visual/Stars").gameObject.activeSelf);
            Assert.AreEqual(new Color(0.17f, 0.2f, 0.26f, 0.92f).r, locked.transform.Find("Visual/Body").GetComponent<Image>().color.r, 0.01f, "Debe verse gris");
            locked.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(SceneFlow.MainMenuScene, SceneManager.GetActiveScene().name, "Un nivel bloqueado no debe iniciarse");
            Assert.IsFalse(SceneFlow.IsLoading);
        }

        [UnityTest]
        public IEnumerator Jugar_LoadsGameplay_AtTheFirstPendingLevel()
        {
            yield return OpenMenu();
            Assert.AreEqual(0, LevelSelectScreen.FirstPendingLevel());
            UiTestSupport.Submit(UiTestSupport.Find<Button>("Button_Jugar").gameObject);

            float timeout = 8f;
            while (SceneManager.GetActiveScene().name != SceneFlow.GameplayScene && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneFlow.GameplayScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual("level_01", GameManager.Instance.Level.id);
        }

        [UnityTest]
        public IEnumerator Options_AreSaved_AndRestoredWhenTheMenuReopens()
        {
            yield return OpenMenu();
            var opener = UiTestSupport.Find<Button>("Button_Opciones");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);

            UiTestSupport.Find<Slider>("Row_Música").value = 0.3f;
            UiTestSupport.Find<Slider>("Row_Efectos").value = 0.45f;
            UiTestSupport.Find<Slider>("Row_Voz").value = 0.6f;
            Assert.AreEqual(0.3f, OptionsStore.MusicVolume, 0.001f);
            Assert.AreEqual(0.45f, OptionsStore.SfxVolume, 0.001f);
            Assert.AreEqual(0.6f, OptionsStore.VoiceVolume, 0.001f);

            // Cambiar la resolución con las flechas (el spinner cambia con izquierda/derecha).
            var spinner = UiTestSupport.Find<MenuSpinner>("Row_Resolución");
            var resolutions = OptionsStore.AvailableResolutions();
            int before = spinner.Index;
            EventSystem.current.SetSelectedGameObject(spinner.gameObject);
            UiTestSupport.Move(MoveDirection.Right);
            Assert.AreEqual((before + 1) % resolutions.Count, spinner.Index);
            Assert.AreEqual(OptionsStore.Name(resolutions[spinner.Index]), OptionsStore.ResolutionName);

            // Reabrir el menú: las opciones se restauran.
            yield return OpenMenu();
            opener = UiTestSupport.Find<Button>("Button_Opciones");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.AreEqual(0.3f, UiTestSupport.Find<Slider>("Row_Música").value, 0.001f);
            Assert.AreEqual(0.45f, UiTestSupport.Find<Slider>("Row_Efectos").value, 0.001f);
            Assert.AreEqual(0.6f, UiTestSupport.Find<Slider>("Row_Voz").value, 0.001f);
            Assert.AreEqual(OptionsStore.Name(resolutions[spinner.Index]), OptionsStore.ResolutionName);
        }

        [UnityTest]
        public IEnumerator VolumeBinder_AppliesMusicSfxAndVoice_ToTestSources()
        {
            var go = new GameObject("TestSources");
            var voice = go.AddComponent<AudioSource>(); voice.volume = 1f; voice.playOnAwake = false;
            var voiceBinder = go.AddComponent<AudioVolumeBinder>(); voiceBinder.Category = AudioCategory.Voice;
            var musicGo = new GameObject("Music"); var music = musicGo.AddComponent<AudioSource>(); music.volume = 0.5f; music.playOnAwake = false;
            musicGo.AddComponent<AudioVolumeBinder>().Category = AudioCategory.Music;

            OptionsStore.VoiceVolume = 0.25f;
            OptionsStore.MusicVolume = 0.5f;
            yield return null;
            yield return null;
            Assert.AreEqual(0.25f, voice.volume, 0.001f, "Voz");
            Assert.AreEqual(0.25f, music.volume, 0.001f, "Música: base 0.5 x opción 0.5");

            // Si otro script cambia el volumen base (como hace LevelLoader), se respeta y se escala.
            music.volume = 1f;
            yield return null;
            yield return null;
            Assert.AreEqual(0.5f, music.volume, 0.001f);

            Object.Destroy(go); Object.Destroy(musicGo);
        }
    }
}
