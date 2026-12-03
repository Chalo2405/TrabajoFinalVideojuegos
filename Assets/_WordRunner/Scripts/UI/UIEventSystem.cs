// ============================================================================
// RF14 - EventSystem con InputSystemUIInputModule enlazado al mapa "UI" de
// WordRunnerControls (InputHub): navegar con teclado/D-pad/stick, confirmar con
// Enter/Espacio/A, cancelar con Esc/B y ratón. Crea el EventSystem si la escena no
// tiene uno y corrige el módulo si es el antiguo (StandaloneInputModule).
// ============================================================================
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class UIEventSystem
    {
        public static EventSystem Ensure()
        {
            var eventSystem = Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                // Se crea desactivado para configurar el módulo antes de su OnEnable.
                var go = new GameObject("EventSystem");
                go.SetActive(false);
                eventSystem = go.AddComponent<EventSystem>();
                Configure(go.AddComponent<InputSystemUIInputModule>());
                go.SetActive(true);
                return eventSystem;
            }

            var legacy = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacy != null) Object.Destroy(legacy);
            var module = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (module == null) module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            Configure(module);
            return eventSystem;
        }

        private static void Configure(InputSystemUIInputModule module)
        {
            var asset = InputHub.Asset;
            if (asset == null) return;
            module.actionsAsset = asset;
            module.move = Reference(asset, "UI/Navigate");
            module.submit = Reference(asset, "UI/Submit");
            module.cancel = Reference(asset, "UI/Cancel");
            module.point = Reference(asset, "UI/Point");
            module.leftClick = Reference(asset, "UI/Click");
            module.scrollWheel = Reference(asset, "UI/ScrollWheel");
        }

        private static InputActionReference Reference(InputActionAsset asset, string path)
        {
            var action = asset.FindAction(path, false);
            return action == null ? null : InputActionReference.Create(action);
        }
    }
}
