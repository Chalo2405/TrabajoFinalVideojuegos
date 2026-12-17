// ============================================================================
// Prueba de humo PlayMode: carga Gameplay sobre el mapa del bosque (Level_02, forzado) y juega
// una partida generada completa (nivel de inglés A1 · Inicial, perfil nuevo) moviendo
// al jugador hasta cada palabra, enviando las oraciones, cruzando la puerta y
// verificando el LevelResult. También prueba error y daño.
// Requiere haber ejecutado WordRunner > Construir todo (escena en Build Settings).
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WordRunner.Core;
using WordRunner.Learning;
using WordRunner.Levels;
using WordRunner.Player;
using WordRunner.Words;

namespace WordRunner.Tests
{
    public class GameplaySmokeTests
    {
        private readonly List<SentenceAnalysisResult> _results = new();
        private LevelResult _levelResult;
        private int _damageEvents;
        private string _saveDir;

        private void OnAnalyzed(SentenceAnalysisResult r) => _results.Add(r);
        private void OnLevelCompleted(LevelResult r) => _levelResult = r;
        private void OnDamaged() => _damageEvents++;

        [UnitySetUp]
        public IEnumerator LoadGameplay()
        {
            _results.Clear(); _levelResult = null; _damageEvents = 0;
            // Guardado aislado en una carpeta temporal: las pruebas nunca tocan la partida real.
            _saveDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wr_smoke_" + System.Guid.NewGuid().ToString("N"));
            WordRunner.Progression.ProgressStore.Current = new WordRunner.Progression.JsonFileProgressStore(_saveDir, migrateLegacy: false);
            SceneFlow.ForcedMapIndex = 1;   // mapa del bosque (pinchos, suelo y puntos conocidos)
            SceneFlow.StageSeed = 12345;    // contenido aleatorio pero reproducible
            SceneManager.LoadScene(SceneFlow.GameplayScene);
            float timeout = 5f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(GameManager.Instance, "No se cargó GameManager");
            Assert.AreEqual(GameState.Playing, GameManager.Instance.State);
            GameEvents.SentenceAnalyzed += OnAnalyzed;
            GameEvents.LevelCompleted += OnLevelCompleted;
            GameEvents.PlayerDamaged += OnDamaged;
        }

        [TearDown]
        public void Unsubscribe()
        {
            GameEvents.SentenceAnalyzed -= OnAnalyzed;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GameEvents.PlayerDamaged -= OnDamaged;
            Time.timeScale = 1f;
            SceneFlow.ForcedMapIndex = -1;
            SceneFlow.StageSeed = 0;
            WordRunner.Progression.ProgressStore.Current = null;
            try { if (System.IO.Directory.Exists(_saveDir)) System.IO.Directory.Delete(_saveDir, true); } catch { }
        }

        private static PlayerController Player => Object.FindFirstObjectByType<PlayerController>();

        /// <summary>Lleva al jugador (sin física de control) hasta el pickup para que lo recoja por trigger.</summary>
        private static IEnumerator Touch(PlayerController player, Vector2 position)
        {
            // Primero a un punto neutro (como haría el jugador al caminar) para salir de cualquier trigger.
            player.TeleportTo(new Vector2(-50f, 50f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            player.TeleportTo(position + new Vector2(0f, -0.4f));
            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
        }

        private static WordPickup FindPickup(string wordId) =>
            Object.FindObjectsByType<WordPickup>(FindObjectsSortMode.None)
                  .FirstOrDefault(p => p.Entry != null && p.Entry.id == wordId && !p.IsCollected && p.gameObject.activeInHierarchy);

        private static IEnumerator WaitForPickups(int min)
        {
            float t = 3f;
            while (Object.FindObjectsByType<WordPickup>(FindObjectsSortMode.None).Count(p => !p.IsCollected) < min && t > 0f)
            {
                t -= Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.6f); // animación de aparición
        }

        [UnityTest]
        public IEnumerator Player_FallsAndStandsOnGround()
        {
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(Player.IsGrounded, "El jugador debería estar en el suelo");
            Assert.Greater(Player.transform.position.y, 2.5f, "El jugador atravesó el suelo");
        }

        private static IEnumerator WaitForTarget()
        {
            // Entre oraciones se espera el feedback y la voz (TTS) que lee la oración correcta.
            float t = 8f;
            while ((SentenceBuilder.Active == null || SentenceBuilder.Active.Target == null) && !GameManager.Instance.DoorOpen && t > 0f)
            {
                t -= Time.deltaTime;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator GeneratedStage_CanBeCompletedEndToEnd()
        {
            var gm = GameManager.Instance;
            var learning = LearningDirector.Instance;
            Assert.IsNotNull(learning, "La partida debe tener LearningDirector (dificultad dinámica)");
            Assert.AreEqual("level_02", gm.Level.id, "Mapa forzado");
            Assert.AreEqual(3, gm.Lives, "Cada nivel empieza con 3 vidas");
            Assert.AreEqual(0, learning.Tier, "Un perfil nuevo empieza en A1 · Inicial");
            Assert.AreEqual("tier_0", gm.StageId);
            int total = DifficultyConfig.Default.Get(0).sentencesPerStage;
            Assert.AreEqual(total, gm.SentencesTotal);

            var player = Player;
            player.enabled = false; // sin gravedad ni input: lo movemos a mano
            var used = new HashSet<string>();

            for (int s = 0; s < total; s++)
            {
                yield return WaitForTarget();
                var target = SentenceBuilder.Active.Target;
                Assert.IsNotNull(target, $"No hay oración objetivo #{s}");
                Assert.IsTrue(used.Add(target.id), $"La oración {target.id} se repitió en la misma partida");
                Assert.IsTrue(learning.CurrentTier.Allows(target), $"{target.id} no corresponde a {learning.CurrentTier.nameEs}");
                yield return WaitForPickups(target.wordIds.Length);

                // Palabras + los distractores del nivel de inglés actual.
                int inWorld = Object.FindObjectsByType<WordPickup>(FindObjectsSortMode.None).Count(p => !p.IsCollected);
                Assert.AreEqual(target.wordIds.Length + learning.CurrentTier.distractors, inWorld, $"Pickups de {target.id}");

                foreach (var id in target.wordIds)
                {
                    var pickup = FindPickup(id);
                    Assert.IsNotNull(pickup, $"Falta el pickup '{id}' de {target.id}");
                    int before = SentenceBuilder.Active.Words.Count;
                    yield return Touch(player, pickup.transform.position);
                    Assert.AreEqual(before + 1, SentenceBuilder.Active.Words.Count, $"No se recogió '{id}'");
                }

                var result = SentenceBuilder.Active.Submit();
                Assert.IsTrue(result.isCorrect, $"{target.id} debería ser correcta: " + string.Join("; ", result.errors.Select(e => e.hintEs)));
                yield return new WaitForSeconds(0.3f);
            }

            Assert.IsTrue(gm.DoorOpen, $"La puerta debería abrirse tras {total} oraciones");

            // RF8: varias oleadas sin instanciar una palabra por uso.
            var loader = Object.FindFirstObjectByType<LevelLoader>();
            Assert.LessOrEqual(loader.PickupsCreated, gm.Level.spawnPoints.Length + 8,
                "Las palabras deben reutilizarse desde la reserva, no crearse en cada oración");
            var door = Object.FindFirstObjectByType<ExitDoor>();
            Assert.IsTrue(door.IsOpen);
            yield return Touch(player, (Vector2)door.transform.position + new Vector2(0f, 1f));

            Assert.IsNotNull(_levelResult, "No se lanzó LevelCompleted");
            Assert.AreEqual(GameState.LevelComplete, gm.State);
            Assert.AreEqual(total, _levelResult.sentencesCorrect);
            Assert.AreEqual(0, _levelResult.mistakes);
            Assert.AreEqual(3, _levelResult.stars, "3 vidas = 3 estrellas");
            Assert.AreEqual(1, learning.Tier, "Completar el nivel sube a A1 · Básico");
            Assert.AreEqual("tier_0", _levelResult.levelId);
            Assert.AreEqual(total, _results.Count(r => r.isCorrect));

            // RF15: lo aprendido queda guardado en disco (versión 3).
            var reloaded = new WordRunner.Progression.JsonFileProgressStore(_saveDir, migrateLegacy: false).LoadLearning();
            Assert.AreEqual(1, reloaded.stats.stagesCompleted);
            Assert.AreEqual(total, reloaded.stats.sentencesCorrect);
            Assert.GreaterOrEqual(reloaded.seenSentences.Count, total);
            Assert.Contains("primer_paso", reloaded.achievements, "Logro de primer nivel");
        }

        [UnityTest]
        public IEnumerator WrongSentence_CountsMistake_AndReturnsWords()
        {
            var player = Player;
            player.enabled = false;
            var target = SentenceBuilder.Active.Target;
            yield return WaitForPickups(target.wordIds.Length);
            int worldBefore = Object.FindObjectsByType<WordPickup>(FindObjectsSortMode.None).Count(p => !p.IsCollected);

            // Recoge las dos últimas palabras (orden incorrecto) y envía.
            foreach (var id in target.wordIds.Reverse().Take(2))
                yield return Touch(player, FindPickup(id).transform.position);
            var r = SentenceBuilder.Active.Submit();
            Assert.IsFalse(r.isCorrect);
            Assert.AreEqual(1, GameManager.Instance.Mistakes);
            Assert.AreEqual(2, GameManager.Instance.Lives, "Un error quita una vida");
            Assert.AreEqual(1, LearningDirector.Instance.Difficulty.Assist, "RF6: tras perder una vida el juego ayuda un poco");
            yield return new WaitForSeconds(0.6f);

            int worldAfter = Object.FindObjectsByType<WordPickup>(FindObjectsSortMode.None).Count(p => !p.IsCollected && p.gameObject.activeInHierarchy);
            Assert.AreEqual(worldBefore, worldAfter, "Las palabras deberían volver al mundo tras fallar");
        }

        /// <summary>Envía la oración objetivo incompleta (solo su última palabra): siempre es un error.</summary>
        private static void SubmitWrong()
        {
            var target = SentenceBuilder.Active.Target;
            GameEvents.RaiseWordCollected(WordCatalog.Default.GetWord(target.wordIds[target.wordIds.Length - 1]));
            var r = SentenceBuilder.Active.Submit();
            Assert.IsNotNull(r);
            Assert.IsFalse(r.isCorrect);
        }

        [UnityTest]
        public IEnumerator ThreeMistakes_LoseTheLevel_AndTheFirstLevelIsRetried()
        {
            LevelResult failed = null;
            void OnFailed(LevelResult r) => failed = r;
            GameEvents.LevelFailed += OnFailed;
            try
            {
                Player.enabled = false;
                for (int i = 0; i < 3; i++)
                {
                    SubmitWrong();
                    yield return new WaitForSeconds(0.3f);
                }
                Assert.IsNotNull(failed, "Sin vidas debe lanzarse LevelFailed");
                Assert.AreEqual(GameState.LevelFailed, GameManager.Instance.State);
                Assert.AreEqual(0, GameManager.Instance.Lives);
                Assert.AreEqual(0, LearningDirector.Instance.Tier, "En A1 · Inicial se reintenta el mismo nivel");
                yield return new WaitForSecondsRealtime(1.4f);
                var screen = Object.FindFirstObjectByType<WordRunner.UI.LevelFailedScreen>();
                Assert.IsNotNull(screen);
                Assert.IsTrue(screen.Visible, "Debe verse la pantalla ¡Sin vidas!");
                StringAssert.Contains("A1 · Inicial", screen.TierLine);
                Assert.IsNull(_levelResult, "Un nivel perdido no se completa");
            }
            finally { GameEvents.LevelFailed -= OnFailed; }
        }

        [UnityTest]
        public IEnumerator LosingTheSecondLevel_ReturnsToTheFirst_AndTheNextAttemptHelps()
        {
            // El jugador está en A1 · Básico (nivel 2).
            var profile = LearningProfile.Current;
            profile.Difficulty.JumpToTier(1);
            profile.Save();
            SceneManager.LoadScene(SceneFlow.GameplayScene);
            yield return null;
            float timeout = 5f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || LearningDirector.Instance == null) && timeout > 0f)
            { timeout -= Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(1, LearningDirector.Instance.Tier);
            Assert.AreEqual("tier_1", GameManager.Instance.StageId);
            Player.enabled = false;

            for (int i = 0; i < 3; i++) { SubmitWrong(); yield return new WaitForSeconds(0.3f); }
            Assert.AreEqual(GameState.LevelFailed, GameManager.Instance.State);
            Assert.AreEqual(0, LearningDirector.Instance.Tier, "Perder en el nivel 2 devuelve al nivel 1");
            var saved = new WordRunner.Progression.JsonFileProgressStore(_saveDir, migrateLegacy: false).LoadLearning();
            Assert.AreEqual(0, saved.currentTier, "El cambio queda guardado");
            Assert.AreEqual(1, saved.consecutiveFails);

            // El siguiente intento empieza con ayuda (RF6).
            var next = new DifficultyDirector(DifficultyConfig.Default, saved.currentTier, null, saved.consecutiveFails);
            next.BeginStage();
            Assert.Greater(next.Assist, 0);
            Assert.Less(next.CurrentTier.distractors + 0.01f, DifficultyConfig.Default.Get(0).distractors + 1f);
        }

        [UnityTest]
        public IEnumerator Checkpoint_TheLastOneTouchedCounts_EvenWhenGoingBack()
        {
            var flags = Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).ToArray();
            Assert.GreaterOrEqual(flags.Length, 2);
            var health = Player.GetComponent<PlayerHealth>();
            foreach (int i in new[] { 0, 1, 0 }) // primera, segunda y de vuelta a la primera
            {
                yield return Touch(Player, (Vector2)flags[i].transform.position + Vector2.up * 0.6f);
                Assert.AreEqual(flags[i].transform.position.x, health.RespawnPoint.x, 0.01f, "Se reaparece en la última bandera tocada");
            }
        }

        [UnityTest]
        public IEnumerator DiscardLast_ReturnsWordToWorld()
        {
            var player = Player;
            player.enabled = false;
            var target = SentenceBuilder.Active.Target;
            yield return WaitForPickups(target.wordIds.Length);
            var pickup = FindPickup(target.wordIds[0]);
            yield return Touch(player, pickup.transform.position);
            Assert.AreEqual(1, SentenceBuilder.Active.Words.Count);
            Assert.IsTrue(pickup.IsCollected, "El pickup debería estar recogido");

            player.TeleportTo(new Vector2(2.5f, 3.05f)); // lejos de la palabra
            yield return new WaitForFixedUpdate();
            SentenceBuilder.Active.DiscardLast();
            yield return null;
            Assert.AreEqual(0, SentenceBuilder.Active.Words.Count);
            Assert.IsTrue(pickup.gameObject.activeSelf && !pickup.IsCollected, "El pickup debería reaparecer");
        }

        [UnityTest]
        public IEnumerator Spikes_DamageAndRespawnAtCheckpoint()
        {
            var player = Player;
            yield return new WaitForSeconds(0.5f);
            var spikes = Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None).First(h => h.name.StartsWith("Spikes"));
            player.TeleportTo((Vector2)spikes.transform.position + new Vector2(0f, -0.3f));
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(1, _damageEvents, "Debería recibir un golpe");
            var health = player.GetComponent<PlayerHealth>();
            Assert.Less(Vector2.Distance(player.transform.position, health.RespawnPoint), 1.5f, "Debería volver al punto de reaparición");
        }

        [UnityTest]
        public IEnumerator Pause_StopsTimeAndRaisesEvent()
        {
            bool? paused = null;
            void OnPause(bool p) => paused = p;
            GameEvents.PauseToggled += OnPause;
            GameManager.Instance.SetPaused(true);
            Assert.AreEqual(true, paused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(GameState.Paused, GameManager.Instance.State);
            GameManager.Instance.SetPaused(false);
            Assert.AreEqual(false, paused);
            Assert.AreEqual(1f, Time.timeScale);
            GameEvents.PauseToggled -= OnPause;
            yield return null;
        }
    }
}
