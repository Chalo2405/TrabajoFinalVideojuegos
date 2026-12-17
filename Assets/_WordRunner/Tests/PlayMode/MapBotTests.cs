// ============================================================================
// Un bot JUEGA los 6 mapas en el juego real: pulsa A, D y Espacio en un teclado virtual
// (nada de teletransportes) y la física, los trampolines, los pinchos y las plataformas
// móviles son los de verdad. En cada mapa:
//   1) va del inicio a la puerta,
//   2) vuelve hacia atrás tocando TODOS los puntos donde puede salir una palabra,
//   3) se para en TODAS las plataformas, islas y suelos del mapa (ninguno es un adorno
//      al que no se pueda subir),
//   4) regresa al inicio y otra vez a la puerta.
// Si en algún lugar no hubiera forma de volver, el bot se quedaría ahí y la prueba falla.
// Las rutas las planea MapNavigation con la geometría leída de la escena cargada.
// ============================================================================
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using WordRunner.Core;
using WordRunner.Learning;
using WordRunner.Levels;
using WordRunner.Player;

namespace WordRunner.Tests
{
    public class MapBotTests
    {
        private PlayerController _player;
        private Rigidbody2D _rb;
        private MapNavigation _nav;
        private MovingPlatform[] _movers;
        private readonly List<string> _log = new();
        private int _deaths, _misses;
        private Vector2? _watch;      // palabra que se quiere tocar
        private bool _touched;

        [SetUp]
        public void Setup()
        {
            _log.Clear(); _deaths = _misses = 0; _watch = null;
            UiTestSupport.BeginIsolatedProfile();
        }

        [TearDown]
        public void Teardown()
        {
            GameEvents.PlayerDamaged -= OnDamaged;
            Time.captureFramerate = 0;
            SceneFlow.StageSeed = 0;
            UiTestSupport.EndIsolatedProfile("tier_0", "tier_1", "tier_2", "tier_3", "tier_4", "tier_5");
        }

        private void OnDamaged() => _deaths++;

        [UnityTest, Timeout(900000)]
        public IEnumerator Bot_WalksEveryMap_ThereAndBack_TouchingEveryWord([Values(0, 1, 2, 3, 4, 5)] int map)
        {
            var profile = LearningProfile.Current;
            profile.Difficulty.JumpToTier(map);
            profile.Save();
            SceneFlow.StageSeed = 777 + map;
            SceneFlow.NotifyLevelStarted(-1);
            SceneManager.LoadScene(SceneFlow.GameplayScene);
            yield return null;
            for (int i = 0; i < 600 && (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing); i++) yield return null;
            Assert.AreEqual($"level_{map + 1:00}", GameManager.Instance.Level.id);

            GameEvents.PlayerDamaged += OnDamaged;
            Time.captureFramerate = 50;     // un fotograma = un paso de física: reproducible y más rápido que en vivo
            _player = Object.FindFirstObjectByType<PlayerController>();
            _rb = _player.GetComponent<Rigidbody2D>();
            var level = Object.FindFirstObjectByType<LevelMap>();
            _movers = level.GetComponentsInChildren<MovingPlatform>();
            _nav = new MapNavigation(ReadGeometry(level), _player.Config, expert: false);
            for (int i = 0; i < 60; i++) yield return Frame(0, false);

            Vector2 start = level.playerStart.position, door = level.exitDoor.transform.position;
            float began = Time.time;
            yield return GoTo("puerta", door, word: false);
            foreach (var w in GameManager.Instance.Level.spawnPoints.OrderByDescending(p => p.x).ToArray())
                yield return GoTo($"palabra ({w.x}, {w.y})", w, word: true);
            var surfaces = Surfaces();
            foreach (var n in surfaces) yield return GoTo($"superficie {n}", new Vector2(n.x, n.top), word: false);
            yield return GoTo("inicio", start, word: false);
            yield return GoTo("puerta otra vez", door, word: false);

            Debug.Log($"[Bot] Mapa {map + 1}: {Time.time - began:0} s de juego, {surfaces.Count} superficies, {_deaths} golpes, {_misses} saltos repetidos. {string.Join(" | ", _log)}");
            Assert.IsEmpty(_log, $"Mapa {map + 1}: el bot no pudo completar el recorrido");
            Assert.LessOrEqual(_deaths, 3, "Demasiados golpes o caídas al vacío: el mapa castiga de más");
        }

        // ------------------------------------------------------------------
        // Geometría de la escena real
        // ------------------------------------------------------------------
        private MapGeometry ReadGeometry(LevelMap level)
        {
            var g = new MapGeometry { name = level.name, width = Mathf.RoundToInt(((PolygonCollider2D)level.cameraBounds).points.Max(p => p.x)) - 1 };
            foreach (var tm in level.GetComponentsInChildren<Tilemap>())
                foreach (var c in tm.cellBounds.allPositionsWithin)
                    if (tm.HasTile(c)) (tm.name == "Platforms" ? g.oneWay : g.solid).Add((c.x, c.y));
            foreach (var h in level.GetComponentsInChildren<Hazard>())
                if (h.name.StartsWith("Spikes")) g.spikes.Add((Mathf.FloorToInt(h.transform.position.x), Mathf.FloorToInt(h.transform.position.y)));
            foreach (var s in level.GetComponentsInChildren<Spring>()) g.springs.Add(s.transform.position);
            foreach (var m in _movers) g.movers.Add((m.PointA, m.Travel));
            return g;
        }

        /// <summary>El centro de cada tramo continuo donde se puede estar de pie.</summary>
        private List<NavNode> Surfaces()
        {
            var result = new List<NavNode>();
            foreach (var row in _nav.Nodes.Where(n => !n.IsMover).GroupBy(n => n.top))
            {
                var run = new List<NavNode>();
                foreach (var n in row.OrderBy(n => n.x))
                {
                    if (run.Count > 0 && n.x - run[^1].x > 1.01f) { result.Add(run[run.Count / 2]); run.Clear(); }
                    run.Add(n);
                }
                if (run.Count > 0) result.Add(run[run.Count / 2]);
            }
            return result.OrderBy(n => n.x).ToList();
        }

        // ------------------------------------------------------------------
        // Teclado virtual
        // ------------------------------------------------------------------
        private IEnumerator Frame(int dir, bool jump)
        {
            var keys = new List<Key>();
            if (dir < 0) keys.Add(Key.A);
            if (dir > 0) keys.Add(Key.D);
            if (jump) keys.Add(Key.Space);
            InputSystem.QueueStateEvent(UiTestSupport.Keyboard, new KeyboardState(keys.ToArray()));
            yield return null;
            if (_watch != null)
            {
                Vector2 p = _rb.position, w = _watch.Value; // cuerpo (0,62 x 0,86) contra la caja de la palabra (1,8 x 1,1)
                _touched |= Mathf.Abs(p.x - w.x) < 0.9f + 0.31f && p.y < w.y + 0.55f && p.y + 0.86f > w.y - 0.55f;
            }
        }

        private int Steer(float x, float groundVx = 0f) =>
            MapNavigation.Steer(_rb.position.x, _rb.linearVelocity.x - groundVx, x, _player.IsGrounded, _player.Config);

        // ------------------------------------------------------------------
        // Rutas
        // ------------------------------------------------------------------
        private Vector2 MoverEnd(int m, int end) => _nav.Map.movers[m].pos + (end == 1 ? _nav.Map.movers[m].travel : Vector2.zero);
        private Vector2 MoverNow(int m) => _movers[m].GetComponent<Rigidbody2D>().position;
        private float MoverVx(int m) => _movers[m].GetComponent<Rigidbody2D>().linearVelocity.x;
        private bool MoverAt(int m, int end) => (MoverNow(m) - MoverEnd(m, end)).magnitude < 0.05f;

        /// <summary>Plataforma móvil que pisa el jugador ahora mismo (-1 = ninguna).</summary>
        private int Riding()
        {
            for (int m = 0; m < _movers.Length; m++)
            {
                Vector2 d = _rb.position - MoverNow(m);
                if (Mathf.Abs(d.x) < 1.75f && Mathf.Abs(d.y - 0.25f) < 0.15f) return m;
            }
            return -1;
        }

        private IEnumerator GoTo(string name, Vector2 goal, bool word)
        {
            _touched = false;
            _watch = word ? goal : (Vector2?)null;
            HashSet<int> goals = word ? _nav.NodesTouching(goal) : new HashSet<int> { _nav.Nearest(goal, 0.8f, 0.4f, movers: false).index };
            var fails = new Dictionary<(int, int), int>();
            float limit = Time.time + 150f;
            string where = "";

            while (Time.time < limit)
            {
                if (word && _touched) break;
                // Quieto y con control.
                int still = 0;
                for (int i = 0; i < 200 && still < 2; i++)
                {
                    yield return Frame(0, false);
                    still = _player.IsGrounded && _player.ControlEnabled && (Riding() >= 0 || Mathf.Abs(_rb.linearVelocity.x) < 0.05f) ? still + 1 : 0;
                }
                if (word && _touched) break;

                var node = Here();
                int ride = Riding();
                if (ride >= 0 && node == null)
                {
                    // Sobre una plataforma en marcha: se espera a que llegue a un extremo.
                    yield return Frame(0, false);
                    continue;
                }
                if (node == null) { where = $"fuera de ruta en {_rb.position}"; _misses++; yield return Nudge(); continue; }
                where = node.ToString();

                if (goals.Contains(node.index))
                {
                    if (!word) break;
                    // Debajo de la palabra: salto vertical para tocarla.
                    for (int i = 0; i < 45 && !_touched; i++) yield return Frame(Steer(goal.x), i < 30);
                    if (!_touched) { _misses++; }
                    continue;
                }

                var banned = new HashSet<(int, int)>(fails.Where(f => f.Value >= 4).Select(f => f.Key));
                var path = _nav.Path(node.index, goals, banned);
                if (path == null || path.Count == 0) { where = $"sin ruta desde {node}"; break; }
                var edge = path[0];
                yield return Execute(_nav.Nodes[edge.from], _nav.Nodes[edge.to], edge.action);
                var landed = Here();
                if (landed == null || landed.index != edge.to)
                {
                    var key = (edge.from, edge.to);
                    fails[key] = fails.TryGetValue(key, out int n) ? n + 1 : 1;
                    if (!_nav.Nodes[edge.to].IsMover && !_nav.Nodes[edge.from].IsMover && edge.action.jump) _misses++;
                }
            }

            bool ok = word ? _touched : Here() != null && goals.Contains(Here().index);
            _watch = null;
            if (!ok) _log.Add($"no llegó a {name}: {where}");
        }

        private NavNode Here()
        {
            int ride = Riding();
            if (ride >= 0)
            {
                for (int e = 0; e < 2; e++)
                    if (MoverAt(ride, e))
                        return _nav.Nodes.Where(n => n.mover == ride && n.end == e).OrderBy(n => Mathf.Abs(n.x - _rb.position.x)).First();
                return null;
            }
            return _nav.Nearest(_rb.position, 0.9f, 0.2f, movers: false);
        }

        private IEnumerator Nudge()
        {
            var near = _nav.Nearest(_rb.position, 3f, 3f, movers: false);
            float x = near?.x ?? _rb.position.x;
            for (int i = 0; i < 25; i++) yield return Frame(Steer(x), i is > 2 and < 15);
        }

        /// <summary>Ejecuta una conexión con las mismas decisiones que el simulador.</summary>
        private IEnumerator Execute(NavNode from, NavNode to, NavAction act)
        {
            if (act.ride)
            {
                float off = from.x - MoverEnd(from.mover, from.end).x;
                for (int i = 0; i < 1500 && !MoverAt(to.mover, to.end); i++) yield return Frame(Steer(MoverNow(to.mover).x + off, MoverVx(to.mover)), false);
                yield break;
            }

            // Colocarse en el centro de la casilla de salida.
            for (int i = 0; i < 40 && (Mathf.Abs(_rb.position.x - from.x) > 0.15f || Mathf.Abs(_rb.linearVelocity.x) > 0.6f); i++)
            {
                if (from.IsMover) break;
                yield return Frame(Steer(from.x), false);
            }
            // Subir a una plataforma móvil: esperar a que llegue al extremo.
            if (to.IsMover && !from.IsMover)
            {
                for (int i = 0; i < 1500 && MoverAt(to.mover, to.end); i++) yield return Frame(Steer(from.x), false);
                for (int i = 0; i < 1500 && !MoverAt(to.mover, to.end); i++) yield return Frame(Steer(from.x), false);
            }

            int jumpFrame = -1;
            bool launched = act.spring < 0, left = false;
            for (int f = 0; f < 200; f++)
            {
                if (!_player.ControlEnabled) yield break; // golpe: reaparece en la bandera
                float tx = to.IsMover ? MoverNow(to.mover).x + (to.x - MoverEnd(to.mover, to.end).x) : to.x;
                if (!launched)
                {
                    tx = _nav.Map.springs[act.spring].x;
                    if (_rb.linearVelocity.y > 20f) { launched = true; tx = to.x; }
                }
                int dir = Steer(tx, to.IsMover ? MoverVx(to.mover) : 0f);
                if (act.upFirst && launched && _rb.position.y < to.top + 0.05f && !(left && _player.IsGrounded)) dir = 0;
                bool jump = false;
                if (act.jump)
                {
                    if (jumpFrame < 0) jumpFrame = f;
                    jump = f - jumpFrame < act.holdFrames;
                }
                yield return Frame(dir, jump);
                if (!_player.IsGrounded) left = true;
                bool landed = _player.IsGrounded && launched && (!act.jump || left);
                if (landed && Mathf.Abs(_rb.position.x - tx) < 0.3f) yield break;
                if (landed && act.jump && f > 12 && Mathf.Abs(_rb.position.y - to.top) > 0.2f) yield break;
            }
        }
    }
}
#endif
