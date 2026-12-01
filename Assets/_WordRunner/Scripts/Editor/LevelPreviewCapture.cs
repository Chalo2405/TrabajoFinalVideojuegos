// ============================================================================
// Herramienta: renderiza una vista previa de cada nivel a PNG (con luces 2D y
// post-procesado), útil para documentación y para revisar el arte sin Play.
//   Menú: WordRunner > Capturar vista previa de niveles
//   Batch: -executeMethod WordRunner.EditorTools.LevelPreviewCapture.BatchCapture -previewOut <carpeta>
// ============================================================================
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Words;
using Object = UnityEngine.Object;

namespace WordRunner.EditorTools
{
    public static class LevelPreviewCapture
    {
        [MenuItem("WordRunner/Capturar vista previa de niveles", priority = 41)]
        public static void CaptureMenu() => CaptureAll("Screenshots");

        public static void BatchCapture()
        {
            string outDir = "Screenshots";
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-previewOut");
            if (i >= 0 && i + 1 < args.Length) outDir = args[i + 1];
            try { CaptureAll(outDir); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureAll(string outDir)
        {
            Directory.CreateDirectory(outDir);
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>($"{BuilderUtil.ResourcesLevels}/LevelCatalog.asset");
            var words = WordCatalog.LoadFromResources();
            foreach (var level in catalog.levels)
            {
                var first = words.GetSentence(level.sentenceIds[0]);
                // Tres encuadres por nivel: inicio, centro y final.
                var poly = (PolygonCollider2D)level.tilemapPrefab.GetComponent<LevelMap>().cameraBounds;
                float w = 0f;
                foreach (var p in poly.points) w = Mathf.Max(w, p.x);
                Capture(level, first, words, new Vector2(10f, 6.5f), Path.Combine(outDir, $"{level.id}_a.png"));
                Capture(level, first, words, new Vector2(w * 0.45f, 6.5f), Path.Combine(outDir, $"{level.id}_b.png"));
                Capture(level, first, words, new Vector2(w - 12f, 6.5f), Path.Combine(outDir, $"{level.id}_c.png"));
            }
            Debug.Log($"[Preview] Capturas guardadas en {Path.GetFullPath(outDir)}");
        }

        private static void Capture(LevelData level, SentenceEntry sentence, WordCatalog words, Vector2 camPos, string file)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var map = (GameObject)PrefabUtility.InstantiatePrefab(level.tilemapPrefab);
            var lm = map.GetComponent<LevelMap>();

            // Parallax: colocar las capas como lo haría ParallaxLayer con la cámara en camPos.
            foreach (var layer in map.GetComponentsInChildren<ParallaxLayer>())
            {
                var so = new SerializedObject(layer);
                float fx = so.FindProperty("factorX").floatValue, fy = so.FindProperty("factorY").floatValue;
                Vector2 refCam = so.FindProperty("referenceCameraPosition").vector2Value;
                Vector2 d = camPos - refCam;
                layer.transform.position += new Vector3(d.x * fx, d.y * fy, 0f);
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{BuilderUtil.Prefabs}/Player.prefab"));
            player.transform.position = new Vector3(camPos.x - 3f, FindGround(lm, camPos.x - 3f), 0f);

            // Palabras de ejemplo en los puntos de aparición (oración + distractores).
            var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BuilderUtil.Prefabs}/WordPickup.prefab");
            var ids = new System.Collections.Generic.List<string>(sentence.wordIds);
            ids.AddRange(sentence.distractorIds);
            for (int i = 0; i < level.spawnPoints.Length && i < ids.Count * 2; i++)
            {
                var entry = words.GetWord(ids[i % ids.Count]);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab);
                go.transform.position = level.spawnPoints[i];
                var label = go.GetComponentInChildren<TextMeshPro>();
                label.text = entry.text;
                label.color = WordRunnerPalette.ForPos(entry.pos);
                label.ForceMeshUpdate();
                Vector2 pref = label.GetPreferredValues(entry.text);
                var bubble = go.transform.Find("Visual/Bubble").GetComponent<SpriteRenderer>();
                bubble.size = new Vector2(Mathf.Max(pref.x, 0.6f) + 0.5f, Mathf.Max(pref.y, 0.5f) + 0.35f);
                var glow = go.GetComponentInChildren<Light2D>();
                glow.color = WordRunnerPalette.ForPos(entry.pos);
            }

            // Cámara + volumen como en Gameplay.
            var camGo = new GameObject("Cam");
            camGo.transform.position = new Vector3(camPos.x, camPos.y, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WordRunnerPalette.SkyTop;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var volGo = new GameObject("Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{BuilderUtil.Settings}/PP_Gameplay.asset");

            if (Environment.GetCommandLineArgs().Contains("-previewNoLights"))
                foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None)) l.enabled = false;

            // Fuera de Play no corre el player loop: forzamos que cada Light2D construya su malla
            // (lo hace normalmente en LateUpdate) para que las luces puntuales salgan en la captura.
            var lateUpdate = typeof(Light2D).GetMethod("LateUpdate",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                lateUpdate?.Invoke(l, null);

            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release();
        }

        private static float FindGround(LevelMap map, float x)
        {
            var hit = Physics2D.Raycast(new Vector2(x, 20f), Vector2.down, 40f, 1 << BuilderUtil.GroundLayer);
            return hit.collider != null ? hit.point.y : 3f;
        }
    }
}
