// ============================================================================
// RF15 - Tres PARTIDAS (ranuras de guardado), como en cualquier videojuego.
//
//   Partida 1 -> wordrunner_save.json     (el archivo de siempre: no se pierde nada)
//   Partida 2 -> wordrunner_save_2.json
//   Partida 3 -> wordrunner_save_3.json
//
// Cada partida es un JsonFileProgressStore completo e independiente, con todas las
// garantías del RF15: versión con migraciones, checksum, escritura atómica (.tmp +
// File.Replace) y respaldo .bak. Guarda TODO lo de esa partida: XP, nivel, monedas,
// estrellas, modelo de dominio, nivel de inglés, logros y personajes de la tienda.
//
//   Load(n)    -> la partida n pasa a ser la activa (ProgressStore.Current)
//   NewGame(n) -> partida desde cero (nivel 1, A1 · Inicial, 0 monedas) en la ranura n
//   Delete(n)  -> borra la partida n (sus tres archivos)
// La partida activa se recuerda entre sesiones (PlayerPrefs "wr.saveSlot").
// ============================================================================
using System;
using System.IO;
using UnityEngine;
using WordRunner.Characters;
using WordRunner.Core;
using WordRunner.Learning;

namespace WordRunner.Progression
{
    /// <summary>Resumen de una partida para la pantalla "Partidas".</summary>
    public struct SlotSummary
    {
        public int slot;
        public bool exists;
        public int level, coins, tier, stagesCompleted, achievements;
        public string tierName, characterId;
        public DateTime? savedAtUtc;
    }

    public static class SaveSlots
    {
        public const int SlotCount = 3;

        /// <summary>Solo pruebas: carpeta de los guardados (por defecto Application.persistentDataPath).</summary>
        public static string DirectoryOverride { get; set; }
        public static string Folder => string.IsNullOrEmpty(DirectoryOverride) ? Application.persistentDataPath : DirectoryOverride;

        private static string ActiveKey => OptionsStore.KeyPrefix + "wr.saveSlot";

        /// <summary>Partida en uso (1..3).</summary>
        public static int ActiveSlot
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ActiveKey, 1), 1, SlotCount);
            private set { PlayerPrefs.SetInt(ActiveKey, Mathf.Clamp(value, 1, SlotCount)); PlayerPrefs.Save(); }
        }

        public static event Action<int> SlotChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => SlotChanged = null;

        public static string FileNameFor(int slot) =>
            Clamp(slot) == 1 ? JsonFileProgressStore.FileName : $"wordrunner_save_{Clamp(slot)}.json";

        public static string PathFor(int slot) => Path.Combine(Folder, FileNameFor(slot));

        /// <summary>La partida tiene datos (el archivo o, si se dañó, su respaldo).</summary>
        public static bool Exists(int slot)
        {
            string p = PathFor(slot);
            return File.Exists(p) || File.Exists(p + ".bak");
        }

        /// <summary>Almacén de una partida. Solo la Partida 1 trae datos antiguos de PlayerPrefs.</summary>
        public static JsonFileProgressStore CreateStore(int slot, bool migrateLegacy = true) =>
            new JsonFileProgressStore(Folder, migrateLegacy && Clamp(slot) == 1 && string.IsNullOrEmpty(DirectoryOverride), FileNameFor(slot));

        /// <summary>Usa la partida 'slot' (se crea vacía si no existe todavía).</summary>
        public static void Load(int slot)
        {
            slot = Clamp(slot);
            ActiveSlot = slot;
            ProgressStore.Current = CreateStore(slot);   // LearningProfile se recarga solo al cambiar de almacén
            SlotChanged?.Invoke(slot);
        }

        /// <summary>Partida nueva desde cero en la ranura 'slot' (borra lo que hubiera) y la activa.</summary>
        public static void NewGame(int slot)
        {
            slot = Clamp(slot);
            DeleteFiles(slot);
            ActiveSlot = slot;
            var store = CreateStore(slot, migrateLegacy: false);
            store.Flush(); // se escribe ya: la ranura aparece como usada (nivel 1, A1 · Inicial, 0 monedas)
            ProgressStore.Current = store;
            SlotChanged?.Invoke(slot);
        }

        /// <summary>Borra una partida. Si era la activa, se queda activa pero vacía (como una nueva sin escribir).</summary>
        public static void Delete(int slot)
        {
            slot = Clamp(slot);
            DeleteFiles(slot);
            if (slot == ActiveSlot)
            {
                ProgressStore.Current = CreateStore(slot, migrateLegacy: false);
                SlotChanged?.Invoke(slot);
            }
        }

        /// <summary>Resumen sin cambiar la partida activa (no escribe nada).</summary>
        public static SlotSummary Summary(int slot)
        {
            slot = Clamp(slot);
            var summary = new SlotSummary { slot = slot, exists = Exists(slot) };
            if (!summary.exists) return summary;
            var store = CreateStore(slot, migrateLegacy: false);
            var p = store.LoadPlayer();
            var learning = store.LoadLearning() ?? new LearningSaveData();
            summary.level = p.level;
            summary.coins = p.coins;
            summary.tier = learning.currentTier;
            summary.tierName = DifficultyConfig.Default.Get(learning.currentTier).nameEs;
            summary.stagesCompleted = learning.stats?.stagesCompleted ?? 0;
            summary.achievements = learning.achievements?.Count ?? 0;
            summary.characterId = (store.LoadCharacters() ?? new CharacterSaveData()).Sanitize().selected;
            summary.savedAtUtc = store.SavedAtUtc;
            return summary;
        }

        private static void DeleteFiles(int slot)
        {
            string p = PathFor(slot);
            foreach (var f in new[] { p, p + ".bak", p + ".tmp" })
                try { if (File.Exists(f)) File.Delete(f); }
                catch (Exception e) { Debug.LogWarning($"[Save] No se pudo borrar {Path.GetFileName(f)}: {e.Message}"); }
        }

        private static int Clamp(int slot) => Mathf.Clamp(slot, 1, SlotCount);
    }
}
