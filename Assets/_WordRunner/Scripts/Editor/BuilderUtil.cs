// ============================================================================
// Utilidades compartidas por los constructores automáticos del Editor.
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEngine;

namespace WordRunner.EditorTools
{
    internal static class BuilderUtil
    {
        public const string Root = "Assets/_WordRunner";
        public const string ArtGenerated = Root + "/Art/Generated";
        public const string AudioGenerated = Root + "/Audio/Generated";
        public const string Prefabs = Root + "/Prefabs";
        public const string Scenes = Root + "/Scenes";
        public const string LevelsData = Root + "/Data/Levels";
        public const string Settings = Root + "/Settings";
        public const string Animation = Root + "/Art/Animation";
        public const string Tiles = Root + "/Art/Tiles";
        public const string ResourcesLevels = Root + "/Resources/Levels";

        // Capas del proyecto (se crean en ProjectSetup).
        public const int GroundLayer = 6;
        public const int PlayerLayer = 7;
        public const int PickupLayer = 8;
        public const int HazardLayer = 9;
        public const int CameraBoundsLayer = 10;

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Asigna un campo serializado (aunque sea privado) por nombre.</summary>
        public static void SetField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[Builder] {target.GetType().Name} no tiene el campo '{field}'"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[Builder] {target.GetType().Name} no tiene el campo '{field}'"); return; }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[Builder] {target.GetType().Name} no tiene el campo '{field}'"); return; }
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetVector2(Object target, string field, Vector2 value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[Builder] {target.GetType().Name} no tiene el campo '{field}'"); return; }
            prop.vector2Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static GameObject Child(GameObject parent, string name, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.layer = parent.layer;
            return go;
        }

        public static T LoadAsset<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Debug.LogWarning($"[Builder] No se encontró {path}");
            return a;
        }

        public static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtGenerated}/{name}.png");
        public static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioGenerated}/{name}.wav");

        public static GameObject SavePrefab(GameObject go, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static T CreateOrReplaceAsset<T>(T asset, string path) where T : Object
        {
            EnsureFolder(Path.GetDirectoryName(path));
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
