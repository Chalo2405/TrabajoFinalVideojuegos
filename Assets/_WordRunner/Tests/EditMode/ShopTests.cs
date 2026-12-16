// ============================================================================
// Pruebas de la tienda: personajes que piden NIVEL (experiencia) y MONEDAS.
// Usan un guardado temporal (nunca el real).
// ============================================================================
using System.IO;
using System.Linq;
using NUnit.Framework;
using WordRunner.Characters;
using WordRunner.Progression;

namespace WordRunner.Tests
{
    public class ShopTests
    {
        private string _dir;
        private JsonFileProgressStore _store;

        [SetUp]
        public void Setup()
        {
            _dir = Path.Combine(Path.GetTempPath(), "wr_shop_" + System.Guid.NewGuid().ToString("N"));
            _store = new JsonFileProgressStore(_dir, migrateLegacy: false);
        }

        [TearDown]
        public void Teardown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static CharacterDefinition Cat => CharacterCatalog.Instance.Get("cat");

        [Test]
        public void Catalog_HasSixCharacters_IncludingTheOrangeKitten_WithAllFrames()
        {
            var catalog = CharacterCatalog.Instance;
            Assert.GreaterOrEqual(catalog.characters.Count, 6);
            Assert.IsNotNull(Cat, "Debe existir el gatito naranja (Michi)");
            StringAssert.Contains("naranja", Cat.description);
            Assert.AreEqual(CharacterCatalog.DefaultId, catalog.characters[0].id);
            Assert.IsTrue(catalog.characters[0].IsFree, "El personaje base es gratis");
            foreach (var c in catalog.characters)
            {
                Assert.AreEqual(CharacterCatalog.FrameCount, c.frames.Length, c.id);
                Assert.IsTrue(c.frames.All(f => f != null), $"{c.id}: faltan fotogramas");
                Assert.AreEqual(16, c.frames[0].rect.width, $"{c.id}: pixel art de 16x16 como el jugador");
            }
            var levels = catalog.characters.Select(c => c.requiredLevel).ToList();
            CollectionAssert.IsOrdered(levels, "Los personajes se desbloquean por nivel creciente");
            Assert.IsTrue(catalog.characters.Any(c => c.requiredLevel >= 6), "Hay un personaje que pide nivel 6");
        }

        [Test]
        public void Shop_ALevelThreePlayer_CannotBuyALevelSixCharacter_EvenWithCoins()
        {
            var robot = CharacterCatalog.Instance.characters.First(c => c.requiredLevel >= 6);
            Assert.AreEqual(ShopState.NeedLevel, CharacterShop.StateOf(robot, playerLevel: 3, coins: 9999, new CharacterSaveData()));
            Assert.AreEqual(ShopState.CanBuy, CharacterShop.StateOf(robot, playerLevel: 6, coins: 9999, new CharacterSaveData()));
            Assert.AreEqual(ShopState.NeedCoins, CharacterShop.StateOf(robot, playerLevel: 6, coins: robot.price - 1, new CharacterSaveData()));
        }

        [Test]
        public void Shop_Buying_SpendsCoins_EquipsTheCharacter_AndIsSaved()
        {
            _store.SavePlayer(new PlayerSnapshot { level = Cat.requiredLevel, xp = 0, coins = Cat.price + 30 });
            Assert.IsTrue(CharacterShop.TryBuy(Cat, _store, out string reason), reason);

            var reloaded = new JsonFileProgressStore(_dir, migrateLegacy: false);
            Assert.AreEqual(30, reloaded.LoadPlayer().coins, "Se gastan las monedas del precio");
            var save = reloaded.LoadCharacters();
            Assert.Contains("cat", save.owned);
            Assert.AreEqual("cat", save.selected);
            Assert.AreEqual(ShopState.Equipped, CharacterShop.StateOf(Cat, reloaded));

            // Volver al personaje base no cuesta nada y el gatito sigue comprado.
            Assert.IsTrue(CharacterShop.Equip(CharacterCatalog.Instance.Default, reloaded));
            Assert.AreEqual(ShopState.Owned, CharacterShop.StateOf(Cat, reloaded));
        }

        [Test]
        public void Shop_WithoutLevelOrCoins_NothingChanges()
        {
            _store.SavePlayer(new PlayerSnapshot { level = 1, xp = 0, coins = 999 });
            Assert.IsFalse(CharacterShop.TryBuy(Cat, _store, out string reason));
            StringAssert.Contains("nivel", reason);
            Assert.AreEqual(999, _store.LoadPlayer().coins);

            _store.SavePlayer(new PlayerSnapshot { level = 10, xp = 0, coins = 5 });
            Assert.IsFalse(CharacterShop.TryBuy(Cat, _store, out reason));
            StringAssert.Contains("faltan", reason);
            Assert.AreEqual(5, _store.LoadPlayer().coins);
            Assert.AreEqual(CharacterCatalog.DefaultId, _store.LoadCharacters().selected);
        }
    }
}
