// ============================================================================
// RF14 - Gestiona la pila de pantallas de un menú:
//   ShowRoot(pantalla)  : pantalla inicial.
//   Push(pantalla)      : abre otra encima con fundido.
//   Back()              : vuelve a la anterior (Esc o botón B del mando).
// Mantiene siempre un elemento con el foco para que el teclado y el mando funcionen
// aunque se haya hecho clic en un espacio vacío.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using WordRunner.Core;

namespace WordRunner.UI
{
    public class MenuManager : MonoBehaviour
    {
        private readonly List<MenuScreen> _stack = new();
        private bool _busy;
        private float _readyAt;

        public MenuScreen Current => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;
        public int Depth => _stack.Count;

        /// <summary>Cancelar (Esc / B) estando en la pantalla raíz.</summary>
        public event Action CancelAtRoot;

        private void OnEnable() => _readyAt = Time.unscaledTime + 0.25f; // ignora la pulsación que abrió el menú

        public void ShowRoot(MenuScreen root)
        {
            foreach (var s in _stack) if (s != null && s != root) s.gameObject.SetActive(false);
            _stack.Clear();
            _stack.Add(root);
            root.gameObject.SetActive(true);
            var group = root.EnsureGroup();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
            root.Showing?.Invoke();
            root.SelectDefault();
            _readyAt = Time.unscaledTime + 0.25f;
        }

        public void Push(MenuScreen screen)
        {
            if (_busy || screen == null || screen == Current) return;
            StartCoroutine(Transition(Current, screen, push: true));
        }

        public void Back()
        {
            if (_busy || _stack.Count < 2) return;
            UIAudio.PlayBack();
            StartCoroutine(Transition(Current, _stack[_stack.Count - 2], push: false));
        }

        private IEnumerator Transition(MenuScreen from, MenuScreen to, bool push)
        {
            _busy = true;
            to.Showing?.Invoke();
            if (push) _stack.Add(to); else _stack.RemoveAt(_stack.Count - 1);
            yield return SceneTransition.SwapScreens(from != null ? from.EnsureGroup() : null, to.EnsureGroup());
            to.SelectDefault();
            _busy = false;
            _readyAt = Time.unscaledTime + 0.1f;
        }

        private void Update()
        {
            if (_busy || Time.unscaledTime < _readyAt) return;

            var cancel = InputHub.Asset != null ? InputHub.Asset.FindAction("UI/Cancel", false) : null;
            if (cancel != null && cancel.WasPressedThisFrame())
            {
                // La pantalla puede quedarse el "Cancelar" (p. ej. para cerrar una confirmación).
                if (Current != null && Current.ConsumeCancel != null && Current.ConsumeCancel()) return;
                if (_stack.Count > 1) Back();
                else CancelAtRoot?.Invoke();
                return;
            }

            // Sin foco (p. ej. tras hacer clic en el fondo): se devuelve al elemento actual.
            var system = EventSystem.current;
            if (system != null && Current != null)
            {
                var selected = system.currentSelectedGameObject;
                if (selected == null || !selected.activeInHierarchy) Current.SelectDefault();
            }
        }
    }
}
