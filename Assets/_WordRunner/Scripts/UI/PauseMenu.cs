// ============================================================================
// RF14 - Menú de pausa dentro del juego. Escucha PauseToggled (lo lanza el
// GameManager cuando se pulsa Esc/P/Start) y muestra: Continuar, Reiniciar, Opciones
// y Salir al menú. Navegable con teclado y mando; Esc o B también continúan.
//
// Para continuar llama a GameManager.SetPaused(false), que a su vez lanza
// GameEvents.RaisePauseToggled. Mientras está abierto el mapa de entrada del juego se
// desactiva, así Esc (que en el juego es "pausa") solo actúa como "Cancelar" del menú.
// ============================================================================
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Levels;

namespace WordRunner.UI
{
    public class PauseMenu : MonoBehaviour
    {
        private MenuManager _manager;
        private MenuScreen _main;
        private CanvasGroup _root;
        private bool _open;
        private float _openedAt;
        private Coroutine _fade;

        private void Awake()
        {
            UIKit.EnsureCanvas(gameObject);
            UIEventSystem.Ensure();

            var rt = (RectTransform)transform;
            UIKit.Stretch(rt);
            _root = gameObject.AddComponent<CanvasGroup>();
            _root.alpha = 0f;
            _root.blocksRaycasts = false;
            _root.interactable = false;

            // Velo oscuro.
            var dim = UIKit.CreateRect("Dim", rt);
            UIKit.Stretch(dim);
            UIKit.AddImage(dim, new Color(0.03f, 0.05f, 0.1f, 0.72f));

            var screens = UIKit.CreateRect("Screens", rt);
            UIKit.Stretch(screens);
            _manager = gameObject.AddComponent<MenuManager>();
            _manager.enabled = false;
            _manager.CancelAtRoot += Resume;

            _main = BuildMain(screens);
            var options = OptionsPanel.Build(screens, _manager.Back);
            _optionsScreen = options;
            _controlsScreen = ControlsScreen.Build(screens, _manager.Back); // teclado y mando PS5 (solo lectura)
        }

        private MenuScreen _optionsScreen, _controlsScreen;

        private void OnEnable()
        {
            GameEvents.PauseToggled += OnPauseToggled;
            GameEvents.LevelCompleted += OnLevelCompleted;
        }

        private void OnDisable()
        {
            GameEvents.PauseToggled -= OnPauseToggled;
            GameEvents.LevelCompleted -= OnLevelCompleted;
        }

        private void OnDestroy() => InputHub.SetGameplayEnabled(true);

        private void OnLevelCompleted(LevelResult _)
        {
            if (_open) SetOpen(false);
        }

        private void OnPauseToggled(bool paused) => SetOpen(paused);

        private void SetOpen(bool open)
        {
            if (_open == open) return;
            _open = open;
            _openedAt = Time.unscaledTime;
            if (_fade != null) StopCoroutine(_fade);

            if (open)
            {
                InputHub.SetGameplayEnabled(false); // Esc pasa a ser "Cancelar" del menú
                _manager.enabled = true;
                _manager.ShowRoot(_main);
                _fade = StartCoroutine(Fade(1f));
            }
            else
            {
                _manager.enabled = false;
                _fade = StartCoroutine(Close());
            }
        }

        private void Update()
        {
            // Start del mando (acción UI/Pause) también continúa desde la pantalla principal del menú.
            if (!_open || _manager.Depth != 1 || Time.unscaledTime - _openedAt < 0.3f) return;
            var pause = InputHub.Asset != null ? InputHub.Asset.FindAction("UI/Pause", false) : null;
            if (pause != null && pause.WasPressedThisFrame()) Resume();
        }

        private IEnumerator Close()
        {
            StartCoroutine(ReenableInput());
            _root.interactable = false;
            _root.blocksRaycasts = false;
            yield return SceneTransition.Fade(_root, 0f, 0.12f);
            foreach (Transform child in transform.Find("Screens")) child.gameObject.SetActive(false);
        }

        /// <summary>
        /// El mapa de juego se reactiva cuando Esc/Start (acciones UI/Cancel y UI/Pause) ya se soltaron:
        /// si se reactivara con la tecla aún pulsada, la misma pulsación volvería a pausar el juego.
        /// </summary>
        private IEnumerator ReenableInput()
        {
            yield return null;
            var asset = InputHub.Asset;
            var cancel = asset != null ? asset.FindAction("UI/Cancel", false) : null;
            var pause = asset != null ? asset.FindAction("UI/Pause", false) : null;
            float waited = 0f;
            while (waited < 1.5f && ((cancel != null && cancel.IsPressed()) || (pause != null && pause.IsPressed())))
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            if (!_open) InputHub.SetGameplayEnabled(true);
        }

        private IEnumerator Fade(float target)
        {
            _root.blocksRaycasts = true;
            yield return SceneTransition.Fade(_root, target, 0.15f);
            _root.interactable = true;
        }

        private void Resume()
        {
            UIAudio.PlayBack();
            var gm = GameManager.Instance;
            if (gm != null) gm.SetPaused(false);
            else
            {
                Time.timeScale = 1f;
                GameEvents.RaisePauseToggled(false); // sin GameManager (escena de prueba)
            }
        }

        private MenuScreen BuildMain(RectTransform parent)
        {
            var root = UIKit.CreateRect("Screen_Pausa", parent);
            UIKit.Stretch(root);
            var screen = root.gameObject.AddComponent<MenuScreen>();

            var title = UIKit.CreateRect("Title", root);
            UIKit.Place(title, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), new Vector2(1000f, 130f));
            UIKit.AddText(title, "Pausa", 110f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);

            var column = UIKit.CreateRect("Buttons", root);
            UIKit.Place(column, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(560f, 500f));
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var size = new Vector2(520f, 80f);
            var resume = MenuButton.Create(column, "Continuar", Resume, size);
            var restart = MenuButton.Create(column, "Reiniciar", () => { Unfreeze(); SceneTransition.Restart(); }, size);
            var options = MenuButton.Create(column, "Opciones", () => _manager.Push(_optionsScreen), size);
            var controls = MenuButton.Create(column, "Controles", () => _manager.Push(_controlsScreen), size);
            var exit = MenuButton.Create(column, "Salir al menú", () => { Unfreeze(); SceneTransition.ToMainMenu(); }, size);
            MenuNav.Vertical(new System.Collections.Generic.List<Selectable> { resume, restart, options, controls, exit });
            screen.firstSelected = resume;
            return screen;
        }

        /// <summary>SceneFlow devuelve el tiempo a 1 al cambiar de escena; aquí se reactiva también la entrada.</summary>
        private static void Unfreeze() => InputHub.SetGameplayEnabled(true);
    }
}
