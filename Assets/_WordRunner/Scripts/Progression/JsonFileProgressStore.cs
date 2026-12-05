// ============================================================================
// RF15 - Guardado y carga VERSIONADO y ROBUSTO ante cierres inesperados.
//
// Archivo: <persistentDataPath>/wordrunner_save.json
//
//  1) Versionado: el archivo guarda "version". Al cargar uno antiguo se aplican
//     migraciones paso a paso (Migrate) hasta la versión actual.
//  2) Integridad: se guarda un checksum del contenido. Si el archivo está a medio
//     escribir o dañado, el checksum no coincide y se descarta.
//  3) Escritura atómica: se escribe primero en ".tmp" y luego se REEMPLAZA el
//     archivo real (File.Replace), dejando el anterior como ".bak". Si el juego se
//     cierra a mitad de la escritura, el archivo real sigue intacto.
//  4) Recuperación: si el principal falla se usa ".bak"; si ambos fallan, se
//     empieza de cero sin lanzar excepciones (y se migran los datos de PlayerPrefs
//     de la versión anterior del juego, si existen).
//  5) Se guarda en cada cambio (cada recompensa), no solo al salir.
//
// Persiste: progreso (estrellas por nivel), economía (XP, nivel, monedas) y deja
// reservados los campos de logros y modelo de dominio para cuando existan.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace WordRunner.Progression
{
    public class JsonFileProgressStore : IProgressStore
    {
        public const int CurrentVersion = 2;
        public const string FileName = "wordrunner_save.json";

        /// <summary>Contenido guardado (lo que cambia entre versiones).</summary>
        [Serializable]
        public class SaveData
        {
            public int version = CurrentVersion;
            public string savedAtUtc;
            public int level = 1;
            public int xp;
            public int coins;
            public Dictionary<string, int> stars = new();
            // v2: reservados para RF11 (logros) y RF5 (modelo de dominio).
            public List<string> achievements = new();
            public Dictionary<string, float> mastery = new();
        }

        /// <summary>Lo que se escribe en disco: los datos + su checksum.</summary>
        [Serializable]
        private class Envelope
        {
            public int version;
            public string checksum;
            public string data; // SaveData serializado
        }

        private readonly string _path;
        private SaveData _data;

        public string SavePath => _path;
        public string BackupPath => _path + ".bak";
        private string TempPath => _path + ".tmp";
        /// <summary>De dónde salieron los datos al cargar: "principal", "respaldo", "playerprefs" o "nuevo".</summary>
        public string LoadedFrom { get; private set; }

        private readonly bool _migrateLegacy;

        /// <param name="directory">Carpeta del guardado (por defecto Application.persistentDataPath; las pruebas usan una temporal).</param>
        /// <param name="migrateLegacy">Traer los datos de PlayerPrefs si no hay archivo (las pruebas lo desactivan).</param>
        public JsonFileProgressStore(string directory = null, bool migrateLegacy = true)
        {
            _migrateLegacy = migrateLegacy;
            directory ??= Application.persistentDataPath;
            Directory.CreateDirectory(directory);
            _path = Path.Combine(directory, FileName);
            _data = Load();
        }

        // ------------------------------------------------------------------
        // IProgressStore
        // ------------------------------------------------------------------
        public int GetStars(string levelId) =>
            !string.IsNullOrEmpty(levelId) && _data.stars.TryGetValue(levelId, out var s) ? Mathf.Clamp(s, 0, 3) : 0;

        public void SaveStars(string levelId, int stars)
        {
            if (string.IsNullOrEmpty(levelId)) return;
            stars = Mathf.Clamp(stars, 0, 3);
            if (stars <= GetStars(levelId)) return; // solo se guarda si mejora
            _data.stars[levelId] = stars;
            Write();
        }

        public PlayerSnapshot LoadPlayer() =>
            new PlayerSnapshot { level = Mathf.Max(1, _data.level), xp = Mathf.Max(0, _data.xp), coins = Mathf.Max(0, _data.coins) };

        public void SavePlayer(PlayerSnapshot s)
        {
            _data.level = s.level; _data.xp = s.xp; _data.coins = s.coins;
            Write(); // se guarda en cada cambio: un cierre inesperado pierde como mucho la última acción
        }

        public void Flush() => Write();

        // ------------------------------------------------------------------
        // Carga con recuperación
        // ------------------------------------------------------------------
        private SaveData Load()
        {
            if (TryRead(_path, out var data)) { LoadedFrom = "principal"; return data; }
            if (TryRead(BackupPath, out data))
            {
                Debug.LogWarning("[Save] Guardado principal dañado o ausente: se recupera el respaldo.");
                LoadedFrom = "respaldo";
                return data;
            }
            if (_migrateLegacy && TryMigrateFromPlayerPrefs(out data)) { LoadedFrom = "playerprefs"; return data; }
            LoadedFrom = "nuevo";
            return new SaveData();
        }

        private static bool TryRead(string path, out SaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(path)) return false;
                var envelope = JsonConvert.DeserializeObject<Envelope>(File.ReadAllText(path));
                if (envelope == null || string.IsNullOrEmpty(envelope.data)) return false;
                if (envelope.checksum != Checksum(envelope.data)) return false; // archivo dañado o a medias
                data = JsonConvert.DeserializeObject<SaveData>(envelope.data);
                if (data == null) return false;
                data.version = envelope.version;
                Migrate(data);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] No se pudo leer {Path.GetFileName(path)}: {e.Message}");
                return false;
            }
        }

        /// <summary>Lleva un guardado antiguo a la versión actual, una versión cada vez.</summary>
        public static void Migrate(SaveData data)
        {
            if (data.version < 1) data.version = 1;
            if (data.version == 1)
            {
                // v1 -> v2: aparecen logros y modelo de dominio (vacíos al migrar).
                data.achievements ??= new List<string>();
                data.mastery ??= new Dictionary<string, float>();
                data.version = 2;
            }
            data.stars ??= new Dictionary<string, int>();
            data.achievements ??= new List<string>();
            data.mastery ??= new Dictionary<string, float>();
        }

        /// <summary>Primera vez con este sistema: trae XP, monedas y estrellas que había en PlayerPrefs.</summary>
        private bool TryMigrateFromPlayerPrefs(out SaveData data)
        {
            data = null;
            if (!PlayerPrefs.HasKey("wr.player.level")) return false;
            var legacy = new PlayerPrefsProgressStore();
            var p = legacy.LoadPlayer();
            data = new SaveData { level = p.level, xp = p.xp, coins = p.coins };
            var catalog = Levels.LevelCatalog.Instance;
            if (catalog != null)
                foreach (var level in catalog.levels)
                    if (level != null && legacy.GetStars(level.id) > 0) data.stars[level.id] = legacy.GetStars(level.id);
            _data = data;
            Write();
            return true;
        }

        // ------------------------------------------------------------------
        // Escritura atómica
        // ------------------------------------------------------------------
        private void Write()
        {
            try
            {
                _data.version = CurrentVersion;
                _data.savedAtUtc = DateTime.UtcNow.ToString("o");
                string payload = JsonConvert.SerializeObject(_data);
                var envelope = new Envelope { version = CurrentVersion, checksum = Checksum(payload), data = payload };
                string json = JsonConvert.SerializeObject(envelope, Formatting.Indented);

                // 1) Escribir el temporal y forzarlo a disco.
                using (var fs = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(fs, new UTF8Encoding(false)))
                {
                    writer.Write(json);
                    writer.Flush();
                    fs.Flush(true);
                }

                // 2) Sustituir el archivo real de golpe (el anterior queda como .bak).
                if (File.Exists(_path)) File.Replace(TempPath, _path, BackupPath);
                else File.Move(TempPath, _path);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Error al guardar: {e.Message}");
            }
        }

        private static string Checksum(string text)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }
    }
}
