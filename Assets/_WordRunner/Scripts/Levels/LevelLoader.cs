// ============================================================================
// RF2 - Carga un nivel a partir de su LevelData:
//   - Instancia el prefab del mapa, coloca al jugador y configura la cámara.
//   - En cada oración objetivo instancia los WordPickup en los puntos de
//     aparición, mezclando palabras correctas con distractores.
//   - Devuelve palabras al mundo al descartarlas o al fallar la oración.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Player;
using WordRunner.Words;

namespace WordRunner.Levels
{
    public class LevelLoader : MonoBehaviour
    {
        [Header("Nivel")]
        [Tooltip("Nivel que se carga si se abre la escena directamente (sin pasar por el menú).")]
        [SerializeField] private LevelData defaultLevel;

        [Header("Referencias de escena")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PlayerController player;
        [SerializeField] private CinemachineCamera virtualCamera;
        [SerializeField] private CinemachineConfiner2D confiner;
        [SerializeField] private AudioSource musicSource;

        [Header("Prefabs")]
        [SerializeField] private WordPickup wordPickupPrefab;

        [Header("Aleatoriedad")]
        [Tooltip("0 = aleatorio en cada partida; otro valor = misma distribución siempre (útil para probar).")]
        [SerializeField] private int randomSeed;

        public LevelData CurrentLevel { get; private set; }
        public LevelMap CurrentMap { get; private set; }

        private readonly List<WordPickup> _wave = new();
        private readonly List<WordPickup> _collectedStack = new();
        private SentenceEntry _waveSentence;
        private System.Random _rng;
        private Transform _wordParent;
        private ComponentPool<WordPickup> _pickupPool; // RF8

        /// <summary>RF8: palabras creadas en total (no crece al pasar de oración: se reutilizan).</summary>
        public int PickupsCreated => _pickupPool?.CountAll ?? 0;
        public int PickupsActive => _pickupPool?.CountActive ?? 0;

        private void OnEnable()
        {
            GameEvents.TargetSentenceChanged += OnTargetSentenceChanged;
            GameEvents.WordDiscarded += OnWordDiscarded;
            GameEvents.SentenceAnalyzed += OnSentenceAnalyzed;
        }

        private void OnDisable()
        {
            GameEvents.TargetSentenceChanged -= OnTargetSentenceChanged;
            GameEvents.WordDiscarded -= OnWordDiscarded;
            GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;
        }

        private void Start()
        {
            _rng = randomSeed == 0 ? new System.Random() : new System.Random(randomSeed);
            CurrentLevel = ResolveLevel();
            if (CurrentLevel == null)
            {
                Debug.LogError("[LevelLoader] No hay LevelData que cargar (asigna 'Default Level' o el LevelCatalog).");
                return;
            }
            BuildLevel(CurrentLevel);
            if (gameManager != null) gameManager.StartLevel(CurrentLevel, CurrentMap);
        }

        /// <summary>Nivel elegido en SceneFlow o, si no hay, el nivel por defecto.</summary>
        private LevelData ResolveLevel()
        {
            var catalog = LevelCatalog.Instance;
            if (SceneFlow.CurrentLevelIndex >= 0 && catalog != null)
            {
                var chosen = catalog.Get(SceneFlow.CurrentLevelIndex);
                if (chosen != null) return chosen;
            }
            if (catalog != null && defaultLevel != null)
            {
                int idx = catalog.IndexOf(defaultLevel);
                if (idx >= 0) SceneFlow.NotifyLevelStarted(idx);
            }
            return defaultLevel != null ? defaultLevel : catalog != null ? catalog.Get(0) : null;
        }

        private void BuildLevel(LevelData level)
        {
            // 1) Mapa
            if (level.tilemapPrefab != null)
            {
                var mapGo = Instantiate(level.tilemapPrefab);
                mapGo.name = level.tilemapPrefab.name;
                CurrentMap = mapGo.GetComponent<LevelMap>();
                if (CurrentMap == null) Debug.LogWarning($"[LevelLoader] El prefab {mapGo.name} no tiene LevelMap.");
            }
            else Debug.LogWarning($"[LevelLoader] {level.name} no tiene tilemapPrefab.");

            _wordParent = CurrentMap != null && CurrentMap.wordContainer != null
                ? CurrentMap.wordContainer
                : new GameObject("Words").transform;

            // 2) Jugador
            if (player != null && CurrentMap != null && CurrentMap.playerStart != null)
            {
                player.TeleportTo(CurrentMap.playerStart.position);
                var health = player.GetComponent<PlayerHealth>();
                if (health != null) health.SetRespawnPoint(CurrentMap.playerStart.position);
            }

            // 3) Cámara: confiner con los límites del mapa
            if (confiner != null && CurrentMap != null && CurrentMap.cameraBounds != null)
            {
                confiner.BoundingShape2D = CurrentMap.cameraBounds;
                confiner.InvalidateBoundingShapeCache();
            }
            if (virtualCamera != null && player != null)
            {
                virtualCamera.Follow = player.transform;
                virtualCamera.ForceCameraPosition(player.transform.position + Vector3.back * 10f, Quaternion.identity);
            }

            // 4) Música
            if (musicSource != null && level.music != null)
            {
                musicSource.clip = level.music;
                musicSource.volume = level.musicVolume;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        // ------------------------------------------------------------------
        // Oleadas de palabras (una por oración objetivo)
        // ------------------------------------------------------------------
        private void OnTargetSentenceChanged(SentenceEntry sentence)
        {
            ClearWave(animated: true);
            if (sentence == null || CurrentLevel == null) return;
            _waveSentence = sentence;

            var catalog = WordCatalog.Default;
            var words = catalog.ResolveWords(sentence.wordIds);
            words.AddRange(PickDistractors(sentence, CurrentLevel.distractorCount, catalog));
            Shuffle(words);

            var points = CurrentLevel.spawnPoints != null ? CurrentLevel.spawnPoints.ToList() : new List<Vector2>();
            if (points.Count == 0)
            {
                Debug.LogError($"[LevelLoader] {CurrentLevel.name} no tiene spawnPoints.");
                return;
            }
            if (points.Count < words.Count)
                Debug.LogWarning($"[LevelLoader] {CurrentLevel.name}: {words.Count} palabras y solo {points.Count} puntos; se apilarán.");
            Shuffle(points);

            for (int i = 0; i < words.Count; i++)
            {
                Vector2 pos = points[i % points.Count] + Vector2.up * (1.3f * (i / points.Count));
                SpawnPickup(words[i], pos, i * 0.06f);
            }
        }

        private void SpawnPickup(WordEntry word, Vector2 position, float delay)
        {
            if (wordPickupPrefab == null) { Debug.LogError("[LevelLoader] Falta el prefab WordPickup."); return; }
            // RF8: la reserva se crea una vez con tantas palabras como puntos de aparición;
            // a partir de ahí cada oración REUTILIZA las palabras retiradas de la anterior.
            _pickupPool ??= new ComponentPool<WordPickup>(wordPickupPrefab,
                prewarm: CurrentLevel != null && CurrentLevel.spawnPoints != null ? CurrentLevel.spawnPoints.Length : 8);
            var pickup = _pickupPool.Get(position, _wordParent);
            pickup.SetReleaseCallback(_pickupPool.Release);
            pickup.Setup(word, position, delay);
            pickup.Collected += OnPickupCollected;
            _wave.Add(pickup);
        }

        private void OnPickupCollected(WordPickup pickup) => _collectedStack.Add(pickup);

        /// <summary>Al descartar una palabra, su pickup vuelve a su sitio.</summary>
        private void OnWordDiscarded(WordEntry word)
        {
            for (int i = _collectedStack.Count - 1; i >= 0; i--)
            {
                if (_collectedStack[i] != null && _collectedStack[i].Entry.id == word.id)
                {
                    _collectedStack[i].Respawn();
                    _collectedStack.RemoveAt(i);
                    return;
                }
            }
        }

        private void OnSentenceAnalyzed(SentenceAnalysisResult result)
        {
            if (result.isCorrect)
            {
                // Solo limpia si sigue siendo la oleada de esa oración (el orden de suscriptores no importa).
                if (result.target == _waveSentence) ClearWave(animated: true);
                return;
            }
            // Oración incorrecta: todas las palabras recogidas vuelven al mundo.
            foreach (var p in _collectedStack) if (p != null) p.Respawn();
            _collectedStack.Clear();
        }

        private void ClearWave(bool animated)
        {
            foreach (var p in _wave)
            {
                if (p == null) continue;
                p.Collected -= OnPickupCollected;
                p.Despawn(animated);
            }
            _wave.Clear();
            _collectedStack.Clear();
            _waveSentence = null;
        }

        /// <summary>Distractores: primero los de la oración; si faltan, palabras del nivel MCER sin repetir.</summary>
        private List<WordEntry> PickDistractors(SentenceEntry sentence, int count, WordCatalog catalog)
        {
            var result = new List<WordEntry>();
            if (count <= 0) return result;

            var own = catalog.ResolveWords(sentence.distractorIds);
            Shuffle(own);
            result.AddRange(own.Take(count));

            if (result.Count < count)
            {
                var exclude = new HashSet<string>(sentence.wordIds.Concat(result.Select(r => r.id)));
                var pool = catalog.AllWords
                    .Where(w => w.level <= sentence.level && !exclude.Contains(w.id))
                    .ToList();
                Shuffle(pool);
                result.AddRange(pool.Take(count - result.Count));
            }
            return result;
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
