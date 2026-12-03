// ============================================================================
// Pruebas de los recursos de interfaz guardados en disco: tema, fuente Fredoka, sprites, prefabs
// y escenas (Build Settings y contenido de Gameplay). Detectan si algo no se guardó.
// ============================================================================
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WordRunner.Levels;
using WordRunner.Progression;
using WordRunner.UI;

namespace WordRunner.Tests
{
    public class UiAssetsTests
    {
        private const string Root = "Assets/_WordRunner";

        [Test]
        public void Theme_HasFredokaTitleFont_Prefabs_AndSounds()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>($"{Root}/Resources/UI/UITheme.asset");
            Assert.IsNotNull(theme, "Falta Resources/UI/UITheme.asset");
            Assert.IsNotNull(theme.titleFont, "titleFont sin asignar");
            StringAssert.Contains("Fredoka", theme.titleFont.name);
            Assert.IsNotNull(theme.titleFont.sourceFontFile, "El asset TMP debe apuntar al TTF de Fredoka");
            StringAssert.Contains("Fredoka", theme.titleFont.sourceFontFile.name);
            foreach (var prefab in new[] { theme.menuButtonPrefab, theme.sliderRowPrefab, theme.toggleRowPrefab,
                                           theme.spinnerRowPrefab, theme.levelCardPrefab, theme.wordChipPrefab })
                Assert.IsNotNull(prefab, "Falta un prefab de UI enlazado en el UITheme");
            foreach (var clip in new[] { theme.moveClip, theme.confirmClip, theme.backClip, theme.starClip, theme.coinClip, theme.levelUpClip })
                Assert.IsNotNull(clip, "Falta un sonido de UI en el UITheme");
        }

        [Test]
        public void Fredoka_LicenseAndSourceFontAreInTheProject()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Art/Fonts/Fredoka-Bold.ttf"));
            Assert.IsTrue(System.IO.File.ReadAllText($"{Root}/Art/Fonts/OFL-Fredoka.txt").Contains("SIL OPEN FONT LICENSE"));
        }

        [Test]
        public void UiPrefabs_ReferenceSavedSprites_NotRuntimeOnes()
        {
            foreach (var name in new[] { "MenuButton", "SliderRow", "ToggleRow", "SpinnerRow", "LevelCard", "WordChip" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/UI/{name}.prefab");
                Assert.IsNotNull(prefab, name);
                var images = prefab.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i => i.sprite == null && i.name != "Hit").ToList();
                // Solo la raíz transparente de los botones/tarjetas no necesita sprite; el resto sí lo tiene
                // (si no, en el juego se verían cuadrados).
                Assert.IsFalse(images.Any(i => i.transform != prefab.transform && i.type == UnityEngine.UI.Image.Type.Sliced),
                    $"{name}: hay Images redondeadas sin sprite");
                foreach (var image in prefab.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i => i.sprite != null))
                    Assert.IsTrue(AssetDatabase.Contains(image.sprite), $"{name}: sprite que no es un asset ({image.sprite.name})");
            }
        }

        [Test]
        public void ProgressionConfig_AssetExists_WithPositiveValues()
        {
            var config = AssetDatabase.LoadAssetAtPath<ProgressionConfig>($"{Root}/Resources/Progression/ProgressionConfig.asset");
            Assert.IsNotNull(config);
            Assert.Greater(config.xpPerCorrectSentence, 0);
            Assert.Greater(config.xpPerStar, 0);
            Assert.Greater(config.coinsPerCorrectSentence, 0);
            Assert.Greater(config.coinsPerLevel, 0);
            Assert.Greater(config.xpGrowth, 1f);
        }

        [Test]
        public void BuildSettings_ListBootstrapFirst_ThenMenuAndGameplay()
        {
            var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)).ToList();
            Assert.AreEqual("Bootstrap", paths[0]);
            CollectionAssert.IsSubsetOf(new[] { "Bootstrap", "MainMenu", "Gameplay" }, paths);
        }

        [TestCase("Bootstrap")]
        [TestCase("Gameplay")]
        [TestCase("MainMenu")]
        [TestCase("UI_Feedback_Test")]
        [TestCase("Progression_Test")]
        public void Scene_ExistsOnDisk(string scene) =>
            Assert.IsTrue(System.IO.File.Exists($"{Root}/Scenes/{scene}.unity"), scene);

        [Test]
        public void SavedGameplayScene_KeepsTheGameAndHasTheNewComponents()
        {
            var scene = EditorSceneManager.OpenScene($"{Root}/Scenes/Gameplay.unity", OpenSceneMode.Additive);
            try
            {
                T One<T>() where T : Object
                {
                    var all = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(o => ((Component)(object)o).gameObject.scene == scene).ToArray();
                    Assert.AreEqual(1, all.Length, typeof(T).Name);
                    return all[0];
                }
                One<GameManager>(); One<LevelLoader>(); One<WordRunner.Words.SentenceBuilder>(); One<WordRunner.Player.PlayerController>();
                One<SentenceHUD>(); One<FeedbackManager>(); One<ProgressionManager>(); One<XPHud>();
                One<LevelUpBanner>(); One<LevelCompleteScreen>(); One<PauseMenu>();
                Assert.AreEqual(0, Object.FindObjectsByType<DebugHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(d => d.gameObject.scene == scene), "DebugHUD retirado");
                Assert.AreEqual(0, Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(e => e.gameObject.scene == scene),
                    "El EventSystem lo crea el código en ejecución (así nunca se duplica)");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
