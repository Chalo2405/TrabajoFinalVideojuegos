// ============================================================================
// RF15 + RF14 - Pantalla "Partidas": las 3 ranuras de guardado.
//   - Cada tarjeta resume su partida: personaje, nivel del jugador, monedas, nivel
//     de inglés, niveles completados, logros y fecha del último guardado.
//   - Pulsar una tarjeta con datos la CARGA (pasa a ser la partida en uso).
//   - Pulsar una vacía empieza una NUEVA PARTIDA desde cero (nivel 1, A1 · Inicial).
//   - "Borrar" pide confirmación (no se puede deshacer).
// Navegable con teclado y mando: izquierda/derecha entre partidas, abajo a "Borrar"
// y a "Volver".
// ============================================================================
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
    public class SaveSlotsScreen : MonoBehaviour
    {
        private static readonly Vector2 CardSize = new Vector2(440f, 430f);
        private static readonly Color EmptyBody = new Color(0.12f, 0.15f, 0.22f, 0.92f);

        private RectTransform _row, _deleteRow, _confirm;
        private TextMeshProUGUI _message, _confirmText;
        private Button _back, _confirmYes, _confirmNo;
        private MenuScreen _screen;
        private int _pendingDelete;
        private Selectable _beforeConfirm;
        private Coroutine _messageRoutine;

        public string LastMessage { get; private set; } = "";
        public bool ConfirmVisible => _confirm != null && _confirm.gameObject.activeSelf;

        public static MenuScreen Build(Transform parent, UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, "Partidas", "Partidas", out var content, spacing: 20f);
            var view = screen.gameObject.AddComponent<SaveSlotsScreen>();
            view._screen = screen;

            view._row = UIKit.CreateRect("Slots", content);
            view._row.sizeDelta = new Vector2(3 * CardSize.x + 2 * 30f, CardSize.y);
            var layout = view._row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 30f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            view._deleteRow = UIKit.CreateRect("DeleteButtons", content);
            view._deleteRow.sizeDelta = new Vector2(3 * CardSize.x + 2 * 30f, 64f);

            var message = UIKit.CreateRect("Message", content);
            message.sizeDelta = new Vector2(1300f, 40f);
            view._message = UIKit.AddText(message, "", 28f, WordRunnerPalette.Correct, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);
            view._message.richText = true;

            view._back = MenuButton.Create(content, "Volver", onBack, new Vector2(420f, 80f));
            view.BuildConfirm(screen.transform);
            screen.Showing = view.Rebuild;
            // Con la confirmación abierta, Esc / Círculo la cierra en vez de salir de la pantalla.
            screen.ConsumeCancel = () => { if (!view.ConfirmVisible) return false; view.CancelDelete(); return true; };
            view.Rebuild();
            return screen;
        }

        private void Rebuild()
        {
            foreach (Transform c in _row) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
            foreach (Transform c in _deleteRow) { c.gameObject.SetActive(false); Destroy(c.gameObject); }

            int active = SaveSlots.ActiveSlot;
            var cards = new List<Selectable>();
            var deletes = new List<Selectable>();
            for (int slot = 1; slot <= SaveSlots.SlotCount; slot++)
            {
                var summary = SaveSlots.Summary(slot);
                cards.Add(CreateCard(summary, slot == active));
                deletes.Add(CreateDelete(slot, summary.exists));
            }

            // Navegación: izquierda/derecha entre tarjetas; abajo a "Borrar" (si existe) y luego a "Volver".
            for (int i = 0; i < cards.Count; i++)
            {
                var below = deletes[i] != null && deletes[i].gameObject.activeSelf ? deletes[i] : (Selectable)_back;
                cards[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? cards[i - 1] : null,
                    selectOnRight = i + 1 < cards.Count ? cards[i + 1] : null,
                    selectOnDown = below,
                    selectOnUp = _back
                };
                if (deletes[i] != null)
                    deletes[i].navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnUp = cards[i],
                        selectOnDown = _back,
                        selectOnLeft = PreviousActive(deletes, i, -1),
                        selectOnRight = PreviousActive(deletes, i, 1)
                    };
            }
            _back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = cards[active - 1], selectOnDown = cards[active - 1] };
            _screen.firstSelected = cards[active - 1];
            _screen.LastSelected = null;
        }

        private static Selectable PreviousActive(List<Selectable> list, int i, int dir)
        {
            for (int j = i + dir; j >= 0 && j < list.Count; j += dir)
                if (list[j] != null && list[j].gameObject.activeSelf) return list[j];
            return null;
        }

        private Selectable CreateCard(SlotSummary s, bool active)
        {
            var font = UITheme.Current.bodyFont;
            var root = UIKit.CreateRect($"Slot_{s.slot}", _row);
            root.sizeDelta = CardSize;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var visual = UIKit.CreateRect("Visual", root);
            UIKit.Stretch(visual);
            var glowRt = UIKit.CreateRect("Glow", visual);
            UIKit.Stretch(glowRt, -10f);
            var glow = UIKit.AddImage(glowRt, new Color(MenuButton.FocusGlow.r, MenuButton.FocusGlow.g, MenuButton.FocusGlow.b, 0f), 44f);
            var bodyRt = UIKit.CreateRect("Body", visual);
            UIKit.Stretch(bodyRt);
            Color normal = s.exists ? MenuButton.Normal : EmptyBody;
            var body = UIKit.AddImage(bodyRt, normal, 40f);

            Text(visual, "Title", $"PARTIDA {s.slot}", new Vector2(0f, -22f), 34f, WordRunnerPalette.Pronoun, FontStyles.Bold, UITheme.Current.titleFont);
            if (active)
            {
                var tag = UIKit.CreateRect("ActiveTag", visual);
                UIKit.Place(tag, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 34f));
                UIKit.AddImage(tag, WordRunnerPalette.Correct, 16f);
                var t = UIKit.AddText(UIKit.CreateRect("Text", tag), "EN USO", 20f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, font);
                UIKit.Stretch(t.rectTransform);
            }

            if (s.exists)
            {
                // Personaje elegido en esa partida.
                var def = CharacterCatalog.Instance.Get(s.characterId) ?? CharacterCatalog.Instance.Default;
                var pedestal = UIKit.CreateRect("Pedestal", visual);
                UIKit.Place(pedestal, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(120f, 120f));
                UIKit.AddImage(pedestal, def != null ? new Color(def.accent.r, def.accent.g, def.accent.b, 0.28f) : new Color(1f, 1f, 1f, 0.1f)).sprite = UIKit.Circle;
                if (def != null && def.Preview != null)
                {
                    var prev = UIKit.CreateRect("Preview", visual);
                    UIKit.Place(prev, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -134f), new Vector2(112f, 112f));
                    var img = prev.gameObject.AddComponent<Image>();
                    img.sprite = def.Preview;
                    img.preserveAspect = true;
                }
                var info = Text(visual, "Info",
                    $"Nivel <color={UIKit.Hex(WordRunnerPalette.Pronoun)}>{s.level}</color>   ·   <color={UIKit.Hex(WordRunnerPalette.Warning)}>{s.coins}</color> monedas\n" +
                    $"Inglés: <color={UIKit.Hex(DifficultyHud.TierColor(s.tier))}>{s.tierName}</color>\n" +
                    $"Completados {s.stagesCompleted}   ·   Logros {s.achievements}",
                    new Vector2(0f, -204f), 24f, WordRunnerPalette.Text, FontStyles.Bold, font, height: 110f);
                info.lineSpacing = 8f;
                string when = s.savedAtUtc.HasValue ? s.savedAtUtc.Value.ToLocalTime().ToString("dd/MM/yyyy  HH:mm") : "sin guardar";
                Text(visual, "Saved", $"Guardado: {when}", new Vector2(0f, -320f), 19f, new Color(1f, 1f, 1f, 0.55f), FontStyles.Normal, font, height: 30f);
            }
            else
            {
                var plus = UIKit.CreateRect("Plus", visual);
                UIKit.Place(plus, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(110f, 110f));
                UIKit.AddImage(plus, new Color(1f, 1f, 1f, 0.08f)).sprite = UIKit.Circle;
                Text(plus, "Sign", "+", Vector2.zero, 80f, new Color(1f, 1f, 1f, 0.6f), FontStyles.Bold, UITheme.Current.titleFont, height: 110f, center: true);
                Text(visual, "Empty", "Vacía\nEmpieza desde cero: nivel 1, A1 · Inicial y 0 monedas", new Vector2(0f, -250f), 22f,
                     new Color(1f, 1f, 1f, 0.6f), FontStyles.Normal, font, height: 90f);
            }

            // Acción principal.
            var action = UIKit.CreateRect("Action", visual);
            UIKit.Place(action, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(360f, 52f));
            Color actionColor = !s.exists ? WordRunnerPalette.Warning : active ? WordRunnerPalette.Correct : WordRunnerPalette.Noun;
            UIKit.AddImage(action, actionColor, 24f);
            string label = !s.exists ? "Nueva partida" : active ? "En uso" : "Cargar partida";
            var lt = UIKit.AddText(UIKit.CreateRect("Text", action), label, 26f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, font);
            UIKit.Stretch(lt.rectTransform);

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            root.gameObject.AddComponent<FocusFx>().Setup(visual, glow, body, normal, MenuButton.Focused);
            int slot = s.slot;
            bool exists = s.exists;
            button.onClick.AddListener(() => OnSlotPressed(slot, exists));
            return button;
        }

        private Selectable CreateDelete(int slot, bool exists)
        {
            var b = MenuButton.Create(_deleteRow, "Borrar", () => AskDelete(slot), new Vector2(220f, 56f), 26f);
            b.name = $"Delete_{slot}";
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((slot - 2) * (CardSize.x + 30f), 0f);
            b.gameObject.SetActive(exists);
            return b;
        }

        // ------------------------------------------------------------------
        // Acciones
        // ------------------------------------------------------------------
        private void OnSlotPressed(int slot, bool exists)
        {
            if (exists && slot == SaveSlots.ActiveSlot) { UIAudio.PlayConfirm(); ShowMessage($"Ya estás jugando la Partida {slot}"); return; }
            if (exists)
            {
                SaveSlots.Load(slot);
                UIAudio.PlayConfirm();
                ShowMessage($"Partida {slot} cargada. ¡Pulsa Jugar para continuar!");
            }
            else
            {
                SaveSlots.NewGame(slot);
                UIAudio.PlayLevelUp();
                ShowMessage($"Nueva partida en la ranura {slot}: empiezas desde cero");
            }
            GameEvents.RaiseCoinsChanged(ProgressStore.Current.LoadPlayer().coins); // refresca el nivel y las monedas del menú
            Rebuild();
            FocusFx.Suppress();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(_row.GetChild(_row.childCount - SaveSlots.SlotCount + slot - 1).gameObject);
        }

        private void AskDelete(int slot)
        {
            _pendingDelete = slot;
            _beforeConfirm = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject?.GetComponent<Selectable>();
            _confirmText.text = $"¿Borrar la <color={UIKit.Hex(WordRunnerPalette.Pronoun)}>Partida {slot}</color>?\n" +
                                "Se perderá todo su progreso (nivel, monedas, personajes y logros). No se puede deshacer.";
            _confirm.gameObject.SetActive(true);
            _confirm.SetAsLastSibling();
            FocusFx.Suppress();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(_confirmNo.gameObject); // por defecto: Cancelar
        }

        public void ConfirmDelete()
        {
            int slot = _pendingDelete;
            _confirm.gameObject.SetActive(false);
            if (slot < 1) return;
            SaveSlots.Delete(slot);
            UIAudio.PlayBack();
            ShowMessage($"Partida {slot} borrada");
            GameEvents.RaiseCoinsChanged(ProgressStore.Current.LoadPlayer().coins);
            Rebuild();
            FocusFx.Suppress();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(_screen.firstSelected.gameObject);
            _pendingDelete = 0;
        }

        public void CancelDelete()
        {
            _confirm.gameObject.SetActive(false);
            _pendingDelete = 0;
            FocusFx.Suppress();
            var target = _beforeConfirm != null && _beforeConfirm.gameObject.activeInHierarchy ? _beforeConfirm : _screen.firstSelected;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(target.gameObject);
        }

        private void BuildConfirm(Transform parent)
        {
            _confirm = UIKit.CreateRect("ConfirmDelete", parent);
            UIKit.Stretch(_confirm);
            UIKit.AddImage(_confirm, new Color(0.02f, 0.03f, 0.08f, 0.82f));
            var panel = UIKit.CreateRect("Panel", _confirm);
            UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 360f));
            UIKit.AddImage(panel, WordRunnerPalette.Panel, 40f);
            _confirmText = Text(panel, "Text", "", new Vector2(0f, -40f), 32f, WordRunnerPalette.Text, FontStyles.Bold, UITheme.Current.bodyFont, height: 170f, width: 820f);
            var buttons = UIKit.CreateRect("Buttons", panel);
            UIKit.Place(buttons, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(800f, 90f));
            var h = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 30f;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = false; h.childControlHeight = false;
            h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            _confirmYes = MenuButton.Create(buttons, "Sí, borrar", ConfirmDelete, new Vector2(320f, 80f), 32f);
            _confirmNo = MenuButton.Create(buttons, "Cancelar", CancelDelete, new Vector2(320f, 80f), 32f);
            MenuNav.Horizontal(new List<Selectable> { _confirmYes, _confirmNo });
            _confirm.gameObject.SetActive(false);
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
            yield return new WaitForSecondsRealtime(3.5f);
            _message.text = "";
            _messageRoutine = null;
        }

        private static TextMeshProUGUI Text(RectTransform parent, string name, string text, Vector2 pos, float size, Color color, FontStyles style,
                                            TMP_FontAsset font, float height = 46f, float width = 400f, bool center = false)
        {
            var rt = UIKit.CreateRect(name, parent);
            if (center) UIKit.Stretch(rt);
            else UIKit.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, new Vector2(width, height));
            var t = UIKit.AddText(rt, text, size, color, style, TextAlignmentOptions.Center, font, wrap: true);
            t.richText = true;
            return t;
        }
    }
}
