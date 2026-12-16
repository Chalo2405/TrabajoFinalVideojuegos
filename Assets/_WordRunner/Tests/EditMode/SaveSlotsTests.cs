// ============================================================================
// RF15 - Tres partidas: cada una es un archivo versionado, atómico y con respaldo,
// independiente de las demás. Carpeta temporal y claves propias (nunca las reales).
// ============================================================================
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Learning;
using WordRunner.Progression;

namespace WordRunner.Tests
{
    public class SaveSlotsTests
    {
        private string _dir, _prefix;

        [SetUp]
        public void Setup()
        {
            _dir = Path.Combine(Path.GetTempPath(), "wr_slots_test_" + System.Guid.NewGuid().ToString("N"));
            _prefix = "wr.test.slots." + System.Guid.NewGuid().ToString("N") + ".";
            SaveSlots.DirectoryOverride = _dir;
            OptionsStore.KeyPrefix = _prefix;
        }

        [TearDown]
        public void Teardown()
        {
            PlayerPrefs.DeleteKey(_prefix + "wr.saveSlot");
            OptionsStore.KeyPrefix = "";
            SaveSlots.DirectoryOverride = null;
            ProgressStore.Current = null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void Slot1_IsTheOriginalSaveFile_AndSlots2And3AreNewFiles()
        {
            Assert.AreEqual(3, SaveSlots.SlotCount);
            Assert.AreEqual(JsonFileProgressStore.FileName, SaveSlots.FileNameFor(1), "La Partida 1 es el archivo de siempre");
            Assert.AreNotEqual(SaveSlots.FileNameFor(1), SaveSlots.FileNameFor(2));
            Assert.AreNotEqual(SaveSlots.FileNameFor(2), SaveSlots.FileNameFor(3));
            Assert.AreEqual(1, SaveSlots.ActiveSlot, "Por defecto se juega la Partida 1");
        }

        [Test]
        public void NewGame_StartsFromZero_AndBecomesTheActiveSlot()
        {
            SaveSlots.NewGame(3);
            Assert.AreEqual(3, SaveSlots.ActiveSlot);
            Assert.IsTrue(SaveSlots.Exists(3));
            var p = ProgressStore.Current.LoadPlayer();
            Assert.AreEqual(1, p.level);
            Assert.AreEqual(0, p.xp);
            Assert.AreEqual(0, p.coins);
            Assert.AreEqual(0, LearningProfile.Current.CurrentTier, "A1 · Inicial");
            Assert.AreEqual(WordRunner.Characters.CharacterCatalog.DefaultId, ProgressStore.Current.LoadCharacters().selected);
            Assert.IsEmpty(LearningProfile.Current.Data.achievements);
        }

        [Test]
        public void Slots_AreIndependent_AndTheActiveOneIsRemembered()
        {
            SaveSlots.NewGame(1);
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 4, xp = 10, coins = 120 });
            var learning = LearningProfile.Current;
            learning.Difficulty.JumpToTier(3);
            learning.Save();

            SaveSlots.NewGame(2);
            Assert.AreEqual(1, ProgressStore.Current.LoadPlayer().level, "La Partida 2 empieza de cero");
            Assert.AreEqual(0, LearningProfile.Current.CurrentTier, "El perfil de aprendizaje también cambia de partida");

            var s1 = SaveSlots.Summary(1);
            Assert.IsTrue(s1.exists);
            Assert.AreEqual(4, s1.level);
            Assert.AreEqual(120, s1.coins);
            Assert.AreEqual(3, s1.tier);
            Assert.IsTrue(s1.savedAtUtc.HasValue);
            Assert.IsFalse(SaveSlots.Summary(3).exists, "La Partida 3 sigue vacía");

            SaveSlots.Load(1);
            Assert.AreEqual(120, ProgressStore.Current.LoadPlayer().coins);
            Assert.AreEqual(3, LearningProfile.Current.CurrentTier);
            ProgressStore.Current = null; // como al reiniciar el juego
            Assert.AreEqual(1, SaveSlots.ActiveSlot, "Se recuerda la partida en uso");
            Assert.AreEqual(120, ProgressStore.Current.LoadPlayer().coins, "Al volver a abrir el juego se carga la partida en uso");
        }

        [Test]
        public void Delete_RemovesOnlyThatSlot_WithItsBackup()
        {
            SaveSlots.NewGame(1);
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 2, xp = 0, coins = 50 });
            SaveSlots.NewGame(2);
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 3, xp = 0, coins = 70 }); // crea también el .bak
            Assert.IsTrue(File.Exists(SaveSlots.PathFor(2) + ".bak"));

            SaveSlots.Delete(2);
            Assert.IsFalse(SaveSlots.Exists(2));
            Assert.IsFalse(File.Exists(SaveSlots.PathFor(2) + ".bak"), "También se borra el respaldo");
            Assert.AreEqual(1, ProgressStore.Current.LoadPlayer().level, "La partida activa borrada queda vacía");
            Assert.AreEqual(50, SaveSlots.Summary(1).coins, "Las otras partidas no se tocan");
        }

        [Test]
        public void EachSlot_KeepsRf15Robustness_CorruptedFileRecoversFromBackup()
        {
            SaveSlots.NewGame(2);
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 2, xp = 0, coins = 40 });
            ProgressStore.Current.SavePlayer(new PlayerSnapshot { level = 2, xp = 0, coins = 90 });
            File.WriteAllText(SaveSlots.PathFor(2), "{ \"version\": 4, \"checksum\": \"x\", \"da"); // cierre a medias
            var reloaded = SaveSlots.CreateStore(2);
            Assert.AreEqual("respaldo", reloaded.LoadedFrom);
            Assert.AreEqual(40, reloaded.LoadPlayer().coins, "Se recupera la versión anterior de esa partida");
            StringAssert.Contains($"\"version\": {JsonFileProgressStore.CurrentVersion}", File.ReadAllText(SaveSlots.PathFor(2) + ".bak"));
        }
    }
}
