// ============================================================================
// RF14 - Menú principal. Construye por código: fondo con parallax y palabras
// flotando, logo "WordRunner", y las pantallas Jugar / Partidas (3 ranuras de guardado) / Seleccionar nivel (niveles de
// inglés) / Tienda (personajes) / Perfil (panel MCER) / Logros / Opciones, todas navegables con teclado y mando (foco explícito, firstSelected
// en cada pantalla y Esc o B para volver). Salir cierra el juego.
// Añadir este componente a un objeto con RectTransform dentro de un Canvas.
// ============================================================================
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Progression;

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
            var slots = SaveSlotsScreen.Build(screens, _manager.Back);            // RF15: 3 partidas
            var shop = ShopScreen.Build(screens, _manager.Back);                  // tienda: monedas + nivel
            var profile = ProfileScreen.Build(screens, _manager.Back);            // RF12: panel de progreso MCER
            var achievements = AchievementsScreen.Build(screens, _manager.Back);  // RF11: logros
            var options = OptionsPanel.Build(screens, _manager.Back);

            // Jugar continúa con el nivel de inglés que el jugador tenga ahora (dificultad dinámica).
            _mainButtons.Play.onClick.AddListener(SceneTransition.ToNextLevel);
            _mainButtons.Levels.onClick.AddListener(() => _manager.Push(levels));
            _mainButtons.Slots.onClick.AddListener(() => _manager.Push(slots));
            _mainButtons.Shop.onClick.AddListener(() => _manager.Push(shop));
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
        private struct MainButtons { public Button Play, Slots, Levels, Shop, Profile, Achievements, Options, Quit; }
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
            UIKit.Place(column, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(560f, 660f));
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var size = new Vector2(520f, 66f);
            _mainButtons = new MainButtons
            {
                Play = MenuButton.Create(column, "Jugar", null, size),
                Slots = MenuButton.Create(column, "Partidas", null, size),
                Levels = MenuButton.Create(column, "Seleccionar nivel", null, size),
                Shop = MenuButton.Create(column, "Tienda", null, size),
                Profile = MenuButton.Create(column, "Perfil", null, size),
                Achievements = MenuButton.Create(column, "Logros", null, size),
                Options = MenuButton.Create(column, "Opciones", null, size),
                Quit = MenuButton.Create(column, "Salir", null, size)
            };
            var items = new System.Collections.Generic.List<Selectable>
            {
                _mainButtons.Play, _mainButtons.Slots, _mainButtons.Levels, _mainButtons.Shop, _mainButtons.Profile,
                _mainButtons.Achievements, _mainButtons.Options, _mainButtons.Quit
            };
            MenuNav.Vertical(items);
            screen.firstSelected = _mainButtons.Play;

            // Insignia con el nivel del jugador y sus monedas (economía y experiencia).
            var wallet = UIKit.CreateRect("Wallet", root);
            UIKit.Place(wallet, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -32f), new Vector2(560f, 70f));
            UIKit.AddImage(wallet, new Color(WordRunnerPalette.Panel.r, WordRunnerPalette.Panel.g, WordRunnerPalette.Panel.b, 0.97f), 26f);
            _walletText = UIKit.AddText(UIKit.CreateRect("Text", wallet), "", 26f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
            UIKit.Stretch(_walletText.rectTransform);
            _walletText.richText = true;
            screen.Showing = RefreshWallet;
            RefreshWallet();
            return screen;
        }

        private TextMeshProUGUI _walletText;

        private void OnEnable() => GameEvents.CoinsChanged += OnCoins;
        private void OnDisable() => GameEvents.CoinsChanged -= OnCoins;
        private void OnCoins(int _) => RefreshWallet();

        private void RefreshWallet()
        {
            if (_walletText == null) return;
            var p = WordRunner.Progression.ProgressStore.Current.LoadPlayer();
            _walletText.text = $"Partida {SaveSlots.ActiveSlot}   ·   Nivel <color={UIKit.Hex(WordRunnerPalette.Pronoun)}>{p.level}</color>   ·   <color={UIKit.Hex(WordRunnerPalette.Warning)}>{p.coins}</color> monedas";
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
