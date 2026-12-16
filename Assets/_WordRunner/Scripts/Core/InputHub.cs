// ============================================================================
// Punto único de acceso al Input Actions asset (Resources/Input/WordRunnerControls).
// Cualquier sistema lee aquí sus acciones sin duplicar instancias del asset,
// así los rebinding futuros afectan a todo el juego a la vez.
// ============================================================================
using UnityEngine;
using UnityEngine.InputSystem;

namespace WordRunner.Core
{
    public static class InputHub
    {
        private const string ResourcePath = "Input/WordRunnerControls";
        private static InputActionAsset _asset;

        /// <summary>El asset compartido (se carga y habilita la primera vez que se pide).</summary>
        public static InputActionAsset Asset
        {
            get
            {
                if (_asset == null)
                {
                    var source = Resources.Load<InputActionAsset>(ResourcePath);
                    if (source == null)
                    {
                        Debug.LogError($"[InputHub] No se encontró Resources/{ResourcePath}.inputactions");
                        return null;
                    }
                    // Se clona para no modificar el asset del proyecto durante Play.
                    _asset = Object.Instantiate(source);
                    _asset.FindActionMap("Player", true).Enable();
                    _asset.FindActionMap("UI", true).Enable();
                }
                return _asset;
            }
        }

        // Acciones del mapa Player
        public static InputAction Move        => Asset?.FindAction("Player/Move", true);
        public static InputAction Jump        => Asset?.FindAction("Player/Jump", true);
        public static InputAction Submit      => Asset?.FindAction("Player/Submit", true);
        public static InputAction DiscardLast => Asset?.FindAction("Player/DiscardLast", true);
        public static InputAction Pause       => Asset?.FindAction("Player/Pause", true);
        /// <summary>RF10: escuchar la oración objetivo (T / L1).</summary>
        public static InputAction Listen      => Asset?.FindAction("Player/Listen", false);
        /// <summary>Modo editor de la oración (Tab / R1).</summary>
        public static InputAction EditMode    => Asset?.FindAction("Player/EditMode", false);

        /// <summary>Habilita/deshabilita el mapa de juego (p. ej. en menús).</summary>
        public static void SetGameplayEnabled(bool enabled)
        {
            var map = Asset?.FindActionMap("Player", true);
            if (map == null) return;
            if (enabled) map.Enable(); else map.Disable();
        }

        // Limpia la referencia al entrar en Play (compatibilidad con Domain Reload desactivado).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _asset = null;
    }
}
