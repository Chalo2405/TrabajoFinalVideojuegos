// ============================================================================
// Tienda - Cambia la apariencia del jugador por el personaje elegido.
// El Animator del jugador sigue usando sus clips (Idle, Run, Jump, Fall, Land, Hurt);
// en LateUpdate (después del Animator) se sustituye cada fotograma base por el
// fotograma equivalente del personaje elegido. Así un solo Animator sirve para todos.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Progression;

namespace WordRunner.Characters
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class CharacterSkin : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Dictionary<Sprite, Sprite> _map;

        public string CurrentId { get; private set; } = CharacterCatalog.DefaultId;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            Apply(CharacterShop.SelectedId(ProgressStore.Current));
        }

        private void OnEnable() => GameEvents.CharacterChanged += Apply;
        private void OnDisable() => GameEvents.CharacterChanged -= Apply;

        public void Apply(string id)
        {
            var catalog = CharacterCatalog.Instance;
            var def = catalog.Get(id);
            var baseDef = catalog.Default;
            CurrentId = def != null ? def.id : CharacterCatalog.DefaultId;
            _map = null;
            if (def == null || baseDef == null || def == baseDef || def.frames == null || baseDef.frames == null) return;

            _map = new Dictionary<Sprite, Sprite>();
            for (int i = 0; i < Mathf.Min(def.frames.Length, baseDef.frames.Length); i++)
            {
                if (baseDef.frames[i] == null || def.frames[i] == null) continue;
                _map[baseDef.frames[i]] = def.frames[i];
            }
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (_map == null || _sr == null || _sr.sprite == null) return;
            if (_map.TryGetValue(_sr.sprite, out var skin)) _sr.sprite = skin;
        }
    }
}
