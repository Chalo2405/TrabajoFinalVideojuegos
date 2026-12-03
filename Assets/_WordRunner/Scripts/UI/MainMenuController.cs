// ============================================================================
// RF14 - Menú principal. Construye por código: fondo con parallax y palabras
// flotando, logo "WordRunner", y las pantallas Jugar / Seleccionar nivel / Perfil /
// Logros / Opciones, todas navegables con teclado y mando (foco explícito, firstSelected
// en cada pantalla y Esc o B para volver). Salir cierra el juego.
// Añadir este componente a un objeto con RectTransform dentro de un Canvas.
// ============================================================================
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public class MainMenuController : MonoBehaviour
    {
        private MenuManager _manager;
        private MenuScreen _main;
        private RectTransform _logo;

        private void Awake()
        {
            UIKit.EnsureCanvas(gameObject);
            UIEventSystem.Ensure();
            Time.timeScale = 1f;

            var root = (RectTransform)transform;
            UIKit.Stretch(root);

            var background = UIKit.CreateRect("Background", root);
            background.gameObject.AddComponent<MenuBackground>();

            var screens = UIKit.CreateRect("Screens", root);
            UIKit.Stretch(screens);
            _manager = gameObject.AddComponent<MenuManager>();

            _main = BuildMain(screens);
            var levels = LevelSelectScreen.Build(screens, level => SceneTransition.ToLevel(level), _manager.Back);
            var profile = ComingSoonScreen.Build(screens, "Perfil", "Perfil", "Tu avatar, estadísticas y progreso por categoría", _manager.Back);
            var achievements = ComingSoonScreen.Build(screens, "Logros", "Logros", "Insignias por palabras aprendidas y rachas", _manager.Back);
            var options = OptionsPanel.Build(screens, _manager.Back);

            _mainButtons.Play.onClick.AddListener(() => SceneTransition.ToLevel(LevelSelectScreen.FirstPendingLevel()));
            _mainButtons.Levels.onClick.AddListener(() => _manager.Push(levels));
            _mainButtons.Profile.onClick.AddListener(() => _manager.Push(profile));
            _mainButtons.Achievements.onClick.AddListener(() => _manager.Push(achievements));
            _mainButtons.Options.onClick.AddListener(() => _manager.Push(options));
            _mainButtons.Quit.onClick.AddListener(Quit);
        }

        private void Start() => _manager.ShowRoot(_main);

        private void Update()
        {
            // El logo flota suavemente.
            if (_logo != null) _logo.anchoredPosition = new Vector2(0f, -150f + Mathf.Sin(Time.unscaledTime * 1.3f) * 10f);
        }

        // ------------------------------------------------------------------
        private struct MainButtons { public Button Play, Levels, Profile, Achievements, Options, Quit; }
        private MainButtons _mainButtons;

        private MenuScreen BuildMain(RectTransform parent)
        {
            var root = UIKit.CreateRect("Screen_Principal", parent);
            UIKit.Stretch(root);
            var screen = root.gameObject.AddComponent<MenuScreen>();

            // Logo y subtítulo.
            _logo = UIKit.CreateRect("Logo", root);
            UIKit.Place(_logo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1400f, 190f));
            var logoText = UIKit.AddText(_logo, "WordRunner", 170f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);
            logoText.outlineWidth = 0.08f;
            logoText.characterSpacing = 4f;
            logoText.outlineColor = new Color32(13, 27, 42, 255);

            var subtitle = UIKit.CreateRect("Subtitle", root);
            UIKit.Place(subtitle, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(1000f, 60f));
            UIKit.AddText(subtitle, "Corredor de Palabras", 44f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);

            // Botones.
            var column = UIKit.CreateRect("Buttons", root);
            UIKit.Place(column, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(560f, 600f));
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var size = new Vector2(520f, 80f);
            _mainButtons = new MainButtons
            {
                Play = MenuButton.Create(column, "Jugar", null, size),
                Levels = MenuButton.Create(column, "Seleccionar nivel", null, size),
                Profile = MenuButton.Create(column, "Perfil", null, size),
                Achievements = MenuButton.Create(column, "Logros", null, size),
                Options = MenuButton.Create(column, "Opciones", null, size),
                Quit = MenuButton.Create(column, "Salir", null, size)
            };
            var items = new System.Collections.Generic.List<Selectable>
            {
                _mainButtons.Play, _mainButtons.Levels, _mainButtons.Profile,
                _mainButtons.Achievements, _mainButtons.Options, _mainButtons.Quit
            };
            MenuNav.Vertical(items);
            screen.firstSelected = _mainButtons.Play;
            return screen;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
