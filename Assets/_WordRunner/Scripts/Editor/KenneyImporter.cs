// ============================================================================
// Importa los clips elegidos de los packs CC0 de Kenney (Interface Sounds e Impact Sounds) a partir de
// los .zip oficiales descargados de https://kenney.nl/assets/interface-sounds y .../impact-sounds.
//   WordRunner > UI > 11. Importar sonidos de Kenney (.zip)
// Copia solo los clips usados a Assets/_WordRunner/Audio/Kenney, junto con las licencias, y los asigna
// (SoundSetup.AssignAll). Los .zip no se guardan en el proyecto.
// ============================================================================
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WordRunner.EditorTools
{
    public static class KenneyImporter
    {
        /// <summary>Clips que usa el juego (archivo sin extensión) y de qué pack salen.</summary>
        public static readonly (string clip, string pack)[] Wanted =
        {
            ("tick_001", "interface"), ("click_002", "interface"), ("back_001", "interface"), ("pluck_001", "interface"),
            ("tick_002", "interface"), ("confirmation_003", "interface"), ("confirmation_001", "interface"),
            ("switch_001", "interface"),
            ("impactSoft_heavy_000", "impact"), ("impactSoft_medium_000", "impact")
        };

        [MenuItem("WordRunner/UI/11. Importar sonidos de Kenney (.zip)", priority = 70)]
        public static void ImportMenu()
        {
            string folder = EditorUtility.OpenFolderPanel("Carpeta con kenney_interface-sounds.zip y kenney_impact-sounds.zip",
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile) + "/Downloads", "");
            if (string.IsNullOrEmpty(folder)) return;
            int count = ImportFromFolder(folder);
            EditorUtility.DisplayDialog("Kenney", count > 0 ? $"Se importaron {count} clips y se asignaron a la interfaz y al feedback."
                                                            : "No se encontraron los .zip (kenney_interface-sounds*.zip y kenney_impact-sounds*.zip).", "OK");
        }

        /// <summary>Busca los dos .zip en la carpeta, extrae los clips y asigna los sonidos. Devuelve cuántos extrajo.</summary>
        public static int ImportFromFolder(string zipFolder)
        {
            string dest = SoundSetup.KenneyFolder;
            BuilderUtil.EnsureFolder(dest);

            int total = 0;
            foreach (var pack in new[] { "interface", "impact" })
            {
                string zip = Directory.GetFiles(zipFolder, $"kenney_{pack}-sounds*.zip").FirstOrDefault();
                if (zip == null) { Debug.LogWarning($"[Kenney] No hay kenney_{pack}-sounds*.zip en {zipFolder}"); continue; }
                var wanted = Wanted.Where(w => w.pack == pack).Select(w => w.clip).ToList();
                total += Extract(zip, wanted, Path.GetFullPath(dest), $"License_{pack}.txt");
            }
            AssetDatabase.Refresh();
            if (total > 0) SoundSetup.AssignAll();
            return total;
        }

        /// <summary>Extrae de un .zip los .ogg pedidos (por nombre de archivo) y su License.txt. Sin dependencias de Unity.</summary>
        public static int Extract(string zipPath, IList<string> clipNames, string destinationFolder, string licenseFileName)
        {
            Directory.CreateDirectory(destinationFolder);
            int count = 0;
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in archive.Entries)
                {
                    string name = Path.GetFileName(entry.FullName);
                    if (string.IsNullOrEmpty(name)) continue;
                    if (name.Equals("License.txt", System.StringComparison.OrdinalIgnoreCase))
                    {
                        entry.ExtractToFile(Path.Combine(destinationFolder, licenseFileName), true);
                    }
                    else if (name.EndsWith(".ogg", System.StringComparison.OrdinalIgnoreCase) &&
                             clipNames.Contains(Path.GetFileNameWithoutExtension(name)))
                    {
                        entry.ExtractToFile(Path.Combine(destinationFolder, name), true);
                        count++;
                    }
                }
            }
            return count;
        }
    }
}
