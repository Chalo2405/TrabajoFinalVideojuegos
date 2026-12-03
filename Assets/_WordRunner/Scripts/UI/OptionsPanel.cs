// ============================================================================
// RF14 - Pantalla de opciones (la usan el menú principal y el de pausa):
// volumen de música, efectos y voz, pantalla completa y resolución.
// Los cambios se guardan al instante en PlayerPrefs (OptionsStore).
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class OptionsPanel
    {
        /// <summary>Construye la pantalla bajo 'parent'. 'onBack' se ejecuta con el botón Volver.</summary>
        public static MenuScreen Build(Transform parent, UnityEngine.Events.UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, "Opciones", "Opciones", out var content);

            var items = new List<Selectable>
            {
                MenuWidgets.CreateSlider(content, "Música", OptionsStore.MusicVolume, v => OptionsStore.MusicVolume = v),
                MenuWidgets.CreateSlider(content, "Efectos", OptionsStore.SfxVolume, v => OptionsStore.SfxVolume = v),
                MenuWidgets.CreateSlider(content, "Voz", OptionsStore.VoiceVolume, v => OptionsStore.VoiceVolume = v),
                MenuWidgets.CreateToggle(content, "Pantalla completa", OptionsStore.Fullscreen, v => OptionsStore.Fullscreen = v)
            };

            var resolutions = OptionsStore.AvailableResolutions();
            string current = OptionsStore.ResolutionName;
            int index = resolutions.FindIndex(r => OptionsStore.Name(r) == current);
            if (index < 0) index = resolutions.FindIndex(r => r.x == Screen.width && r.y == Screen.height);
            if (index < 0) index = resolutions.Count - 1;
            items.Add(MenuWidgets.CreateSpinner(content, "Resolución", resolutions.Select(OptionsStore.Name).ToArray(), index,
                i => OptionsStore.ResolutionName = OptionsStore.Name(resolutions[i])));

            var back = MenuButton.Create(content, "Volver", () => { OptionsStore.Save(); onBack?.Invoke(); }, new Vector2(420f, 84f));
            items.Add(back);

            MenuNav.Vertical(items);
            screen.firstSelected = items[0];
            return screen;
        }
    }
}
