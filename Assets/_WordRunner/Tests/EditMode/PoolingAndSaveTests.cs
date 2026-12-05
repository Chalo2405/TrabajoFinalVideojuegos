// ============================================================================
// Pruebas de RF8 (object pooling) y RF15 (guardado versionado y robusto).
// ============================================================================
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Progression;

namespace WordRunner.Tests
{
    public class PoolingAndSaveTests
    {
        // =====================================================================
        // RF8 - Object pooling
        // =====================================================================
        private readonly List<Object> _toDestroy = new();
        private string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "wr_save_test_" + System.Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _toDestroy) if (o != null) Object.DestroyImmediate(o);
            _toDestroy.Clear();
            foreach (var root in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (root != null && root.parent == null && root.name.StartsWith("[Pool] PoolTestPrefab")) Object.DestroyImmediate(root.gameObject);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private ComponentPool<SpriteRenderer> NewPool(int prewarm)
        {
            var prefab = new GameObject("PoolTestPrefab").AddComponent<SpriteRenderer>();
            _toDestroy.Add(prefab.gameObject);
            return new ComponentPool<SpriteRenderer>(prefab, prewarm);
        }

        [Test]
        public void Pool_Prewarm_CreatesInactiveObjects()
        {
            var pool = NewPool(5);
            Assert.AreEqual(5, pool.CountAll);
            Assert.AreEqual(5, pool.CountInactive);
            Assert.AreEqual(0, pool.CountActive);
        }

        [Test]
        public void Pool_ReleasedObject_IsReused()
        {
            var pool = NewPool(0);
            var a = pool.Get(Vector3.zero);
            Assert.IsTrue(a.gameObject.activeInHierarchy);
            pool.Release(a);
            Assert.IsFalse(a.gameObject.activeInHierarchy, "Al devolverlo queda inactivo");
            var b = pool.Get(new Vector3(3, 4, 0));
            Assert.AreSame(a, b, "Debe reutilizar la misma instancia");
            Assert.AreEqual(new Vector3(3, 4, 0), b.transform.position);
            Assert.AreEqual(1, pool.CountAll);
        }

        [Test]
        public void Pool_ManyCycles_DoNotCreateNewObjects()
        {
            // 1000 ciclos con 20 objetos activos a la vez: nunca se crean más de 20.
            var pool = NewPool(20);
            var active = new List<SpriteRenderer>();
            for (int cycle = 0; cycle < 50; cycle++)
            {
                for (int i = 0; i < 20; i++) active.Add(pool.Get(Vector3.zero));
                foreach (var item in active) pool.Release(item);
                active.Clear();
            }
            Assert.AreEqual(20, pool.CountAll);
        }

        [Test]
        public void Pool_DoubleRelease_IsIgnored()
        {
            var pool = NewPool(0);
            var a = pool.Get(Vector3.zero);
            pool.Release(a);
            pool.Release(a);
            Assert.AreEqual(1, pool.CountInactive);
            Assert.AreNotSame(pool.Get(Vector3.zero), pool.Get(Vector3.zero), "No debe entregar el mismo objeto dos veces");
        }

        // =====================================================================
        // RF15 - Guardado versionado y robusto
        // =====================================================================
        [Test]
        public void Save_RoundTrip_PersistsPlayerAndStars()
        {
            var store = new JsonFileProgressStore(_dir, migrateLegacy: false);
            store.SavePlayer(new PlayerSnapshot { level = 3, xp = 40, coins = 120 });
            store.SaveStars("level_01", 2);
            store.SaveStars("level_01", 1); // peor resultado: no debe sobrescribir

            var reloaded = new JsonFileProgressStore(_dir, migrateLegacy: false);
            Assert.AreEqual("principal", reloaded.LoadedFrom);
            var p = reloaded.LoadPlayer();
            Assert.AreEqual(3, p.level);
            Assert.AreEqual(40, p.xp);
            Assert.AreEqual(120, p.coins);
            Assert.AreEqual(2, reloaded.GetStars("level_01"));
        }

        [Test]
        public void Save_FileHasVersionAndChecksum()
        {
            var store = new JsonFileProgressStore(_dir, migrateLegacy: false);
            store.SavePlayer(new PlayerSnapshot { level = 1, xp = 5, coins = 0 });
            string json = File.ReadAllText(store.SavePath);
            StringAssert.Contains($"\"version\": {JsonFileProgressStore.CurrentVersion}", json);
            StringAssert.Contains("\"checksum\"", json);
            Assert.IsFalse(File.Exists(store.SavePath + ".tmp"), "No debe quedar el temporal tras guardar");
        }

        [Test]
        public void Save_CorruptedMainFile_RecoversFromBackup()
        {
            var store = new JsonFileProgressStore(_dir, migrateLegacy: false);
            store.SavePlayer(new PlayerSnapshot { level = 2, xp = 10, coins = 50 }); // crea el principal
            store.SavePlayer(new PlayerSnapshot { level = 2, xp = 20, coins = 60 }); // el anterior pasa a .bak

            // Simula un cierre inesperado que dejó el principal a medias.
            File.WriteAllText(store.SavePath, "{ \"version\": 2, \"checksum\": \"abc\", \"da");

            var reloaded = new JsonFileProgressStore(_dir, migrateLegacy: false);
            Assert.AreEqual("respaldo", reloaded.LoadedFrom);
            Assert.AreEqual(50, reloaded.LoadPlayer().coins, "Se recupera la versión anterior (respaldo)");
        }

        [Test]
        public void Save_TamperedData_FailsChecksum()
        {
            var store = new JsonFileProgressStore(_dir, migrateLegacy: false);
            store.SavePlayer(new PlayerSnapshot { level = 1, xp = 0, coins = 10 });
            string json = File.ReadAllText(store.SavePath).Replace("\\\"coins\\\":10", "\\\"coins\\\":99999");
            File.WriteAllText(store.SavePath, json);
            if (File.Exists(store.BackupPath)) File.Delete(store.BackupPath);

            var reloaded = new JsonFileProgressStore(_dir, migrateLegacy: false);
            Assert.AreNotEqual(99999, reloaded.LoadPlayer().coins, "Un archivo modificado a mano no pasa el checksum");
        }

        [Test]
        public void Save_GarbageEverywhere_StartsFreshWithoutException()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, JsonFileProgressStore.FileName), "no es json");
            File.WriteAllText(Path.Combine(_dir, JsonFileProgressStore.FileName + ".bak"), "");
            JsonFileProgressStore store = null;
            Assert.DoesNotThrow(() => store = new JsonFileProgressStore(_dir, migrateLegacy: false));
            Assert.AreEqual(1, store.LoadPlayer().level);
        }

        [Test]
        public void Save_OldVersion_IsMigrated()
        {
            var v1 = new JsonFileProgressStore.SaveData { version = 1, level = 4, coins = 7, achievements = null, mastery = null };
            JsonFileProgressStore.Migrate(v1);
            Assert.AreEqual(JsonFileProgressStore.CurrentVersion, v1.version);
            Assert.IsNotNull(v1.achievements);
            Assert.IsNotNull(v1.mastery);
            Assert.AreEqual(4, v1.level, "La migración conserva los datos");
        }
    }
}
