// ============================================================================
// Guarda los recursos reutilizables de la interfaz (menú WordRunner > UI):
//   7. Guardar sprites y prefabs de UI
//        - Resources/UI/Sprites : rectángulo redondeado (9-slice), círculo, anillo, estrella y
//          triángulo como PNG (los prefabs los referencian).
//        - Prefabs/UI           : MenuButton, SliderRow, ToggleRow, SpinnerRow, LevelCard, WordChip.
//        - Los enlaza en Resources/UI/UITheme (el código los instancia desde ahí).
//   9. Crear fuente TMP de Fredoka
//        - Art/Fonts/Fredoka-Bold.ttf  ->  Fredoka-Bold SDF (TMP Font Asset) y UITheme.titleFont.
// Son idempotentes y conservan los GUID: se pueden repetir sin romper los enlaces.
// ============================================================================
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using WordRunner.UI;

namespace WordRunner.EditorTools
{
    public static class UIAssetBuilder
    {
        public const string SpritesFolder = BuilderUtil.Root + "/Resources/UI/Sprites";
        public const string PrefabsFolder = BuilderUtil.Prefabs + "/UI";
        public const string FontFolder = BuilderUtil.Root + "/Art/Fonts";
        public const string FredokaTtf = FontFolder + "/Fredoka-Bold.ttf";
        public const string FredokaAsset = FontFolder + "/Fredoka-Bold SDF.asset";
        private const string ThemePath = BuilderUtil.Root + "/Resources/UI/UITheme.asset";

        [MenuItem("WordRunner/UI/7. Guardar sprites y prefabs de UI", priority = 66)]
        public static void SaveSpritesAndPrefabsMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SaveSpritesAndPrefabs();
        }

        [MenuItem("WordRunner/UI/9. Crear fuente TMP de Fredoka", priority = 68)]
        public static void CreateFredokaMenu() => CreateFredokaFontAsset();

        public static void SaveSpritesAndPrefabs()
        {
            MenuProgressionBuilder.CreateAssets();          // UITheme y ProgressionConfig si faltan
            SaveSprites();
            SavePrefabs();
        }

        // =====================================================================
        // Sprites
        // =====================================================================
        public static void SaveSprites()
        {
            BuilderUtil.EnsureFolder(SpritesFolder);
            foreach (var name in UIKit.BuiltinSpriteNames)
            {
                string path = $"{SpritesFolder}/{name}.png";
                if (!File.Exists(path))
                {
                    var sprite = UIKit.BuildBuiltin(name);
                    File.WriteAllBytes(path, sprite.texture.EncodeToPNG());
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (name == "ui_rounded") importer.spriteBorder = new Vector4(24f, 24f, 24f, 24f); // esquinas de 24 px
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            UIKit.ResetCache(); // a partir de aquí UIKit usa los PNG guardados
        }

        // =====================================================================
        // Prefabs
        // =====================================================================
        public static void SavePrefabs()
        {
            BuilderUtil.EnsureFolder(PrefabsFolder);
            if (AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath) == null) { Debug.LogError("[UI] Falta el UITheme: ejecuta WordRunner > UI > 6."); return; }

            // Los prefabs se arman bajo un Canvas temporal y se guardan sin él.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var canvas = UIKit.CreateCanvas("Temp", 0);

            Save("menuButtonPrefab", MenuButton.BuildHierarchy(canvas.transform).gameObject, "MenuButton");
            Save("sliderRowPrefab", MenuWidgets.BuildSliderRow(canvas.transform).gameObject, "SliderRow");
            Save("toggleRowPrefab", MenuWidgets.BuildToggleRow(canvas.transform).gameObject, "ToggleRow");
            Save("spinnerRowPrefab", MenuWidgets.BuildSpinnerRow(canvas.transform).gameObject, "SpinnerRow");
            Save("levelCardPrefab", LevelSelectScreen.BuildCardHierarchy(canvas.transform).gameObject, "LevelCard");
            Save("wordChipPrefab", WordChip.BuildHierarchy(canvas.transform).gameObject, "WordChip");

            AssetDatabase.SaveAssets();
            Object.DestroyImmediate(canvas.gameObject);
            Debug.Log($"[UI] Prefabs guardados en {PrefabsFolder} y enlazados en el UITheme.");
        }

        private static void Save(string themeField, GameObject instance, string prefabName)
        {
            string path = $"{PrefabsFolder}/{prefabName}.prefab";
            instance.name = prefabName;
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path); // si existe, conserva el GUID
            Object.DestroyImmediate(instance);

            // El tema se vuelve a cargar: al crear la escena temporal Unity descarga los assets sin usar.
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            BuilderUtil.SetField(theme, themeField, prefab);
            EditorUtility.SetDirty(theme);
        }

        // =====================================================================
        // Fuente Fredoka para TextMeshPro
        // =====================================================================
        public static void CreateFredokaFontAsset()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FredokaTtf);
            if (font == null) { Debug.LogError($"[UI] Falta {FredokaTtf} (Fredoka Bold, OFL)."); return; }

            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FredokaAsset);
            if (asset == null)
            {
                asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                asset.name = "Fredoka-Bold SDF";
                AssetDatabase.CreateAsset(asset, FredokaAsset);
                asset.atlasTextures[0].name = "Fredoka-Bold Atlas";
                asset.material.name = "Fredoka-Bold Material";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            // Letras, cifras y signos del español (el atlas dinámico añade el resto cuando haga falta).
            string characters = " !\"#%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
                                "ÁÉÍÓÚÜÑáéíóúüñ¡¿«»…·★";
            asset.TryAddCharacters(characters, out string missing);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            if (theme != null)
            {
                BuilderUtil.SetField(theme, "titleFont", asset);
                EditorUtility.SetDirty(theme);
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[UI] Fuente Fredoka lista: {FredokaAsset}" + (string.IsNullOrEmpty(missing) ? "" : $" (sin glifo: {missing})"));
        }
    }
}
