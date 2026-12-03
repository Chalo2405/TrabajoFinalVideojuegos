// ============================================================================
// RF14 - Controles de las opciones con foco visible y navegación por teclado/mando:
//   Slider (izquierda/derecha cambian el valor), Toggle y Spinner (lista de valores).
// ============================================================================
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class MenuWidgets
    {
        private static readonly Vector2 RowSize = new Vector2(1000f, 84f);

        /// <summary>Fila base: fondo redondeado, etiqueta a la izquierda y foco visible.</summary>
        private static RectTransform Row(Transform parent, string name, string label, out Image body, out FocusFx fx)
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
            body = UIKit.AddImage(bodyRt, MenuButton.Normal, 26f);

            var labelRt = UIKit.CreateRect("Label", visual);
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(0.4f, 1f);
            labelRt.offsetMin = new Vector2(28f, 0f);
            labelRt.offsetMax = Vector2.zero;
            UIKit.AddText(labelRt, label, 34f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, UITheme.Current.bodyFont);

            fx = root.gameObject.AddComponent<FocusFx>();
            fx.Setup(visual, glow, body, MenuButton.Normal, MenuButton.Focused);
            return root;
        }

        /// <summary>Slider 0..1 con porcentaje. Izquierda/derecha lo mueven; arriba/abajo cambian de fila.</summary>
        public static Slider CreateSlider(Transform parent, string label, float value, Action<float> onChanged)
        {
            var root = Row(parent, label, label, out _, out _);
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
            var valueText = UIKit.AddText(valueRt, "", 28f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Midline, UITheme.Current.bodyFont);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.SetValueWithoutNotify(Mathf.Clamp01(value));
            valueText.text = $"{Mathf.RoundToInt(slider.value * 100f)}%";
            slider.onValueChanged.AddListener(v =>
            {
                valueText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                onChanged?.Invoke(v);
            });
            return slider;
        }

        /// <summary>Interruptor (pantalla completa). Confirmar lo conmuta.</summary>
        public static Toggle CreateToggle(Transform parent, string label, bool value, Action<bool> onChanged)
        {
            var root = Row(parent, label, label, out _, out _);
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
            toggle.SetIsOnWithoutNotify(value);
            checkImage.enabled = value;
            toggle.onValueChanged.AddListener(v =>
            {
                UIAudio.PlayConfirm();
                onChanged?.Invoke(v);
            });
            return toggle;
        }

        /// <summary>Selector de lista (resolución).</summary>
        public static MenuSpinner CreateSpinner(Transform parent, string label, string[] options, int index, Action<int> onChanged)
        {
            var root = Row(parent, label, label, out _, out _);
            var visual = (RectTransform)root.Find("Visual");

            var valueRt = UIKit.CreateRect("Value", visual);
            valueRt.anchorMin = new Vector2(0.42f, 0f);
            valueRt.anchorMax = new Vector2(1f, 1f);
            valueRt.offsetMin = Vector2.zero;
            valueRt.offsetMax = new Vector2(-20f, 0f);
            var valueText = UIKit.AddText(valueRt, "", 32f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Midline, UITheme.Current.bodyFont);

            var spinner = root.gameObject.AddComponent<MenuSpinner>();
            spinner.transition = Selectable.Transition.None;
            spinner.targetGraphic = root.GetComponent<Image>();
            spinner.Init(valueText, options, index);
            if (onChanged != null) spinner.Changed += onChanged;
            return spinner;
        }
    }
}
