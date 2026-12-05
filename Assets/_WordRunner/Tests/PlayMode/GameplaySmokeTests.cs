// ============================================================================
// Prueba de humo PlayMode: carga Gameplay (Level_01) y juega el nivel completo
// moviendo al jugador hasta cada palabra, enviando las oraciones, cruzando la
// puerta y verificando el LevelResult. También prueba error y daño.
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

        [UnityTest]
        public IEnumerator Level01_CanBeCompletedEndToEnd()
        {
            var gm = GameManager.Instance;
            Assert.AreEqual("level_01", gm.Level.id);
            Assert.AreEqual(3, gm.SentencesTotal);

            var player = Player;
            player.enabled = false; // sin gravedad ni input: lo movemos a mano

            for (int s = 0; s < 3; s++)
            {
                var target = SentenceBuilder.Active.Target;
                Assert.IsNotNull(target, $"No hay oración objetivo #{s}");
                yield return WaitForPickups(target.wordIds.Length);

                // Palabras + 2 distractores en el mundo.
                int inWorld = Object.FindObjectsByType<WordPickup>(FindObjectsSortMode.None).Count(p => !p.IsCollected);
                Assert.AreEqual(target.wordIds.Length + 2, inWorld, $"Pickups de {target.id}");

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
                yield return new WaitForSeconds(1.5f);
            }

            Assert.IsTrue(gm.DoorOpen, "La puerta debería abrirse tras 3 oraciones");

            // RF8: 3 oleadas (6 + 5 + 8 palabras = 19 usos) sin instanciar una palabra por uso.
            var loader = Object.FindFirstObjectByType<LevelLoader>();
            Assert.LessOrEqual(loader.PickupsCreated, gm.Level.spawnPoints.Length + 8,
                "Las palabras deben reutilizarse desde la reserva, no crearse en cada oración");
            var door = Object.FindFirstObjectByType<ExitDoor>();
            Assert.IsTrue(door.IsOpen);
            yield return Touch(player, (Vector2)door.transform.position + new Vector2(0f, 1f));

            Assert.IsNotNull(_levelResult, "No se lanzó LevelCompleted");
            Assert.AreEqual(GameState.LevelComplete, gm.State);
            Assert.AreEqual(3, _levelResult.sentencesCorrect);
            Assert.AreEqual(0, _levelResult.mistakes);
            Assert.AreEqual(3, _levelResult.stars);
            Assert.AreEqual(3, _results.Count(r => r.isCorrect));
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
            yield return new WaitForSeconds(0.6f);

            int worldAfter = Object.FindObjectsByType<WordPickup>(FindObjectsSortMode.None).Count(p => !p.IsCollected && p.gameObject.activeInHierarchy);
            Assert.AreEqual(worldBefore, worldAfter, "Las palabras deberían volver al mundo tras fallar");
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
