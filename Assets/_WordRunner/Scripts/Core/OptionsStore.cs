// ============================================================================
// RF14 - Opciones del jugador guardadas en PlayerPrefs: volúmenes (música, efectos,
// voz), pantalla completa y resolución. Los volúmenes todavía no pasan por un Audio
// Mixer: AudioVolumeBinder los aplica a los AudioSource, y cuando exista el mixer
// bastará con enviar estos mismos valores a sus parámetros expuestos.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WordRunner.Core
{
    public enum AudioCategory { Music, Sfx, Voice }

    public static class OptionsStore
    {
        public const float DefaultVolume = 0.8f;

        /// <summary>
        /// Prefijo de las claves de PlayerPrefs. Vacío en el juego; las pruebas lo cambian (p. ej.
        /// "wr.test.123.") para trabajar con un perfil aislado sin tocar las preferencias reales.
        /// </summary>
        public static string KeyPrefix { get; set; } = "";

        private static string MusicKey => KeyPrefix + "wr.opt.music";
        private static string SfxKey => KeyPrefix + "wr.opt.sfx";
        private static string VoiceKey => KeyPrefix + "wr.opt.voice";
        private static string FullscreenKey => KeyPrefix + "wr.opt.fullscreen";
        private static string ResolutionKey => KeyPrefix + "wr.opt.resolution";

        /// <summary>Borra las claves del perfil actual (solo las que lleven el prefijo activo).</summary>
        public static void DeleteProfile()
        {
            foreach (var key in new[] { MusicKey, SfxKey, VoiceKey, FullscreenKey, ResolutionKey }) PlayerPrefs.DeleteKey(key);
        }

        /// <summary>Se lanza al cambiar cualquier volumen.</summary>
        public static event Action VolumesChanged;

        public static float MusicVolume { get => Get(MusicKey); set => Set(MusicKey, value); }
        public static float SfxVolume { get => Get(SfxKey); set => Set(SfxKey, value); }
        public static float VoiceVolume { get => Get(VoiceKey); set => Set(VoiceKey, value); }

        public static float GetVolume(AudioCategory category) => category switch
        {
            AudioCategory.Music => MusicVolume,
            AudioCategory.Voice => VoiceVolume,
            _ => SfxVolume
        };

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); ApplyDisplay(); }
        }

        /// <summary>Resolución elegida como "ancho x alto" (vacío = la que tenga el sistema).</summary>
        public static string ResolutionName
        {
            get => PlayerPrefs.GetString(ResolutionKey, "");
            set { PlayerPrefs.SetString(ResolutionKey, value ?? ""); ApplyDisplay(); }
        }

        private static float Get(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, DefaultVolume));

        private static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            VolumesChanged?.Invoke();
        }

        /// <summary>Resoluciones distintas (ancho x alto) que ofrece el monitor, de menor a mayor.</summary>
        public static List<Vector2Int> AvailableResolutions()
        {
            var list = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct()
                .OrderBy(r => r.x).ThenBy(r => r.y).ToList();
            if (list.Count == 0) list.Add(new Vector2Int(Screen.width, Screen.height));
            return list;
        }

        public static string Name(Vector2Int r) => $"{r.x} x {r.y}";

        /// <summary>Aplica pantalla completa y resolución guardadas (si el jugador ya eligió alguna).</summary>
        public static void ApplyDisplay()
        {
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            string saved = ResolutionName;
            if (!string.IsNullOrEmpty(saved))
            {
                var match = AvailableResolutions().FirstOrDefault(r => Name(r) == saved);
                if (match.x > 0) size = match;
            }
            bool full = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            Screen.SetResolution(size.x, size.y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        public static void Save() => PlayerPrefs.Save();

        // Al iniciar el juego se restauran las opciones de pantalla que el jugador ya había cambiado.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedDisplay()
        {
            KeyPrefix = "";
            if (Application.isEditor) return;
            if (PlayerPrefs.HasKey(FullscreenKey) || PlayerPrefs.HasKey(ResolutionKey)) ApplyDisplay();
        }
    }
}
