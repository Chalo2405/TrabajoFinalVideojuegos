// ============================================================================
// Utilidades de las pruebas de interfaz: perfil aislado (no toca las preferencias reales),
// teclado virtual, navegación por eventos y carga de escenas.
// ============================================================================
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Progression;

namespace WordRunner.Tests
{
    public static class UiTestSupport
    {
        private static Keyboard _keyboard;
        private static string _prefix;
        private static InputSettings.BackgroundBehavior _oldBackground;
        private static InputSettings.EditorInputBehaviorInPlayMode _oldEditorBehavior;

        // ---------------- perfil aislado ----------------
        private static string _slotsDir;

        public static void BeginIsolatedProfile()
        {
            _prefix = "wr.test." + System.Guid.NewGuid().ToString("N") + ".";
            OptionsStore.KeyPrefix = _prefix;
            ProgressStore.Current = new PlayerPrefsProgressStore(_prefix);
            // Las partidas (3 ranuras) de las pruebas van a una carpeta temporal: nunca las reales.
            _slotsDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wr_slots_" + System.Guid.NewGuid().ToString("N"));
            SaveSlots.DirectoryOverride = _slotsDir;
            _oldBackground = InputSystem.settings.backgroundBehavior;
            // En batch (y sin la ventana Game enfocada) el Editor descartaría la entrada de teclado.
            _oldEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        public static void EndIsolatedProfile(params string[] levelIds)
        {
            (ProgressStore.Current as PlayerPrefsProgressStore)?.DeleteProfile(levelIds);
            OptionsStore.DeleteProfile();
            PlayerPrefs.DeleteKey(_prefix + "wr.saveSlot");
            SaveSlots.DirectoryOverride = null;
            try { if (System.IO.Directory.Exists(_slotsDir)) System.IO.Directory.Delete(_slotsDir, true); } catch { }
            OptionsStore.KeyPrefix = "";
            ProgressStore.Current = null;
            InputSystem.settings.backgroundBehavior = _oldBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = _oldEditorBehavior;
            if (_keyboard != null) { InputSystem.RemoveDevice(_keyboard); _keyboard = null; }
            Time.timeScale = 1f;
            InputHub.SetGameplayEnabled(true);
        }

        // ---------------- teclado virtual ----------------
        public static Keyboard Keyboard => _keyboard ??= InputSystem.AddDevice<Keyboard>("UiTestKeyboard");

        public static IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(Keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(Keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        // ---------------- escenas ----------------
        public static IEnumerator Load(string sceneName, float timeout = 8f)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
        }

        public static IEnumerator LoadByPath(string assetPath)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(assetPath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
#else
            yield break;
#endif
        }

        // ---------------- UI ----------------
        public static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(c => c.name == name);

        public static string Selected => EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
            ? EventSystem.current.currentSelectedGameObject.name : null;

        /// <summary>Mueve el foco como lo haría el módulo de entrada al pulsar una dirección.</summary>
        public static void Move(MoveDirection direction)
        {
            var system = EventSystem.current;
            var selected = system.currentSelectedGameObject;
            var data = new AxisEventData(system) { moveDir = direction, moveVector = direction switch
            {
                MoveDirection.Up => Vector2.up, MoveDirection.Down => Vector2.down,
                MoveDirection.Left => Vector2.left, _ => Vector2.right
            } };
            ExecuteEvents.Execute(selected, data, ExecuteEvents.moveHandler);
            if (data.selectedObject != null && data.selectedObject != selected) system.SetSelectedGameObject(data.selectedObject);
        }

        public static void Submit(GameObject target) =>
            ExecuteEvents.Execute(target, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }
}
