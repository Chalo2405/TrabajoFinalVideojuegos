// ============================================================================
// RF2 - Definición de un nivel por datos. Crear un nivel nuevo:
//   1) Assets > Create > WordRunner > Level Data
//   2) Rellenar ids de oraciones, puntos de aparición, prefab del mapa y música
//   3) Añadirlo a LevelCatalog (Resources/Levels/LevelCatalog)
// No hace falta tocar código.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.Levels
{
    [CreateAssetMenu(fileName = "Level_XX", menuName = "WordRunner/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Header("Identidad")]
        public string id = "level_01";
        public string displayName = "Nivel 1";
        public CefrLevel cefrLevel = CefrLevel.A1;

        [Header("Oraciones objetivo (ids de sentences.json, en orden)")]
        public List<string> sentenceIds = new();

        [Header("Palabras en el mundo")]
        [Tooltip("Posiciones (mundo) donde pueden aparecer palabras. Se barajan en cada oración.")]
        public Vector2[] spawnPoints = new Vector2[0];
        [Tooltip("Cuántos distractores se mezclan con las palabras correctas en cada oración.")]
        [Min(0)] public int distractorCount = 2;

        [Header("Contenido")]
        [Tooltip("Prefab con el Grid/Tilemap, decoración, luces, puerta, checkpoints, obstáculos (componente LevelMap en la raíz).")]
        public GameObject tilemapPrefab;
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.5f;

        [Header("Estrellas")]
        [Tooltip("Tiempo objetivo en segundos para obtener 3 estrellas.")]
        public float parTimeSeconds = 120f;
        [Tooltip("Errores máximos permitidos para 3 estrellas.")]
        public int maxMistakesFor3Stars = 0;
        [Tooltip("Errores máximos permitidos para 2 estrellas.")]
        public int maxMistakesFor2Stars = 2;
    }
}
