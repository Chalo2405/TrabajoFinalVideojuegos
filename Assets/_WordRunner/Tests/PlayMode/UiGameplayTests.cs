// ============================================================================
// Pruebas de interfaz dentro de Gameplay y en las escenas aisladas (RF7, RF9, RF14):
// integración de componentes, menú de pausa, HUD y feedback, progresión y pantalla de resultados.
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
    public class UiGameplayTests
    {
        private const string FeedbackScene = "Assets/_WordRunner/Scenes/UI_Feedback_Test.unity";
        private const string ProgressionScene = "Assets/_WordRunner/Scenes/Progression_Test.unity";

        [SetUp]
        public void Setup()
        {
            UiTestSupport.BeginIsolatedProfile();
            SceneFlow.NotifyLevelStarted(-1); // cada prueba empieza en el nivel por defecto (no arrastra el anterior)
        }
        [TearDown] public void Teardown() => UiTestSupport.EndIsolatedProfile("level_01", "level_02", "debug_level", "tier_0", "tier_1", "tier_2");

        private static IEnumerator OpenGameplay()
        {
            SceneManager.LoadScene(SceneFlow.GameplayScene);
            float timeout = 6f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(GameManager.Instance);
            yield return new WaitForSecondsRealtime(0.8f);
        }

        // =====================================================================
        // Integración en Gameplay
        // =====================================================================
        [UnityTest]
        public IEnumerator Gameplay_HasTheNewComponents_AndKeepsTheCore()
        {
            yield return OpenGameplay();
            Assert.IsNull(Object.FindFirstObjectByType<DebugHUD>(), "El DebugHUD original debe estar retirado");
            foreach (var type in new[] { typeof(SentenceHUD), typeof(FeedbackManager), typeof(ProgressionManager), typeof(XPHud),
                                         typeof(LevelUpBanner), typeof(LevelCompleteScreen), typeof(PauseMenu),
                                         typeof(GameManager), typeof(LevelLoader), typeof(SentenceBuilder) })
                Assert.AreEqual(1, Object.FindObjectsByType(type, FindObjectsSortMode.None).Length, type.Name);
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, "Debe haber un único EventSystem");
            Assert.IsNotNull(Object.FindFirstObjectByType<WordRunner.Player.PlayerController>());
            Assert.IsNotNull(GameManager.Instance.Level, "Debe cargarse el nivel");

            // El feedback ya suena: GameplayAudio no debe repetir el sonido de acierto/error.
            var audio = Object.FindFirstObjectByType<GameplayAudio>();
            var so = new SerializedObjectLite(audio);
            Assert.IsNull(so.Get("correctClip"));
            Assert.IsNull(so.Get("wrongClip"));
        }

        [UnityTest]
        public IEnumerator Hud_ShowsTheTargetHint_AndOneChipPerCollectedWord()
        {
            yield return OpenGameplay();
            var target = SentenceBuilder.Active.Target;
            var hud = SentenceHUD.Instance;
            var texts = hud.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text).ToList();
            CollectionAssert.Contains(texts, target.translationEs);
            CollectionAssert.Contains(texts, $"{target.wordIds.Length} casillas");

            var words = WordCatalog.Default.ResolveWords(target.wordIds.Take(2));
            foreach (var w in words) GameEvents.RaiseWordCollected(w);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(2, hud.LiveChips.Count);
            Assert.AreEqual(WordRunnerPalette.ForPos(words[0].pos), hud.LiveChips[0].transform.Find("Body/Bg").GetComponent<Image>().color);

            GameEvents.RaiseWordDiscarded(words[1]);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(1, hud.LiveChips.Count);
        }

        // =====================================================================
        // Menú de pausa
        // =====================================================================
        [UnityTest]
        public IEnumerator Pause_OpensAndClosesWithThePauseAction_PublishesTheEvent_AndBlocksThePlayer()
        {
            yield return OpenGameplay();
            var events = new List<bool>();
            void Handler(bool p) => events.Add(p);
            GameEvents.PauseToggled += Handler;
            try
            {
                yield return UiTestSupport.Press(Key.Escape);
                yield return new WaitForSecondsRealtime(0.5f);
                CollectionAssert.AreEqual(new[] { true }, events, "Esc debía pausar y publicar PauseToggled(true)");
                Assert.AreEqual(0f, Time.timeScale);
                Assert.AreEqual(GameState.Paused, GameManager.Instance.State);
                Assert.IsFalse(InputHub.Asset.FindActionMap("Player").enabled, "Mientras se pausa, el juego no debe recibir entradas");
                Assert.AreEqual("Button_Continuar", UiTestSupport.Selected, "firstSelected del menú de pausa");

                // Con el menú abierto, las teclas del juego no actúan: E (enviar oración) no analiza nada y
                // K (saltar) no mueve al jugador. (Enter/Espacio sí confirman el botón seleccionado: es la UI.)
                int analyzed = 0; void OnAnalyzed(SentenceAnalysisResult r) => analyzed++;
                GameEvents.SentenceAnalyzed += OnAnalyzed;
                var jumps = 0; void OnJumped() => jumps++;
                var player = Object.FindFirstObjectByType<WordRunner.Player.PlayerController>();
                player.Jumped += OnJumped;
                yield return UiTestSupport.Press(Key.E);
                yield return UiTestSupport.Press(Key.K);
                GameEvents.SentenceAnalyzed -= OnAnalyzed;
                player.Jumped -= OnJumped;
                Assert.AreEqual(0, analyzed);
                Assert.AreEqual(0, jumps);
                Assert.AreEqual("Button_Continuar", UiTestSupport.Selected, "El foco sigue en el menú");
                Assert.AreEqual(GameState.Paused, GameManager.Instance.State);

                // Esc otra vez (Cancelar) continúa.
                yield return UiTestSupport.Press(Key.Escape);
                yield return new WaitForSecondsRealtime(0.6f);
                CollectionAssert.AreEqual(new[] { true, false }, events);
                Assert.AreEqual(1f, Time.timeScale);
                Assert.AreEqual(GameState.Playing, GameManager.Instance.State);
                Assert.IsTrue(InputHub.Asset.FindActionMap("Player").enabled, "El juego debe recuperar sus entradas");
            }
            finally { GameEvents.PauseToggled -= Handler; }
        }

        [UnityTest]
        public IEnumerator Pause_Buttons_Continue_Options_Restart_AndExitToMenu()
        {
            yield return OpenGameplay();
            var gm = GameManager.Instance;

            // Abrir, Opciones (foco restaurado al volver) y Continuar.
            gm.SetPaused(true);
            yield return new WaitForSecondsRealtime(0.6f);
            var manager = Object.FindObjectsByType<MenuManager>(FindObjectsSortMode.None).First(m => m.GetComponent<PauseMenu>() != null);
            var options = UiTestSupport.Find<Button>("Button_Opciones");
            EventSystem.current.SetSelectedGameObject(options.gameObject);
            UiTestSupport.Submit(options.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.AreEqual(2, manager.Depth);
            Assert.AreEqual("Row_Música", UiTestSupport.Selected);
            yield return UiTestSupport.Press(Key.Escape); // Cancelar vuelve de Opciones, no continúa
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.AreEqual(GameState.Paused, gm.State);
            Assert.AreEqual("Button_Opciones", UiTestSupport.Selected, "El foco debe volver a Opciones");

            var resume = UiTestSupport.Find<Button>("Button_Continuar");
            EventSystem.current.SetSelectedGameObject(resume.gameObject);
            UiTestSupport.Submit(resume.gameObject);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.AreEqual(1f, Time.timeScale);

            // Reiniciar vuelve a cargar el nivel.
            gm.SetPaused(true);
            yield return new WaitForSecondsRealtime(0.6f);
            var restart = UiTestSupport.Find<Button>("Button_Reiniciar");
            UiTestSupport.Submit(restart.gameObject);
            yield return new WaitForSecondsRealtime(2.2f);
            Assert.AreEqual(SceneFlow.GameplayScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameState.Playing, GameManager.Instance.State);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(InputHub.Asset.FindActionMap("Player").enabled);

            // Salir al menú.
            GameManager.Instance.SetPaused(true);
            yield return new WaitForSecondsRealtime(0.6f);
            UiTestSupport.Submit(UiTestSupport.Find<Button>("Button_Salir al menú").gameObject);
            float timeout = 8f;
            while (SceneManager.GetActiveScene().name != SceneFlow.MainMenuScene && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneFlow.MainMenuScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
        }

        // =====================================================================
        // Escena UI_Feedback_Test (A): F1-F6 sin el núcleo jugable
        // =====================================================================
        [UnityTest]
        public IEnumerator FeedbackScene_RunsWithoutTheCore_AndEachKeyDoesItsJob()
        {
            yield return UiTestSupport.LoadByPath(FeedbackScene);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsNull(GameManager.Instance);
            Assert.IsNull(Object.FindFirstObjectByType<SentenceBuilder>());
            var hud = SentenceHUD.Instance;
            var message = Object.FindFirstObjectByType<FeedbackManager>().GetComponentsInChildren<TextMeshProUGUI>(true).First(t => t.name == "Text");
            var results = new List<SentenceAnalysisResult>();
            void OnAnalyzed(SentenceAnalysisResult r) => results.Add(r);
            GameEvents.SentenceAnalyzed += OnAnalyzed;

            // F1 recoge una palabra aleatoria; F2 la descarta.
            yield return UiTestSupport.Press(Key.F1);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(1, hud.LiveChips.Count, "F1");
            yield return UiTestSupport.Press(Key.F2);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(0, hud.LiveChips.Count, "F2");

            // F3: correcta -> brillo, confeti y «Great job!».
            yield return UiTestSupport.Press(Key.F3);
            yield return WaitForResult(results, 1);
            Assert.IsTrue(results[0].isCorrect);
            yield return new WaitForSecondsRealtime(0.5f);
            StringAssert.Contains("Great job!", message.text);
            Assert.IsTrue(hud.ResultChips.Count > 0 && hud.ResultChips.All(c => c.transform.Find("Glow").GetComponent<Image>().color.a > 0.2f), "Los chips deben brillar");
            Assert.IsTrue(Object.FindFirstObjectByType<UIConfetti>().GetComponentsInChildren<Image>().Any(i => i.gameObject.activeSelf), "Debe haber confeti");
            yield return new WaitForSecondsRealtime(2.5f);

            // F4: WrongOrder -> chip rojo y flecha.
            yield return UiTestSupport.Press(Key.F4);
            yield return WaitForResult(results, 2);
            Assert.AreEqual(SentenceErrorType.WrongOrder, results[1].errors[0].type);
            yield return new WaitForSecondsRealtime(1.2f);
            StringAssert.Contains(results[1].errors[0].hintEs, message.text);
            Assert.IsNotNull(hud.ChipRow.Find("Arrow"), "Debe haber una flecha");
            yield return WaitUntilMessageHides(message);

            // F5: MissingWord -> casilla fantasma.
            yield return UiTestSupport.Press(Key.F5);
            yield return WaitForResult(results, 3);
            Assert.AreEqual(SentenceErrorType.MissingWord, results[2].errors[0].type);
            yield return new WaitForSecondsRealtime(0.8f);
            var ghost = hud.ChipRow.Cast<Transform>().FirstOrDefault(t => t.name == "GhostChip");
            Assert.IsNotNull(ghost, "Debe aparecer la casilla fantasma");
            Assert.AreEqual(results[2].errors[0].position, ghost.GetSiblingIndex(), "En el hueco que falta");
            StringAssert.Contains(results[2].errors[0].hintEs, message.text);
            yield return WaitUntilMessageHides(message);

            // F6: ExtraWord -> chip tachado.
            yield return UiTestSupport.Press(Key.F6);
            yield return WaitForResult(results, 4);
            Assert.AreEqual(SentenceErrorType.ExtraWord, results[3].errors[0].type);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsTrue(hud.ResultChips.Any(c => c.transform.Find("Body/Strike").gameObject.activeSelf), "Un chip debe estar tachado");
            yield return WaitUntilMessageHides(message);
            GameEvents.SentenceAnalyzed -= OnAnalyzed;
        }

        private static IEnumerator WaitForResult(List<SentenceAnalysisResult> results, int count)
        {
            float timeout = 8f;
            while (results.Count < count && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.GreaterOrEqual(results.Count, count, "No llegó el resultado");
        }

        private static IEnumerator WaitUntilMessageHides(TextMeshProUGUI message)
        {
            // El mensaje se retira a los ~3 s.
            float start = Time.unscaledTime;
            while (message.gameObject.activeInHierarchy && Time.unscaledTime - start < 5f) yield return null;
            float shown = Time.unscaledTime - start;
            Assert.IsFalse(message.gameObject.activeInHierarchy, "El mensaje no desapareció");
            Assert.Less(shown, 4f);
        }

        // =====================================================================
        // Escena Progression_Test (B): F7-F9 y pantalla de resultados
        // =====================================================================
        [UnityTest]
        public IEnumerator ProgressionScene_F7F8F9_GrantExactlyWhatTheResultsScreenShows()
        {
            yield return UiTestSupport.LoadByPath(ProgressionScene);
            yield return new WaitForSecondsRealtime(0.5f);
            var config = ProgressionConfig.Instance;
            var manager = ProgressionManager.Instance;
            Assert.IsNotNull(manager);
            Assert.IsNull(GameManager.Instance);

            var leveled = new List<int>(); var xpEvents = 0; int coins = -1;
            GameEvents.PlayerLeveledUp += l => leveled.Add(l);
            GameEvents.XPChanged += (c, n, l) => xpEvents++;
            GameEvents.CoinsChanged += c => coins = c;
            long TotalXp() { long t = manager.XP.CurrentXp; for (int l = 1; l < manager.XP.Level; l++) t += config.XpToNext(l); return t; }
            long xp0 = TotalXp(); int coins0 = manager.Economy.Coins;

            // Una oración incorrecta no da recompensa.
            GameEvents.RaiseSentenceAnalyzed(new SentenceAnalysisResult { isCorrect = false, submitted = new List<WordEntry>() });
            Assert.AreEqual(xp0, TotalXp());
            Assert.AreEqual(coins0, manager.Economy.Coins);

            // F7 x3: oraciones correctas.
            for (int i = 0; i < 3; i++) yield return UiTestSupport.Press(Key.F7);
            Assert.AreEqual(xp0 + 3 * config.xpPerCorrectSentence, TotalXp());
            Assert.AreEqual(coins0 + 3 * config.coinsPerCorrectSentence, manager.Economy.Coins);

            // F9: +100 XP -> sube de nivel (con la curva por defecto 100 XP).
            long before = TotalXp();
            yield return UiTestSupport.Press(Key.F9);
            Assert.AreEqual(before + 100, TotalXp());
            Assert.GreaterOrEqual(leveled.Count, 1, "Debe publicarse PlayerLeveledUp");

            // F8: nivel completado con 3 estrellas.
            long beforeLevel = TotalXp(); int beforeCoins = manager.Economy.Coins;
            yield return UiTestSupport.Press(Key.F8);
            yield return new WaitForSecondsRealtime(6.5f);
            var screen = Object.FindFirstObjectByType<LevelCompleteScreen>();
            var texts = new Dictionary<string, string>();
            foreach (var t in screen.GetComponentsInChildren<TextMeshProUGUI>()) texts[t.transform.parent.name + "/" + t.name] = t.text;
            var result = new LevelResult { sentencesCorrect = 3, stars = 3 };
            var expected = RewardCalculator.ForLevelCompletion(config, result);
            Assert.AreEqual(beforeLevel + expected.Xp, TotalXp(), "XP del bonus de nivel");
            Assert.AreEqual(beforeCoins + expected.Coins, manager.Economy.Coins, "Monedas del bonus de nivel");
            Assert.AreEqual(3, ProgressStore.Current.GetStars("debug_level"));

            // Lo que muestra la pantalla = 3 oraciones + bonus (que es lo que se otorgó en total).
            var whole = RewardCalculator.ForWholeLevel(config, result);
            Assert.AreEqual($"+{whole.Xp}", texts["Reward_XP/Value"]);
            Assert.AreEqual($"+{whole.Coins}", texts["Reward_Monedas/Value"]);
            var stars = Enumerable.Range(0, 3).Select(i => screen.transform.Find($"Panel/Star{i}").GetComponent<Image>().color).ToList();
            Assert.IsTrue(stars.All(c => c == WordRunnerPalette.Warning), "3 estrellas encendidas");
            Assert.IsTrue(screen.GetComponent<CanvasGroup>().interactable);
            foreach (var name in new[] { "Button_Reintentar", "Button_Menú" })
                Assert.IsNotNull(UiTestSupport.Find<Button>(name), name);

            // Repetir el mismo resultado no vuelve a otorgar nada.
            long afterOnce = TotalXp();
            var duplicate = new LevelResult { levelId = "debug_level", sentencesCorrect = 3, sentencesTotal = 3, stars = 3 };
            GameEvents.RaiseLevelCompleted(duplicate);
            long afterTwice = TotalXp();
            GameEvents.RaiseLevelCompleted(duplicate);
            Assert.AreEqual(afterTwice, TotalXp(), "La misma finalización no se procesa dos veces");
            Assert.Greater(afterTwice, afterOnce);
            Assert.AreEqual(coins, manager.Economy.Coins);
        }

        // =====================================================================
        // Pantalla de nivel completado con el GameManager real
        // =====================================================================
        private static IEnumerator CompleteRealLevel()
        {
            yield return OpenGameplay();
            var gm = GameManager.Instance;
            typeof(GameManager).GetProperty("DoorOpen").SetValue(gm, true);
            gm.CompleteLevel();
            yield return new WaitForSecondsRealtime(6.5f);
            Assert.IsTrue(Object.FindFirstObjectByType<LevelCompleteScreen>().GetComponent<CanvasGroup>().interactable);
            Assert.IsFalse(InputHub.Asset.FindActionMap("Player").enabled, "Detrás de la pantalla de resultados el juego no debe recibir entradas");
        }

        [UnityTest]
        public IEnumerator LevelComplete_NextLevel_GeneratesANewStage_WithAnotherMapAndOtherSentences()
        {
            yield return CompleteRealLevel();
            var previous = GameManager.Instance;
            string previousMap = previous.Level.id;
            string previousSentence = previous.CurrentSentence?.id;
            StringAssert.Contains("Nivel de inglés", Object.FindFirstObjectByType<LevelCompleteScreen>().TierLine);
            Assert.AreEqual("Button_Siguiente nivel", UiTestSupport.Selected, "Con la dificultad dinámica siempre hay partida siguiente");
            UiTestSupport.Submit(UiTestSupport.Find<Button>("Button_Siguiente nivel").gameObject);
            yield return WaitForNewStage(previous);
            Assert.IsTrue(InputHub.Asset.FindActionMap("Player").enabled);
            Assert.AreEqual(LearningDirector.Instance.StageStartTier, SceneFlow.CurrentLevelIndex);
            Assert.AreNotEqual(previousMap, GameManager.Instance.Level.id, "El mapa no se repite dos partidas seguidas");
            Assert.AreNotEqual(previousSentence, GameManager.Instance.CurrentSentence.id, "Las oraciones vistas hace poco no se repiten");
        }

        [UnityTest]
        public IEnumerator LevelComplete_Retry_ReloadsTheSameLevel()
        {
            yield return CompleteRealLevel();
            var previous = GameManager.Instance;
            int startTier = SceneFlow.CurrentLevelIndex;
            UiTestSupport.Submit(UiTestSupport.Find<Button>("Button_Reintentar").gameObject);
            yield return WaitForNewStage(previous);
            Assert.IsTrue(InputHub.Asset.FindActionMap("Player").enabled);
            Assert.AreEqual(startTier, SceneFlow.CurrentLevelIndex, "Reintentar empieza en el mismo nivel de inglés");
            Assert.AreEqual(0, GameManager.Instance.SentenceIndex, "Debe empezar de cero");
        }

        [UnityTest]
        public IEnumerator LevelComplete_Menu_GoesBackToTheMainMenu()
        {
            yield return CompleteRealLevel();
            UiTestSupport.Submit(UiTestSupport.Find<Button>("Button_Menú").gameObject);
            float timeout = 8f;
            while (SceneManager.GetActiveScene().name != SceneFlow.MainMenuScene && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(SceneFlow.MainMenuScene, SceneManager.GetActiveScene().name);
        }

        private static IEnumerator WaitForNewStage(GameManager previous)
        {
            float timeout = 10f;
            while ((GameManager.Instance == null || GameManager.Instance == previous || GameManager.Instance.State != GameState.Playing
                    || GameManager.Instance.CurrentSentence == null) && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(GameManager.Instance);
            Assert.AreNotSame(previous, GameManager.Instance, "Debía cargarse una partida nueva");
            StringAssert.StartsWith("tier_", GameManager.Instance.StageId);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        [UnityTest]
        public IEnumerator GameManager_CompletesALevelOnlyOnce()
        {
            yield return OpenGameplay();
            int completed = 0;
            void Handler(LevelResult r) => completed++;
            GameEvents.LevelCompleted += Handler;
            var gm = GameManager.Instance;
            // La puerta aún está cerrada: no se completa.
            gm.CompleteLevel();
            Assert.AreEqual(0, completed);
            typeof(GameManager).GetProperty("DoorOpen").SetValue(gm, true);
            gm.CompleteLevel();
            gm.CompleteLevel();
            GameEvents.LevelCompleted -= Handler;
            Assert.AreEqual(1, completed);
        }
    }

    /// <summary>Lee un campo serializado privado por reflexión (para comprobar la configuración de la escena).</summary>
    internal sealed class SerializedObjectLite
    {
        private readonly object _target;
        public SerializedObjectLite(object target) { _target = target; }
        public Object Get(string field) =>
            (Object)_target.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_target);
    }
}
