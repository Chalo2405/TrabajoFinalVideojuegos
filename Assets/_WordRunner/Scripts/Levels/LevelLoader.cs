// ============================================================================
// RF2 - Carga y GENERA cada partida:
//   - Cada nivel de inglés tiene su propio mapa (LevelCatalog: mapa 1 = A1 · Inicial,
//     ... mapa 6 = A2 · Avanzado); lo instancia, coloca al jugador y la cámara.
//   - Con la dificultad dinámica (LearningDirector) la partida no tiene oraciones
//     fijas: el nivel de inglés decide cuántas oraciones hay, cuáles salen (SIEMPRE
//     al azar y sin repetir) y cuántos distractores acompañan a cada una.
//   - En cada oración objetivo instancia los WordPickup en los puntos de
//     aparición, mezclando palabras correctas con distractores.
//   - Devuelve palabras al mundo al descartarlas o al fallar la oración.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Learning;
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

        [Header("Dificultad dinámica")]
        [Tooltip("Activado: partidas generadas según el nivel de inglés. Desactivado: las oraciones fijas del LevelData.")]
        [SerializeField] private bool useDynamicDifficulty = true;
        [SerializeField] private LearningDirector learningDirector;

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
            GameEvents.LevelFailed += OnLevelFailed;
        }

        private void OnDisable()
        {
            GameEvents.TargetSentenceChanged -= OnTargetSentenceChanged;
            GameEvents.WordDiscarded -= OnWordDiscarded;
            GameEvents.SentenceAnalyzed -= OnSentenceAnalyzed;
            GameEvents.LevelFailed -= OnLevelFailed;
        }

        /// <summary>Sin vidas: las palabras desaparecen del mundo.</summary>
        private void OnLevelFailed(LevelResult _) => ClearWave(animated: true);

        /// <summary>Director de aprendizaje de la partida (null si se juega con oraciones fijas).</summary>
        public LearningDirector Learning => useDynamicDifficulty ? learningDirector : null;

        private void Start()
        {
            int seed = SceneFlow.StageSeed != 0 ? SceneFlow.StageSeed : randomSeed;
            _rng = seed == 0 ? new System.Random() : new System.Random(seed);

            if (useDynamicDifficulty)
            {
                if (learningDirector == null) learningDirector = GetComponent<LearningDirector>();
                if (learningDirector == null) learningDirector = gameObject.AddComponent<LearningDirector>();
                learningDirector.BeginStage(SceneFlow.RequestedTier, seed);
            }

            CurrentLevel = ResolveMap();
            if (CurrentLevel == null)
            {
                Debug.LogError("[LevelLoader] No hay LevelData que cargar (asigna 'Default Level' o el LevelCatalog).");
                return;
            }
            BuildLevel(CurrentLevel);
            if (gameManager == null) return;

            if (useDynamicDifficulty)
            {
                var tier = learningDirector.CurrentTier;
                int count = Mathf.Max(1, tier.sentencesPerStage);
                SceneFlow.NotifyLevelStarted(learningDirector.StageStartTier);
                gameManager.StartStage(CurrentLevel, CurrentMap, learningDirector, count,
                                       tier.parSecondsPerSentence * count, $"tier_{learningDirector.StageStartTier}",
                                       learningDirector.StageLives);
            }
            else
            {
                var catalog = LevelCatalog.Instance;
                SceneFlow.NotifyLevelStarted(catalog != null ? Mathf.Max(0, catalog.IndexOf(CurrentLevel)) : 0);
                gameManager.StartLevel(CurrentLevel, CurrentMap);
            }
        }

        /// <summary>
        /// Mapa de la partida: con dificultad dinámica, el del nivel de inglés actual
        /// (cada nivel tiene un diseño distinto); si no, el nivel por defecto.
        /// </summary>
        private LevelData ResolveMap()
        {
            var catalog = LevelCatalog.Instance;
            if (catalog == null || catalog.Count == 0) return defaultLevel;
            if (SceneFlow.ForcedMapIndex >= 0) return catalog.Get(SceneFlow.ForcedMapIndex) ?? defaultLevel;
            if (!useDynamicDifficulty) return defaultLevel != null ? defaultLevel : catalog.Get(0);

            int index = Mathf.Clamp(learningDirector.StageStartTier, 0, catalog.Count - 1);
            var level = catalog.Get(index);
            if (level == null || level.tilemapPrefab == null) level = defaultLevel != null ? defaultLevel : catalog.Get(0);
            if (learningDirector.Profile != null) learningDirector.Profile.Data.lastMapIndex = index;
            return level;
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
            // RF6: el número de distractores depende del nivel de inglés actual.
            words.AddRange(Learning != null ? Learning.PickDistractors(sentence)
                                            : PickDistractors(sentence, CurrentLevel.distractorCount, catalog));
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
