// ============================================================================
// RF14 - Tema de la interfaz de menús: fuentes y sonidos de UI en un solo lugar.
// Asset: Resources/UI/UITheme (Create > WordRunner > UI Theme).
//   - Fuentes: arrastrar aquí Fredoka Bold (títulos) y Nunito ExtraBold (texto) cuando
//     estén convertidas a TMP Font Asset. Vacío = la fuente por defecto de TMP.
//   - Sonidos: arrastrar aquí los de Kenney (Interface Sounds). Hoy hay clips generados.
// ============================================================================
using TMPro;
using UnityEngine;

namespace WordRunner.UI
{
    [CreateAssetMenu(fileName = "UITheme", menuName = "WordRunner/UI Theme")]
    public class UITheme : ScriptableObject
    {
        public const string ResourcePath = "UI/UITheme";

        [Header("Fuentes (TMP Font Asset)")]
        public TMP_FontAsset titleFont;   // Fredoka Bold
        public TMP_FontAsset bodyFont;    // Nunito ExtraBold

        [Header("Sonidos de interfaz")]
        public AudioClip moveClip;        // al mover el foco
        public AudioClip confirmClip;     // al confirmar
        public AudioClip backClip;        // al volver o rechazar
        public AudioClip starClip;        // cada estrella del resultado
        public AudioClip coinClip;        // cuenta de monedas
        public AudioClip levelUpClip;     // subida de nivel
        [Range(0f, 1f)] public float volume = 0.8f;

        [Header("Prefabs de UI (los crea WordRunner > UI > 7. Guardar sprites y prefabs de UI)")]
        [Tooltip("Botón de menú (MenuButton.Create lo instancia; si falta, se construye por código).")]
        public GameObject menuButtonPrefab;
        public GameObject sliderRowPrefab;
        public GameObject toggleRowPrefab;
        public GameObject spinnerRowPrefab;
        [Tooltip("Tarjeta de la selección de nivel.")]
        public GameObject levelCardPrefab;
        [Tooltip("Chip de palabra del HUD de la oración (también se usa como casilla fantasma).")]
        public GameObject wordChipPrefab;

        private static UITheme _current;

        public static UITheme Current
        {
            get
            {
                if (_current == null)
                {
                    _current = Resources.Load<UITheme>(ResourcePath);
                    if (_current == null) _current = CreateInstance<UITheme>(); // sin fuentes ni sonidos
                }
                return _current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _current = null;
    }
}
