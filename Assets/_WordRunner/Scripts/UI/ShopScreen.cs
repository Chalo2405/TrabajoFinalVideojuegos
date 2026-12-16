// ============================================================================
// Tienda del menú principal: personajes que se compran con MONEDAS y se
// desbloquean con el NIVEL del jugador (experiencia). Para comprar uno hacen falta
// las dos cosas: con nivel 3 no se puede comprar un personaje que pide nivel 6.
//
// Cada tarjeta muestra el personaje (animado), su nombre, su descripción y su estado:
//   "Usando"  ·  "Usar"  ·  "Comprar · 120"  ·  "Te faltan 40"  ·  "Nivel 6" (candado)
// Navegable con teclado y mando (cuadrícula con foco explícito y "Volver").
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WordRunner.Characters;
using WordRunner.Core;
using WordRunner.Progression;

namespace WordRunner.UI
{
    public class ShopScreen : MonoBehaviour
    {
        private const int Columns = 3;
        private static readonly Vector2 CardSize = new Vector2(350f, 262f);
        private static readonly Color LockedBody = new Color(0.17f, 0.2f, 0.26f, 0.92f);

        private RectTransform _grid;
        private TextMeshProUGUI _wallet, _message;
        private Button _back;
        private MenuScreen _screen;
        private readonly List<(Image image, CharacterDefinition def)> _previews = new();
        private Coroutine _messageRoutine;

        /// <summary>Estado mostrado de cada personaje (para pruebas).</summary>
        public Dictionary<string, ShopState> States { get; } = new();
        public string LastMessage { get; private set; } = "";

        public static MenuScreen Build(Transform parent, UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, "Tienda", "Tienda", out var content, spacing: 18f);
            var view = screen.gameObject.AddComponent<ShopScreen>();
            view._screen = screen;
            var body = UITheme.Current.bodyFont;

            var wallet = UIKit.CreateRect("Wallet", content);
            wallet.sizeDelta = new Vector2(1100f, 46f);
            view._wallet = UIKit.AddText(wallet, "", 34f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, body);
            view._wallet.richText = true;

            view._grid = UIKit.CreateRect("Cards", content);
            int count = CharacterCatalog.Instance.characters.Count;
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)Columns));
            view._grid.sizeDelta = new Vector2(Columns * CardSize.x + (Columns - 1) * 26f, rows * CardSize.y + (rows - 1) * 18f);
            var grid = view._grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = CardSize;
            grid.spacing = new Vector2(26f, 18f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.childAlignment = TextAnchor.UpperCenter;

            var message = UIKit.CreateRect("Message", content);
            message.sizeDelta = new Vector2(1100f, 34f);
            view._message = UIKit.AddText(message, "", 26f, WordRunnerPalette.Warning, FontStyles.Bold, TextAlignmentOptions.Center, body);
            view._message.richText = true;

            view._back = MenuButton.Create(content, "Volver", onBack, new Vector2(420f, 80f));
            screen.Showing = view.Rebuild;
            view.Rebuild();
            return screen;
        }

        private void Update()
        {
            // Animación idle de los personajes (parpadeo) usando sus fotogramas.
            float t = Time.unscaledTime;
            bool blink = t % 2.4f > 2.25f;
            int run = Mathf.FloorToInt(t * 6f) % 2;
            foreach (var (image, def) in _previews)
            {
                if (image == null || def.frames == null || def.frames.Length < CharacterCatalog.FrameCount) continue;
                bool focused = EventSystemSelected(image);
                image.sprite = focused ? def.frames[2 + run] : def.frames[blink ? 1 : 0];
            }
        }

        private static bool EventSystemSelected(Image image)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            return es != null && es.currentSelectedGameObject != null && image.transform.IsChildOf(es.currentSelectedGameObject.transform);
        }

        /// <summary>Vuelve a dibujar con las monedas, el nivel y los personajes actuales.</summary>
        private void Rebuild()
        {
            Selectable keep = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject?.GetComponent<Selectable>();
            string keepName = keep != null && keep.transform.IsChildOf(_grid) ? keep.name : null;
            foreach (Transform child in _grid)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            _previews.Clear();
            States.Clear();

            var store = ProgressStore.Current;
            var player = store.LoadPlayer();
            var save = store.LoadCharacters().Sanitize();
            _wallet.text = $"Nivel <color={UIKit.Hex(WordRunnerPalette.Pronoun)}>{player.level}</color>     ·     " +
                           $"<color={UIKit.Hex(WordRunnerPalette.Warning)}>{player.coins}</color> monedas";

            var cards = new List<Selectable>();
            Selectable equipped = null, restore = null;
            foreach (var def in CharacterCatalog.Instance.characters)
            {
                var state = CharacterShop.StateOf(def, player.level, player.coins, save);
                States[def.id] = state;
                var card = CreateCard(def, state, player.coins);
                cards.Add(card);
                if (state == ShopState.Equipped) equipped = card;
                if (card.name == keepName) restore = card;
            }

            for (int i = 0; i < cards.Count; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                bool firstInRow = i % Columns == 0, lastInRow = i % Columns == Columns - 1;
                nav.selectOnLeft = !firstInRow ? cards[i - 1] : null;
                nav.selectOnRight = !lastInRow && i + 1 < cards.Count ? cards[i + 1] : null;
                nav.selectOnUp = i - Columns >= 0 ? cards[i - Columns] : _back;
                nav.selectOnDown = i + Columns < cards.Count ? cards[i + Columns] : _back;
                cards[i].navigation = nav;
            }
            var backNav = new Navigation { mode = Navigation.Mode.Explicit };
            if (cards.Count > 0) { backNav.selectOnUp = cards[cards.Count - 1]; backNav.selectOnDown = cards[0]; }
            _back.navigation = backNav;

            _screen.firstSelected = equipped != null ? equipped : cards.Count > 0 ? cards[0] : _back;
            _screen.LastSelected = null;
            if (restore != null)
            {
                FocusFx.Suppress();
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(restore.gameObject);
            }
        }

        private Selectable CreateCard(CharacterDefinition def, ShopState state, int coins)
        {
            var font = UITheme.Current.bodyFont;
            bool locked = state == ShopState.NeedLevel;
            var root = UIKit.CreateRect($"Character_{def.id}", _grid);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var visual = UIKit.CreateRect("Visual", root);
            UIKit.Stretch(visual);
            var glowRt = UIKit.CreateRect("Glow", visual);
            UIKit.Stretch(glowRt, -10f);
            var glow = UIKit.AddImage(glowRt, new Color(MenuButton.FocusGlow.r, MenuButton.FocusGlow.g, MenuButton.FocusGlow.b, 0f), 40f);
            var bodyRt = UIKit.CreateRect("Body", visual);
            UIKit.Stretch(bodyRt);
            var body = UIKit.AddImage(bodyRt, locked ? LockedBody : MenuButton.Normal, 36f);

            // Pedestal y personaje (pixel art ampliado, sin suavizado).
            var pedestal = UIKit.CreateRect("Pedestal", visual);
            UIKit.Place(pedestal, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(86f, -98f), new Vector2(130f, 130f));
            UIKit.AddImage(pedestal, locked ? new Color(1f, 1f, 1f, 0.06f) : new Color(def.accent.r, def.accent.g, def.accent.b, 0.28f), 65f).sprite = UIKit.Circle;
            var preview = UIKit.CreateRect("Preview", visual);
            UIKit.Place(preview, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(86f, -92f), new Vector2(128f, 128f));
            var img = preview.gameObject.AddComponent<Image>();
            img.sprite = def.Preview;
            img.preserveAspect = true;
            img.color = locked ? new Color(0.15f, 0.17f, 0.24f, 1f) : Color.white; // silueta si está bloqueado
            _previews.Add((img, def));

            var name = UIKit.CreateRect("Name", visual);
            UIKit.Place(name, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(164f, -26f), new Vector2(172f, 70f));
            var nameText = UIKit.AddText(name, def.nameEs, 30f, locked ? new Color(0.62f, 0.66f, 0.72f, 1f) : WordRunnerPalette.Text,
                FontStyles.Bold, TextAlignmentOptions.TopLeft, font, wrap: true);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 20f;
            nameText.fontSizeMax = 30f;

            var level = UIKit.CreateRect("Level", visual);
            UIKit.Place(level, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(164f, -100f), new Vector2(120f, 34f));
            UIKit.AddImage(level, locked ? WordRunnerPalette.Error : new Color(1f, 1f, 1f, 0.14f), 16f);
            var levelText = UIKit.CreateRect("Text", level);
            UIKit.Stretch(levelText);
            UIKit.AddText(levelText, $"Nivel {def.requiredLevel}", 20f, locked ? UIKit.ChipText : WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, font);

            var desc = UIKit.CreateRect("Description", visual);
            UIKit.Place(desc, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -156f), new Vector2(310f, 40f));
            UIKit.AddText(desc, locked ? "Sube de nivel jugando para desbloquearlo." : def.description, 17f,
                new Color(1f, 1f, 1f, locked ? 0.45f : 0.75f), FontStyles.Normal, TextAlignmentOptions.Center, font, wrap: true);

            // Botón de estado.
            var action = UIKit.CreateRect("State", visual);
            UIKit.Place(action, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(300f, 44f));
            Color stateColor = state switch
            {
                ShopState.Equipped => WordRunnerPalette.Correct,
                ShopState.Owned => WordRunnerPalette.Noun,
                ShopState.CanBuy => WordRunnerPalette.Warning,
                ShopState.NeedCoins => new Color(1f, 1f, 1f, 0.16f),
                _ => new Color(1f, 1f, 1f, 0.08f)
            };
            UIKit.AddImage(action, stateColor, 22f);
            string label = state switch
            {
                ShopState.Equipped => "Usando",
                ShopState.Owned => "Usar",
                ShopState.CanBuy => $"Comprar · {def.price} monedas",
                ShopState.NeedCoins => $"Te faltan {def.price - coins} monedas",
                _ => $"Requiere nivel {def.requiredLevel}"
            };
            var labelRt = UIKit.CreateRect("Text", action);
            UIKit.Stretch(labelRt);
            bool dark = state == ShopState.Equipped || state == ShopState.Owned || state == ShopState.CanBuy;
            UIKit.AddText(labelRt, label, 22f, dark ? UIKit.ChipText : new Color(1f, 1f, 1f, 0.7f), FontStyles.Bold, TextAlignmentOptions.Center, font);

            if (locked)
            {
                // Candado (mismo estilo que en Seleccionar nivel): arco y cuerpo con cerradura.
                Color metal = new Color(0.62f, 0.66f, 0.72f, 1f);
                var padlock = UIKit.CreateRect("Padlock", visual);
                UIKit.Place(padlock, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(86f, -100f), new Vector2(60f, 70f));
                var shackle = UIKit.CreateRect("Shackle", padlock);
                UIKit.Place(shackle, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(44f, 44f));
                UIKit.AddImage(shackle, metal).sprite = UIKit.Ring;
                var lockBody = UIKit.CreateRect("LockBody", padlock);
                UIKit.Place(lockBody, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(58f, 44f));
                UIKit.AddImage(lockBody, metal, 12f);
                var keyhole = UIKit.CreateRect("Keyhole", lockBody);
                UIKit.Place(keyhole, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
                UIKit.AddImage(keyhole, new Color(0.15f, 0.18f, 0.24f, 1f)).sprite = UIKit.Circle;
            }

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            root.gameObject.AddComponent<FocusFx>().Setup(visual, glow, body, locked ? LockedBody : MenuButton.Normal,
                locked ? new Color(0.24f, 0.28f, 0.35f, 0.95f) : MenuButton.Focused);
            button.onClick.AddListener(() => OnCardPressed(def, visual));
            return button;
        }

        private void OnCardPressed(CharacterDefinition def, RectTransform visual)
        {
            var store = ProgressStore.Current;
            var state = CharacterShop.StateOf(def, store);
            if (state == ShopState.Equipped) { UIAudio.PlayConfirm(); ShowMessage($"Ya juegas con {def.nameEs}"); return; }
            if (CharacterShop.TryBuy(def, store, out string reason))
            {
                if (state == ShopState.CanBuy) { UIAudio.PlayLevelUp(); ShowMessage($"<color={UIKit.Hex(WordRunnerPalette.Correct)}>¡Compraste a {def.nameEs}!</color> Ya es tu personaje"); }
                else { UIAudio.PlayConfirm(); ShowMessage($"Ahora juegas con {def.nameEs}"); }
                Rebuild();
            }
            else
            {
                UIAudio.PlayBack();
                ShowMessage(reason);
                StartCoroutine(Shake(visual));
            }
        }

        private void ShowMessage(string text)
        {
            LastMessage = text;
            _message.text = text;
            if (_messageRoutine != null) StopCoroutine(_messageRoutine);
            _messageRoutine = StartCoroutine(ClearMessage());
        }

        private IEnumerator ClearMessage()
        {
            yield return new WaitForSecondsRealtime(3f);
            _message.text = "";
            _messageRoutine = null;
        }

        private static IEnumerator Shake(RectTransform target)
        {
            yield return Tween.Run(0.3f, Ease.Linear, k =>
            {
                if (target != null) target.anchoredPosition = new Vector2(Mathf.Sin(k * 50f) * 14f * (1f - k), 0f);
            }, unscaled: true);
            if (target != null) target.anchoredPosition = Vector2.zero;
        }
    }
}
