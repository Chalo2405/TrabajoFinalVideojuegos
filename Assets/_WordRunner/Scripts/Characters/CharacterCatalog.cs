// ============================================================================
// Tienda - Catálogo de personajes (Resources/Characters/CharacterCatalog.asset).
// Cada personaje tiene un nivel de jugador mínimo (XP) y un precio en monedas:
// para comprarlo hacen falta LAS DOS cosas. Sus 8 fotogramas siguen el mismo orden
// que las animaciones del jugador, así CharacterSkin puede cambiar la apariencia
// sin tocar el Animator. Lo genera el editor (WordRunner > Personajes).
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WordRunner.Characters
{
    [Serializable]
    public class CharacterDefinition
    {
        public string id;
        public string nameEs;
        [TextArea] public string description;
        [Min(1)] public int requiredLevel = 1;
        [Min(0)] public int price;
        public Color accent = Color.white;
        /// <summary>idle_0, idle_1, run_0, run_1, jump, fall, land, hurt.</summary>
        public Sprite[] frames = new Sprite[CharacterCatalog.FrameCount];

        public Sprite Preview => frames != null && frames.Length > 0 ? frames[0] : null;
        public bool IsFree => price <= 0 && requiredLevel <= 1;
    }

    [CreateAssetMenu(fileName = "CharacterCatalog", menuName = "WordRunner/Character Catalog")]
    public class CharacterCatalog : ScriptableObject
    {
        public const string ResourcePath = "Characters/CharacterCatalog";
        public const string DefaultId = "blob";
        public const int FrameCount = 8;
        public static readonly string[] FrameNames = { "idle_0", "idle_1", "run_0", "run_1", "jump", "fall", "land", "hurt" };

        public List<CharacterDefinition> characters = new();

        public CharacterDefinition Get(string id) => characters.FirstOrDefault(c => c.id == id);
        public CharacterDefinition Default => Get(DefaultId) ?? characters.FirstOrDefault();

        private static CharacterCatalog _instance;
        public static CharacterCatalog Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<CharacterCatalog>(ResourcePath);
                    if (_instance == null)
                    {
                        Debug.LogWarning($"[Personajes] Falta Resources/{ResourcePath}.asset (WordRunner > Personajes).");
                        _instance = CreateInstance<CharacterCatalog>();
                    }
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;
    }

    /// <summary>Lo que se guarda de la tienda: personajes comprados y el que se usa.</summary>
    [Serializable]
    public class CharacterSaveData
    {
        public List<string> owned = new() { CharacterCatalog.DefaultId };
        public string selected = CharacterCatalog.DefaultId;

        public CharacterSaveData Sanitize()
        {
            owned ??= new List<string>();
            if (!owned.Contains(CharacterCatalog.DefaultId)) owned.Insert(0, CharacterCatalog.DefaultId);
            if (string.IsNullOrEmpty(selected) || !owned.Contains(selected)) selected = CharacterCatalog.DefaultId;
            return this;
        }
    }
}
