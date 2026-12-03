// ============================================================================
// Prueba de la extracción de clips de Kenney con un .zip sintético (los reales los descarga el usuario).
// ============================================================================
using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using WordRunner.EditorTools;

namespace WordRunner.Tests
{
    public class KenneyImporterTests
    {
        private string _dir;

        [SetUp] public void Setup() { _dir = Path.Combine(Path.GetTempPath(), "wr_kenney_" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(_dir); }
        [TearDown] public void Teardown() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        [Test]
        public void Extract_CopiesOnlyTheWantedClips_AndTheLicense()
        {
            string zip = Path.Combine(_dir, "kenney_interface-sounds.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                foreach (var name in new[] { "Audio/tick_001.ogg", "Audio/tick_003.ogg", "Audio/click_002.ogg", "License.txt", "Patreon.url" })
                {
                    var entry = archive.CreateEntry(name);
                    using var writer = new StreamWriter(entry.Open());
                    writer.Write("datos de " + name);
                }
            }

            string dest = Path.Combine(_dir, "out");
            int count = KenneyImporter.Extract(zip, new[] { "tick_001", "click_002" }, dest, "License_interface.txt");

            Assert.AreEqual(2, count);
            CollectionAssert.AreEquivalent(new[] { "click_002.ogg", "tick_001.ogg", "License_interface.txt" },
                Directory.GetFiles(dest).Select(Path.GetFileName).ToArray());
        }

        [Test]
        public void WantedClips_AreCoveredByThePlan()
        {
            // Cada clip pedido pertenece a un pack conocido y no se repite.
            Assert.AreEqual(KenneyImporter.Wanted.Length, KenneyImporter.Wanted.Select(w => w.clip).Distinct().Count());
            Assert.IsTrue(KenneyImporter.Wanted.All(w => w.pack == "interface" || w.pack == "impact"));
        }
    }
}
