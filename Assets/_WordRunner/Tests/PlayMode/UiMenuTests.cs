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
using WordRunner.Learning;
using WordRunner.Levels;
using WordRunner.Progression;
using WordRunner.UI;
using WordRunner.Words;

namespace WordRunner.Tests
{
    public class UiMenuTests
    {
        [SetUp] public void Setup() => UiTestSupport.BeginIsolatedProfile();
        [TearDown] public void Teardown() => UiTestSupport.EndIsolatedProfile("level_01", "level_02", "tier_0", "tier_1", "tier_2", "tier_3", "tier_4", "tier_5");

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

            string[] order = { "Button_Partidas", "Button_Seleccionar nivel", "Button_Tienda", "Button_Perfil", "Button_Logros", "Button_Opciones", "Button_Salir", "Button_Jugar" };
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
            string[] buttons = { "Button_Partidas", "Button_Seleccionar nivel", "Button_Tienda", "Button_Perfil", "Button_Logros", "Button_Opciones" };
            string[] firsts = { "Slot_1", "Card_1", "Character_blob", "Button_Volver", "Button_Volver", "Row_Música" };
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
        public IEnumerator LevelSelect_ShowsEnglishLevels_WithCefrStars_AndLocksTheOnesNotReached()
        {
            // El jugador llegó a A1 · Avanzado (nivel 3) pero lo perdió: ahora está en A1 · Básico
            // y el nivel 3 vuelve a estar BLOQUEADO hasta superar otra vez el nivel 2.
            var profile = LearningProfile.Current;
            profile.Data.highestTier = 2;
            profile.Difficulty.JumpToTier(1);
            profile.Save();
            ProgressStore.Current.SaveStars(LevelSelectScreen.StageId(1), 2);

            yield return OpenMenu();
            var opener = UiTestSupport.Find<Button>("Button_Seleccionar nivel");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);

            var config = DifficultyConfig.Default;
            Assert.AreEqual(6, config.TierCount);
            for (int i = 0; i < config.TierCount; i++) Assert.IsNotNull(UiTestSupport.Find<Button>($"Card_{i + 1}"), $"Falta la tarjeta {i + 1}");
            Assert.AreEqual("Card_2", UiTestSupport.Selected, "El foco empieza en el nivel actual del jugador");

            var card2 = UiTestSupport.Find<Button>("Card_2").transform.Find("Visual");
            Assert.AreEqual("A1 · Básico", card2.Find("Name").GetComponent<TextMeshProUGUI>().text);
            Assert.AreEqual("A1", card2.Find("Cefr/Text").GetComponent<TextMeshProUGUI>().text);
            Assert.IsTrue(card2.Find("CurrentTag").gameObject.activeSelf, "Debe marcarse como TU NIVEL");
            Color gold = WordRunnerPalette.Warning;
            Assert.AreEqual(gold, card2.Find("Stars/Star0").GetComponent<Image>().color);
            Assert.AreEqual(gold, card2.Find("Stars/Star1").GetComponent<Image>().color);
            Assert.AreNotEqual(gold, card2.Find("Stars/Star2").GetComponent<Image>().color, "Solo 2 estrellas");

            Assert.IsTrue(UiTestSupport.Find<Button>("Card_3").transform.Find("Visual/Padlock").gameObject.activeSelf,
                "Perdió el nivel 3: queda bloqueado hasta superar el nivel 2");
            Assert.IsFalse(UiTestSupport.Find<Button>("Card_1").transform.Find("Visual/Padlock").gameObject.activeSelf);
            var a2 = UiTestSupport.Find<Button>("Card_4").transform.Find("Visual");
            Assert.AreEqual("A2", a2.Find("Cefr/Text").GetComponent<TextMeshProUGUI>().text);
            Assert.IsTrue(a2.Find("Padlock").gameObject.activeSelf, "A2 aún no se alcanzó: debe verse el candado");
            Assert.IsFalse(a2.Find("Stars").gameObject.activeSelf);
            Assert.AreEqual(new Color(0.17f, 0.2f, 0.26f, 0.92f).r, a2.Find("Body").GetComponent<Image>().color.r, 0.01f, "Debe verse gris");

            UiTestSupport.Find<Button>("Card_4").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(SceneFlow.MainMenuScene, SceneManager.GetActiveScene().name, "Un nivel bloqueado no debe iniciarse");
            Assert.IsFalse(SceneFlow.IsLoading);

            // Repetir un nivel inferior desbloqueado: se juega ese, sin perder lo desbloqueado.
            UiTestSupport.Find<Button>("Card_1").onClick.Invoke();
            float timeout = 8f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneFlow.GameplayScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(0, SceneFlow.CurrentLevelIndex);
            Assert.AreEqual(0, LearningDirector.Instance.StageStartTier, "Se juega el nivel 1");
            Assert.AreEqual(1, LearningDirector.Instance.Tier, "El nivel desbloqueado sigue siendo el 2");
            Assert.AreEqual("tier_0", GameManager.Instance.StageId);
            Assert.AreEqual("level_01", GameManager.Instance.Level.id, "Cada nivel usa su propio mapa");
            Assert.AreEqual(config.Get(0).sentencesPerStage, GameManager.Instance.SentencesTotal);
        }

        [UnityTest]
        public IEnumerator Jugar_ContinuesAtThePlayersCurrentEnglishLevel()
        {
            var profile = LearningProfile.Current;
            profile.Data.highestTier = 1;
            profile.Difficulty.JumpToTier(1);
            profile.Save();

            yield return OpenMenu();
            Assert.AreEqual(1, LevelSelectScreen.FirstPendingLevel());
            UiTestSupport.Submit(UiTestSupport.Find<Button>("Button_Jugar").gameObject);

            float timeout = 8f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneFlow.GameplayScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, LearningDirector.Instance.StageStartTier, "Debe seguir en A1 · Básico");
            Assert.AreEqual("tier_1", GameManager.Instance.StageId);
            var tier = DifficultyConfig.Default.Get(1);
            var target = SentenceBuilder.Active.Target;
            Assert.IsTrue(tier.Allows(target), $"La oración {target.id} no corresponde al nivel A1 · Básico");
        }

        [UnityTest]
        public IEnumerator Profile_ShowsCefrPanel_WithVocabularyVsWordOrder()
        {
            var profile = LearningProfile.Current;
            profile.Data.vocabulary = new MasteryStat { value = 0.8f, seen = 10, correct = 8 };
            profile.Data.wordOrder = new MasteryStat { value = 0.4f, seen = 10, correct = 4 };
            profile.Data.patterns["S_V_O"] = new MasteryStat { value = 0.75f, seen = 4, correct = 3 };
            profile.Save();

            yield return OpenMenu();
            var opener = UiTestSupport.Find<Button>("Button_Perfil");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);

            var view = Object.FindFirstObjectByType<ProfileScreen>();
            Assert.IsNotNull(view, "El perfil ya no debe ser 'Próximamente'");
            Assert.AreEqual(0.8f, view.Shown["Vocabulario"], 0.001f);
            Assert.AreEqual(0.4f, view.Shown["Orden de palabras"], 0.001f);
            Assert.AreEqual(0.75f, view.Shown["Sujeto + verbo + objeto"], 0.001f);
            Assert.IsTrue(view.Shown.ContainsKey("A1") && view.Shown.ContainsKey("A2"), "Debe mostrar el dominio por nivel MCER");
            var texts = view.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text).ToList();
            Assert.IsTrue(texts.Any(t => t.Contains("A1 · Inicial")), "Debe mostrar el nivel de inglés actual");
        }

        [UnityTest]
        public IEnumerator Achievements_ListsEveryAchievement_WithUnlockedOnesAndProgress()
        {
            var profile = LearningProfile.Current;
            profile.Data.achievements.Add("primer_paso");
            profile.Data.achievementProgress["trio_perfecto#0"] = 2;
            profile.Save();

            yield return OpenMenu();
            var opener = UiTestSupport.Find<Button>("Button_Logros");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);

            var view = Object.FindFirstObjectByType<AchievementsScreen>();
            Assert.IsNotNull(view);
            Assert.AreEqual(AchievementCatalog.Default.achievements.Count, view.TotalShown);
            Assert.GreaterOrEqual(view.TotalShown, 8);
            Assert.AreEqual(1, view.UnlockedShown);
            var trio = UiTestSupport.Find<RectTransform>("Achievement_trio_perfecto");
            Assert.AreEqual("2 / 3", trio.Find("State").GetComponent<TextMeshProUGUI>().text, "Racha de niveles perfectos");
            var first = UiTestSupport.Find<RectTransform>("Achievement_primer_paso");
            Assert.AreEqual("Conseguido", first.Find("State").GetComponent<TextMeshProUGUI>().text);
        }

        [UnityTest]
        public IEnumerator Shop_LocksByLevel_SellsWithCoins_AndTheBoughtCharacterIsUsedInGame()
        {
            var cat = WordRunner.Characters.CharacterCatalog.Instance.Get("cat");
            // Nivel 2 con muchas monedas: el gatito (nivel 3) aún está bloqueado.
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 2, xp = 0, coins = 500 });
            yield return OpenMenu();
            var opener = UiTestSupport.Find<Button>("Button_Tienda");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);

            var shop = Object.FindFirstObjectByType<ShopScreen>();
            Assert.IsNotNull(shop, "Debe existir la tienda");
            Assert.AreEqual(WordRunner.Characters.ShopState.Equipped, shop.States["blob"]);
            Assert.AreEqual(WordRunner.Characters.ShopState.NeedLevel, shop.States["cat"], "Nivel 2 < nivel 3 del gatito");
            Assert.AreEqual(WordRunner.Characters.ShopState.CanBuy, shop.States["frog"]);
            UiTestSupport.Find<Button>("Character_cat").onClick.Invoke();
            yield return null;
            StringAssert.Contains("nivel", shop.LastMessage);
            Assert.AreEqual(500, ProgressStore.Current.LoadPlayer().coins, "Sin nivel no se cobra nada");

            // Con nivel 3 ya se puede comprar.
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 3, xp = 0, coins = 500 });
            yield return OpenMenu();
            opener = UiTestSupport.Find<Button>("Button_Tienda");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);
            shop = Object.FindFirstObjectByType<ShopScreen>();
            Assert.AreEqual(WordRunner.Characters.ShopState.CanBuy, shop.States["cat"]);
            UiTestSupport.Find<Button>("Character_cat").onClick.Invoke();
            yield return null;
            Assert.AreEqual(500 - cat.price, ProgressStore.Current.LoadPlayer().coins);
            Assert.AreEqual(WordRunner.Characters.ShopState.Equipped, shop.States["cat"]);
            Assert.AreEqual("cat", ProgressStore.Current.LoadCharacters().selected);

            // En la partida, el jugador se ve como el gatito.
            yield return UiTestSupport.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.7f);
            UiTestSupport.Submit(UiTestSupport.Find<Button>("Button_Jugar").gameObject);
            float timeout = 8f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneFlow.GameplayScene, SceneManager.GetActiveScene().name, "Jugar debía abrir la partida");
            yield return new WaitForSecondsRealtime(0.5f);
            var skin = Object.FindFirstObjectByType<WordRunner.Characters.CharacterSkin>();
            Assert.IsNotNull(skin, "El jugador debe tener CharacterSkin");
            Assert.AreEqual("cat", skin.CurrentId);
            var sprite = skin.GetComponent<SpriteRenderer>().sprite;
            CollectionAssert.Contains(cat.frames, sprite, "El jugador debe dibujarse con los fotogramas del gatito");
        }

        [UnityTest]
        public IEnumerator Partidas_NewGameInSlot2_StartsFromZero_SlotsAreIndependent_AndCanBeDeleted()
        {
            yield return OpenMenu();
            var opener = UiTestSupport.Find<Button>("Button_Partidas");
            EventSystem.current.SetSelectedGameObject(opener.gameObject);
            UiTestSupport.Submit(opener.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);
            var view = Object.FindFirstObjectByType<SaveSlotsScreen>();
            Assert.IsNotNull(view, "Debe existir la pantalla Partidas");
            for (int i = 1; i <= 3; i++) Assert.IsNotNull(UiTestSupport.Find<Button>($"Slot_{i}"), $"Falta la Partida {i}");

            // Partida 2 vacía -> nueva partida desde cero.
            UiTestSupport.Find<Button>("Slot_2").onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, SaveSlots.ActiveSlot);
            Assert.IsTrue(SaveSlots.Exists(2));
            var p2 = ProgressStore.Current.LoadPlayer();
            Assert.AreEqual(1, p2.level, "Nueva partida: nivel 1");
            Assert.AreEqual(0, p2.coins, "Nueva partida: 0 monedas");
            Assert.AreEqual(0, WordRunner.Learning.LearningProfile.Current.CurrentTier, "Nueva partida: A1 · Inicial");
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 5, xp = 0, coins = 300 });

            // Partida 1 -> otra partida distinta; la 2 conserva lo suyo.
            UiTestSupport.Find<Button>("Slot_1").onClick.Invoke();
            yield return null;
            Assert.AreEqual(1, SaveSlots.ActiveSlot);
            Assert.AreEqual(1, ProgressStore.Current.LoadPlayer().level);
            Assert.AreEqual(300, SaveSlots.Summary(2).coins, "Cada partida es independiente");
            Assert.AreEqual(5, SaveSlots.Summary(2).level);

            // Volver a cargar la 2.
            UiTestSupport.Find<Button>("Slot_2").onClick.Invoke();
            yield return null;
            Assert.AreEqual(300, ProgressStore.Current.LoadPlayer().coins, "Cargar la Partida 2 recupera su progreso");

            // Borrar la 2 pide confirmación (Cancelar no borra; Sí, borrar sí).
            UiTestSupport.Find<Button>("Delete_2").onClick.Invoke();
            yield return null;
            Assert.IsTrue(view.ConfirmVisible, "Debe pedir confirmación");
            Assert.AreEqual("Button_Cancelar", UiTestSupport.Selected, "Por seguridad, el foco empieza en Cancelar");
            view.CancelDelete();
            Assert.IsTrue(SaveSlots.Exists(2));
            UiTestSupport.Find<Button>("Delete_2").onClick.Invoke();
            yield return null;
            view.ConfirmDelete();
            yield return null;
            Assert.IsFalse(SaveSlots.Exists(2), "La partida borrada desaparece");
            Assert.AreEqual(1, ProgressStore.Current.LoadPlayer().level, "La partida activa borrada queda vacía");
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

            if (voiceBinder.UsesMixer)
            {
                // RF13: con Audio Mixer cada fuente va a su grupo y el volumen lo aplica el mixer en dB.
                Assert.AreEqual("Voice", voice.outputAudioMixerGroup.name);
                Assert.AreEqual("Music", music.outputAudioMixerGroup.name);
                Assert.AreEqual(1f, voice.volume, 0.001f, "El volumen del AudioSource no se toca");
                Assert.IsTrue(AudioMixerRouter.Mixer.GetFloat(AudioMixerRouter.VoiceParam, out float voiceDb));
                Assert.AreEqual(AudioMixerRouter.LinearToDb(0.25f), voiceDb, 0.05f);
                Assert.IsTrue(AudioMixerRouter.Mixer.GetFloat(AudioMixerRouter.MusicParam, out float musicDb));
                Assert.AreEqual(-6.02f, musicDb, 0.05f, "0.5 = -6 dB");
                Object.Destroy(go); Object.Destroy(musicGo);
                yield break;
            }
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
