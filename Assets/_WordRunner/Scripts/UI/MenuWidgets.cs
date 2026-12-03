// ============================================================================
// RF14 - Controles de las opciones con foco visible y navegación por teclado/mando:
//   Slider (izquierda/derecha cambian el valor), Toggle y Spinner (lista de valores).
// Cada Create... instancia el prefab del UITheme (Prefabs/UI) y, si falta, construye la
// misma jerarquía con BuildSliderRow / BuildToggleRow / BuildSpinnerRow.
// ============================================================================
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class MenuWidgets
    {
        private static readonly Vector2 RowSize = new Vector2(1000f, 84f);

        // ------------------------------------------------------------------
        // Fila base: fondo redondeado, etiqueta a la izquierda y foco visible
        // ------------------------------------------------------------------
        private static RectTransform BuildRow(Transform parent, string name)
        {
            var root = UIKit.CreateRect($"Row_{name}", parent);
            root.sizeDelta = RowSize;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var visual = UIKit.CreateRect("Visual", root);
            UIKit.Stretch(visual);
            var glowRt = UIKit.CreateRect("Glow", visual);
            UIKit.Stretch(glowRt, -8f);
            var glow = UIKit.AddImage(glowRt, new Color(MenuButton.FocusGlow.r, MenuButton.FocusGlow.g, MenuButton.FocusGlow.b, 0f), 30f);
            var bodyRt = UIKit.CreateRect("Body", visual);
            UIKit.Stretch(bodyRt);
            var body = UIKit.AddImage(bodyRt, MenuButton.Normal, 26f);

            var labelRt = UIKit.CreateRect("Label", visual);
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(0.4f, 1f);
            labelRt.offsetMin = new Vector2(28f, 0f);
            labelRt.offsetMax = Vector2.zero;
            UIKit.AddText(labelRt, name, 34f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);

            root.gameObject.AddComponent<FocusFx>().Setup(visual, glow, body, MenuButton.Normal, MenuButton.Focused);
            return root;
        }

        private static RectTransform Instantiate(GameObject prefab, Transform parent, string name, string label)
        {
            var root = (RectTransform)UnityEngine.Object.Instantiate(prefab, parent).transform;
            root.name = $"Row_{name}";
            var text = root.Find("Visual/Label").GetComponent<TextMeshProUGUI>();
            text.text = label;
            if (UITheme.Current.bodyFont != null) text.font = UITheme.Current.bodyFont;
            return root;
        }

        private static void ApplyFont(TextMeshProUGUI text)
        {
            if (UITheme.Current.bodyFont != null) text.font = UITheme.Current.bodyFont;
        }

        // ------------------------------------------------------------------
        // Slider
        // ------------------------------------------------------------------
        public static RectTransform BuildSliderRow(Transform parent)
        {
            var root = BuildRow(parent, "Slider");
            var visual = (RectTransform)root.Find("Visual");

            // Pista y relleno a la derecha de la etiqueta.
            var area = UIKit.CreateRect("TrackArea", visual);
            area.anchorMin = new Vector2(0.42f, 0.5f);
            area.anchorMax = new Vector2(0.88f, 0.5f);
            area.offsetMin = new Vector2(0f, -10f);
            area.offsetMax = new Vector2(0f, 10f);
            UIKit.AddImage(area, new Color(1f, 1f, 1f, 0.15f), 10f);

            var fill = UIKit.CreateRect("Fill", area);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            UIKit.AddImage(fill, WordRunnerPalette.Correct, 10f);

            var handleArea = UIKit.CreateRect("HandleArea", area);
            UIKit.Stretch(handleArea);
            var handle = UIKit.CreateRect("Handle", handleArea);
            handle.sizeDelta = new Vector2(34f, 34f);
            var handleImage = UIKit.AddImage(handle, WordRunnerPalette.Text);
            handleImage.sprite = UIKit.Circle;

            var valueRt = UIKit.CreateRect("Value", visual);
            valueRt.anchorMin = new Vector2(0.9f, 0f);
            valueRt.anchorMax = new Vector2(1f, 1f);
            valueRt.offsetMin = Vector2.zero;
            valueRt.offsetMax = new Vector2(-10f, 0f);
            UIKit.AddText(valueRt, "0%", 28f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Midline);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            return root;
        }

        /// <summary>Slider 0..1 con porcentaje. Izquierda/derecha lo mueven; arriba/abajo cambian de fila.</summary>
        public static Slider CreateSlider(Transform parent, string label, float value, Action<float> onChanged)
        {
            var prefab = UITheme.Current.sliderRowPrefab;
            RectTransform root;
            if (prefab != null) root = Instantiate(prefab, parent, label, label);
            else
            {
                root = BuildSliderRow(parent);
                root.name = $"Row_{label}";
                root.Find("Visual/Label").GetComponent<TextMeshProUGUI>().text = label;
                ApplyFont(root.Find("Visual/Label").GetComponent<TextMeshProUGUI>());
            }

            var valueText = root.Find("Visual/Value").GetComponent<TextMeshProUGUI>();
            ApplyFont(valueText);
            var slider = root.GetComponent<Slider>();
            slider.onValueChanged.RemoveAllListeners();
            slider.SetValueWithoutNotify(Mathf.Clamp01(value));
            valueText.text = $"{Mathf.RoundToInt(slider.value * 100f)}%";
            slider.onValueChanged.AddListener(v =>
            {
                valueText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                onChanged?.Invoke(v);
            });
            return slider;
        }

        // ------------------------------------------------------------------
        // Toggle
        // ------------------------------------------------------------------
        public static RectTransform BuildToggleRow(Transform parent)
        {
            var root = BuildRow(parent, "Toggle");
            var visual = (RectTransform)root.Find("Visual");

            var box = UIKit.CreateRect("Box", visual);
            UIKit.Place(box, new Vector2(0.88f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
            UIKit.AddImage(box, new Color(1f, 1f, 1f, 0.18f), 12f);
            var check = UIKit.CreateRect("Check", box);
            UIKit.Stretch(check, 8f);
            var checkImage = UIKit.AddImage(check, WordRunnerPalette.Correct, 8f);

            var toggle = root.gameObject.AddComponent<Toggle>();
            toggle.transition = Selectable.Transition.None;
            toggle.targetGraphic = root.GetComponent<Image>();
            toggle.graphic = checkImage;
            return root;
        }

        /// <summary>Interruptor (pantalla completa). Confirmar lo conmuta.</summary>
        public static Toggle CreateToggle(Transform parent, string label, bool value, Action<bool> onChanged)
        {
            var prefab = UITheme.Current.toggleRowPrefab;
            RectTransform root;
            if (prefab != null) root = Instantiate(prefab, parent, label, label);
            else
            {
                root = BuildToggleRow(parent);
                root.name = $"Row_{label}";
                root.Find("Visual/Label").GetComponent<TextMeshProUGUI>().text = label;
                ApplyFont(root.Find("Visual/Label").GetComponent<TextMeshProUGUI>());
            }

            var toggle = root.GetComponent<Toggle>();
            toggle.onValueChanged.RemoveAllListeners();
            toggle.SetIsOnWithoutNotify(value);
            if (toggle.graphic != null) toggle.graphic.enabled = value;
            toggle.onValueChanged.AddListener(v =>
            {
                UIAudio.PlayConfirm();
                onChanged?.Invoke(v);
            });
            return toggle;
        }

        // ------------------------------------------------------------------
        // Spinner
        // ------------------------------------------------------------------
        public static RectTransform BuildSpinnerRow(Transform parent)
        {
            var root = BuildRow(parent, "Spinner");
            var visual = (RectTransform)root.Find("Visual");

            var valueRt = UIKit.CreateRect("Value", visual);
            valueRt.anchorMin = new Vector2(0.42f, 0f);
            valueRt.anchorMax = new Vector2(1f, 1f);
            valueRt.offsetMin = Vector2.zero;
            valueRt.offsetMax = new Vector2(-20f, 0f);
            UIKit.AddText(valueRt, "", 32f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Midline);

            var spinner = root.gameObject.AddComponent<MenuSpinner>();
            spinner.transition = Selectable.Transition.None;
            spinner.targetGraphic = root.GetComponent<Image>();
            return root;
        }

        /// <summary>Selector de lista (resolución).</summary>
        public static MenuSpinner CreateSpinner(Transform parent, string label, string[] options, int index, Action<int> onChanged)
        {
            var prefab = UITheme.Current.spinnerRowPrefab;
            RectTransform root;
            if (prefab != null) root = Instantiate(prefab, parent, label, label);
            else
            {
                root = BuildSpinnerRow(parent);
                root.name = $"Row_{label}";
                root.Find("Visual/Label").GetComponent<TextMeshProUGUI>().text = label;
                ApplyFont(root.Find("Visual/Label").GetComponent<TextMeshProUGUI>());
            }

            var valueText = root.Find("Visual/Value").GetComponent<TextMeshProUGUI>();
            ApplyFont(valueText);
            var spinner = root.GetComponent<MenuSpinner>();
            spinner.ClearListeners();
            spinner.Init(valueText, options, index);
            if (onChanged != null) spinner.Changed += onChanged;
            return spinner;
        }
    }
}
