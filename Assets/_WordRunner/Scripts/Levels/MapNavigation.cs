// ============================================================================
// Navegación de mapas (solo editor y pruebas, no entra en el ejecutable).
//
// Simula los saltos del jugador con la MISMA física que PlayerController sobre la
// geometría del mapa (bloques, plataformas de un sentido, móviles, pinchos y
// trampolines) y construye un grafo dirigido "desde aquí puedo llegar allí".
//   - MapValidator lo usa para exigir que todo sea alcanzable Y que desde cualquier
//     lugar al que se pueda caer haya forma de volver (sin callejones sin salida).
//   - El bot de las pruebas PlayMode (MapBotTests) lo usa para planear sus rutas y
//     después las ejecuta en el juego real pulsando las teclas.
//
// Dos modos de salto:
//   Cómodo    salta desde el centro de una casilla y con el 95 % de la fuerza: lo que
//             cualquier jugador puede hacer. Es lo que se exige para IR y VOLVER.
//   Experto   además corre hasta el borde antes de saltar, con toda la fuerza. Solo se
//             usa para saber a dónde PODRÍA llegar (o caer) un jugador hábil.
// ============================================================================
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using WordRunner.Player;

namespace WordRunner.Levels
{
    /// <summary>Geometría de un mapa, venga de los datos del editor o de la escena cargada.</summary>
    public class MapGeometry
    {
        public string name;
        public int width;
        public readonly HashSet<(int x, int y)> solid = new();
        /// <summary>Casillas con plataforma de un sentido (la superficie está en y + 1).</summary>
        public readonly HashSet<(int x, int y)> oneWay = new();
        public readonly HashSet<(int x, int y)> spikes = new();
        public readonly List<Vector2> springs = new();
        /// <summary>Plataformas móviles: centro inicial y recorrido (miden 3 x 0,5).</summary>
        public readonly List<(Vector2 pos, Vector2 travel)> movers = new();
        public bool Solid(int x, int y) => solid.Contains((x, y));
    }

    /// <summary>Lugar donde el jugador puede quedarse de pie.</summary>
    public class NavNode
    {
        public int index;
        public float x, top;
        public int mover = -1, end;      // plataforma móvil y extremo (0 = A, 1 = B)
        public bool IsMover => mover >= 0;
        public override string ToString() => IsMover ? $"móvil {mover}{(end == 0 ? 'A' : 'B')} ({x:0.0}, {top:0.0})" : $"({x:0.0}, {top:0.0})";
    }

    /// <summary>Cómo se recorre una conexión (lo ejecuta igual el simulador y el bot).</summary>
    public struct NavAction
    {
        public bool ride;         // quedarse sobre la plataforma móvil hasta el otro extremo
        public bool jump;
        public int holdFrames;    // fotogramas de física con el botón pulsado
        public bool upFirst;      // subir recto y desplazarse solo por encima del destino
        public int runDir;        // experto: correr hacia este lado y saltar en el borde (0 = no)
        public int spring;        // trampolín por el que hay que pasar (-1 = ninguno)
    }

    public class NavEdge { public int from, to; public NavAction action; public float seconds; }

    public class MapNavigation
    {
        private const float Dt = 0.02f, HalfW = 0.31f, Height = 0.86f, Foot = 0.25f;
        public const float SpringSpeed = 26f;

        public readonly MapGeometry Map;
        public readonly List<NavNode> Nodes = new();
        /// <summary>Conexiones cómodas.</summary>
        public readonly List<NavEdge>[] Easy;
        /// <summary>Conexiones cómodas + expertas (a dónde se podría llegar o caer).</summary>
        public readonly List<NavEdge>[] Any;
        private readonly PlayerMovementConfig _c;

        public MapNavigation(MapGeometry map, PlayerMovementConfig config, bool expert = true)
        {
            Map = map; _c = config;
            BuildNodes();
            Easy = Nodes.Select(_ => new List<NavEdge>()).ToArray();
            Any = Nodes.Select(_ => new List<NavEdge>()).ToArray();
            foreach (var a in Nodes) Connect(a, expert);
        }

        // ------------------------------------------------------------------
        // Nodos
        // ------------------------------------------------------------------
        private void BuildNodes()
        {
            var cells = new HashSet<(int, int)>();
            foreach (var (x, y) in Map.solid) if (!Map.Solid(x, y + 1) && x >= 0 && x < Map.width) cells.Add((x, y + 1));
            foreach (var (x, y) in Map.oneWay) if (!Map.Solid(x, y + 1)) cells.Add((x, y + 1));
            foreach (var (x, y) in cells)
            {
                if (Map.spikes.Contains((x, y))) continue;
                if (Map.springs.Any(s => Mathf.FloorToInt(s.x) == x && Mathf.RoundToInt(s.y) == y)) continue; // rebota: no se está de pie
                Nodes.Add(new NavNode { x = x + 0.5f, top = y });
            }
            for (int m = 0; m < Map.movers.Count; m++)
                for (int e = 0; e < 2; e++)
                    for (int o = -1; o <= 1; o++)
                    {
                        var p = Map.movers[m].pos + (e == 1 ? Map.movers[m].travel : Vector2.zero);
                        Nodes.Add(new NavNode { x = p.x + o, top = p.y + 0.25f, mover = m, end = e });
                    }
            for (int i = 0; i < Nodes.Count; i++) Nodes[i].index = i;
        }

        public NavNode Nearest(Vector2 p, float maxDx = 1.2f, float maxDy = 1.2f, bool movers = true) =>
            Nodes.Where(n => (movers || !n.IsMover) && Mathf.Abs(n.x - p.x) <= maxDx && Mathf.Abs(n.top - p.y) <= maxDy)
                 .OrderBy(n => Mathf.Abs(n.x - p.x) + 2f * Mathf.Abs(n.top - p.y)).FirstOrDefault();

        // ------------------------------------------------------------------
        // Conexiones
        // ------------------------------------------------------------------
        private void Connect(NavNode a, bool expert)
        {
            foreach (var b in Nodes)
            {
                if (a == b) continue;
                if (a.IsMover && b.IsMover && a.mover == b.mover)
                {
                    if (a.end != b.end && Mathf.Abs((a.x - Map.movers[a.mover].pos.x) - (b.x - Map.movers[b.mover].pos.x) + (b.end - a.end) * Map.movers[a.mover].travel.x) < 0.1f)
                        Add(a, b, new NavAction { ride = true, spring = -1 }, 4f, true);
                    else if (a.end == b.end) Add(a, b, new NavAction { spring = -1 }, 0.3f, true);
                    continue;
                }
                float dx = Mathf.Abs(b.x - a.x), dy = b.top - a.top;
                if (dx > 9f || dy > 8f) continue;

                // Límite de un salto cómodo: cuanto más hay que subir, menos distancia; y menos aún
                // si se sale de (o se llega a) una plataforma en movimiento.
                float comfy = dy > 2f ? 3f : dy > 0.6f ? 4f : 5f;
                if (a.IsMover || b.IsMover) comfy = Mathf.Min(comfy, 3.6f);

                bool done = false;
                foreach (var act in Variants(a, b, false))
                {
                    bool mover = a.IsMover || b.IsMover;
                    if (dx > (act.spring >= 0 && !mover ? 5f : comfy) + 0.01f) continue;
                    // Hacia (o desde) una plataforma móvil separada se salta, no se camina.
                    if (mover && !act.jump && act.spring < 0 && dx > 1.1f) continue;
                    if (!Simulate(a, b, act, 0.95f, out float t)) continue;
                    Add(a, b, act, t, true); done = true; break;
                }
                if (done || !expert) continue;
                foreach (var act in Variants(a, b, true))
                {
                    if (!Simulate(a, b, act, 1f, out float t)) continue;
                    Add(a, b, act, t, false); break;
                }
            }
        }

        private void Add(NavNode a, NavNode b, NavAction act, float t, bool easy)
        {
            var e = new NavEdge { from = a.index, to = b.index, action = act, seconds = t + 0.1f + (b.IsMover ? 1f : 0f) };
            if (easy) Easy[a.index].Add(e);
            Any[a.index].Add(e);
        }

        private IEnumerable<NavAction> Variants(NavNode a, NavNode b, bool expert)
        {
            float dx = b.x - a.x;
            if (!expert)
            {
                yield return new NavAction { spring = -1 };                                              // caminar o dejarse caer
                yield return new NavAction { jump = true, holdFrames = 5, spring = -1 };                 // salto corto
                yield return new NavAction { jump = true, holdFrames = 60, spring = -1 };
                yield return new NavAction { jump = true, holdFrames = 60, upFirst = true, spring = -1 };
                for (int s = 0; s < Map.springs.Count; s++)
                    if (Mathf.Abs(Map.springs[s].x - a.x) <= 3f && Mathf.Abs(Map.springs[s].y - a.top) < 0.6f)
                    {
                        yield return new NavAction { spring = s };
                        yield return new NavAction { spring = s, upFirst = true };
                    }
                yield break;
            }
            yield return new NavAction { jump = true, holdFrames = 60, spring = -1 };
            yield return new NavAction { jump = true, holdFrames = 60, upFirst = true, spring = -1 };
            if (Mathf.Abs(dx) > 1f)
                yield return new NavAction { jump = true, holdFrames = 60, runDir = dx > 0 ? 1 : -1, spring = -1 };
        }

        // ------------------------------------------------------------------
        // Simulación (mismas reglas que PlayerController.FixedUpdate)
        // ------------------------------------------------------------------

        /// <summary>Entrada horizontal (-1, 0, 1) para frenar justo sobre 'targetX'. La usa también el bot.</summary>
        public static int Steer(float x, float vx, float targetX, bool grounded, PlayerMovementConfig c)
        {
            float brake = vx * Mathf.Abs(vx) / (2f * (grounded ? c.groundDeceleration : c.airDeceleration));
            float d = targetX - x - brake;
            return d > 0.12f ? 1 : d < -0.12f ? -1 : 0;
        }

        private bool OverlapsSolid(float x, float y)
        {
            for (int cx = Mathf.FloorToInt(x - HalfW + 0.001f); cx <= Mathf.FloorToInt(x + HalfW - 0.001f); cx++)
                for (int cy = Mathf.FloorToInt(y + 0.001f); cy <= Mathf.FloorToInt(y + Height - 0.001f); cy++)
                    if (Map.Solid(cx, cy)) return true;
            return false;
        }

        private bool TouchesSpikes(float x, float y)
        {
            for (int cx = Mathf.FloorToInt(x - 1f); cx <= Mathf.FloorToInt(x + 1f); cx++)
                for (int cy = Mathf.FloorToInt(y - 1f); cy <= Mathf.FloorToInt(y + 1f); cy++)
                    if (Map.spikes.Contains((cx, cy)) && Mathf.Abs(x - cx - 0.5f) < 0.425f + HalfW && y < cy + 0.42f && y + Height > cy) return true;
            return false;
        }

        /// <summary>Altura de la superficie que sostiene los pies entre 'from' y 'to' (de arriba a abajo), o null.</summary>
        private float? Floor(float x, float from, float to, (float x, float top)? mover)
        {
            float? best = null;
            for (int cx = Mathf.FloorToInt(x - Foot); cx <= Mathf.FloorToInt(x + Foot); cx++)
                for (int top = Mathf.FloorToInt(from + 0.01f); top >= to - 0.001f; top--)
                    if ((Map.Solid(cx, top - 1) && !Map.Solid(cx, top)) || Map.oneWay.Contains((cx, top - 1)))
                    {
                        if (best == null || top > best) best = top;
                        break;
                    }
            if (mover != null && Mathf.Abs(x - mover.Value.x) < 1.5f + Foot && mover.Value.top <= from + 0.01f && mover.Value.top >= to - 0.001f)
                if (best == null || mover.Value.top > best) best = mover.Value.top;
            return best;
        }

        private bool Simulate(NavNode a, NavNode b, NavAction act, float power, out float seconds)
        {
            seconds = 0f;
            // Una plataforma móvil se toma quieta en el extremo donde espera.
            NavNode mn = a.IsMover ? a : b.IsMover ? b : null;
            if (a.IsMover && b.IsMover) return false; // de móvil a móvil depende del ritmo: no se exige
            (float x, float top)? mover = null;
            if (mn != null)
            {
                var p = Map.movers[mn.mover].pos + (mn.end == 1 ? Map.movers[mn.mover].travel : Vector2.zero);
                mover = (p.x, p.y + 0.25f);
            }

            float x = a.x, y = a.top, vx = 0f, vy = 0f;
            bool grounded = true, jumping = false, launched = act.spring < 0;
            int jumpFrame = -1;
            float springCooldown = 0f;

            for (int f = 0; f < 260; f++)
            {
                seconds = f * Dt;
                // --- Decisión (la misma que toma el bot) ---
                float tx = launched ? b.x : Map.springs[act.spring].x;
                int input = Steer(x, vx, tx, grounded, _c);
                if (act.upFirst && launched && y < b.top + 0.05f && !(grounded && jumpFrame >= 0 && f > jumpFrame + 3)) input = 0;
                bool pressJump = false;
                if (act.jump && jumpFrame < 0)
                {
                    if (act.runDir == 0) pressJump = grounded;
                    else
                    {
                        input = act.runDir;
                        pressJump = Floor(x + act.runDir * 0.2f, y, y - 0.05f, mover) == null || Mathf.Abs(b.x - x) < 1f;
                    }
                }

                // --- Velocidad ---
                float target = input * _c.maxRunSpeed;
                float rate = grounded ? (input != 0 ? _c.groundAcceleration : _c.groundDeceleration) : (input != 0 ? _c.airAcceleration : _c.airDeceleration);
                if (input != 0 && Mathf.Abs(vx) > 0.1f && Math.Sign(vx) != input) rate *= _c.turnBoost;
                vx = Mathf.MoveTowards(vx, target, rate * Dt);
                if (pressJump && grounded)
                {
                    vy = _c.JumpVelocity * Mathf.Sqrt(power);
                    jumping = true; grounded = false; jumpFrame = f;
                }
                bool held = jumpFrame >= 0 && f - jumpFrame < act.holdFrames;
                if (jumping && !held && vy > 0f) { vy *= _c.jumpCutMultiplier; jumping = false; }
                if (grounded) vy = 0f;
                else
                {
                    float g = _c.Gravity;
                    if (vy < 0f) g *= _c.fallGravityMultiplier;
                    else if (Mathf.Abs(vy) < _c.apexThreshold && held) g *= _c.apexGravityMultiplier;
                    vy = Mathf.Max(vy - g * Dt, -_c.maxFallSpeed);
                }

                // --- Movimiento ---
                float nx = x + vx * Dt;
                if (OverlapsSolid(nx, y)) { vx = 0f; nx = x; }
                x = nx;
                float ny = y + vy * Dt;
                if (vy > 0f)
                {
                    if (OverlapsSolid(x, ny)) { vy = 0f; ny = y; }
                    y = ny;
                }
                else
                {
                    float? floor = Floor(x, y, grounded ? y - 0.05f : ny, mover);
                    if (floor != null) { y = floor.Value; vy = 0f; grounded = true; jumping = false; }
                    else
                    {
                        grounded = false;
                        if (OverlapsSolid(x, ny)) { vy = 0f; ny = y; x += Map.Solid(Mathf.FloorToInt(x + HalfW), Mathf.FloorToInt(ny)) ? -0.05f : 0.05f; }
                        y = ny;
                    }
                }

                // --- Trampolines, pinchos y vacío ---
                springCooldown -= Dt;
                if (springCooldown <= 0f && vy <= 0.5f)
                    for (int s = 0; s < Map.springs.Count; s++)
                    {
                        var sp = Map.springs[s];
                        if (Mathf.Abs(x - sp.x) >= 0.45f + HalfW || y >= sp.y + 0.775f || y + Height <= sp.y + 0.425f) continue;
                        if (act.spring != s && b.top - a.top > -50f && act.spring < 0 && !act.jump) return false; // caminar a través de un trampolín no es caminar
                        vy = SpringSpeed * Mathf.Sqrt(power); grounded = false; jumping = false; springCooldown = 0.25f;
                        if (s == act.spring) launched = true;
                    }
                if (y < -3f || TouchesSpikes(x, y)) return false;

                // --- ¿Llegó? ---
                if (grounded && launched && (!act.jump || (jumpFrame >= 0 && f > jumpFrame + 2)))
                {
                    if (Mathf.Abs(y - b.top) < 0.06f && Mathf.Abs(x - b.x) < 0.3f) return true;
                    if (act.jump || act.spring >= 0) { if (Mathf.Abs(y - b.top) > 0.06f) return false; }
                    if (Mathf.Abs(vx) < 0.01f && Mathf.Abs(x - b.x) > 0.3f && f > 20 && input != 0) return false; // atascado
                }
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Consultas
        // ------------------------------------------------------------------
        public HashSet<int> Reach(IEnumerable<int> from, List<NavEdge>[] edges, bool reverse = false)
        {
            var adj = new List<int>[Nodes.Count];
            for (int i = 0; i < adj.Length; i++) adj[i] = new List<int>();
            foreach (var list in edges) foreach (var e in list) { if (reverse) adj[e.to].Add(e.from); else adj[e.from].Add(e.to); }
            var seen = new HashSet<int>(from);
            var q = new Queue<int>(seen);
            while (q.Count > 0) foreach (int n in adj[q.Dequeue()]) if (seen.Add(n)) q.Enqueue(n);
            return seen;
        }

        /// <summary>Ruta más rápida (Dijkstra) con saltos cómodos hasta cualquiera de los destinos.</summary>
        public List<NavEdge> Path(int from, HashSet<int> goals, HashSet<(int, int)> banned = null)
        {
            var dist = new Dictionary<int, float> { [from] = 0f };
            var prev = new Dictionary<int, NavEdge>();
            var open = new HashSet<int> { from };
            var closed = new HashSet<int>();
            while (open.Count > 0)
            {
                int n = open.OrderBy(i => dist[i]).First();
                open.Remove(n); closed.Add(n);
                if (goals.Contains(n))
                {
                    var path = new List<NavEdge>();
                    while (n != from) { path.Add(prev[n]); n = prev[n].from; }
                    path.Reverse();
                    return path;
                }
                foreach (var e in Easy[n])
                {
                    if (closed.Contains(e.to) || (banned != null && banned.Contains((e.from, e.to)))) continue;
                    float d = dist[n] + e.seconds;
                    if (dist.TryGetValue(e.to, out float old) && old <= d) continue;
                    dist[e.to] = d; prev[e.to] = e; open.Add(e.to);
                }
            }
            return null;
        }

        /// <summary>Lugares desde los que se toca una palabra de pie o con un salto vertical (caja de 1,8 x 1,1).</summary>
        public HashSet<int> NodesTouching(Vector2 word, bool standingOnly = false)
        {
            var set = new HashSet<int>();
            foreach (var n in Nodes)
            {
                if (Mathf.Abs(n.x - word.x) > 0.85f) continue;
                float gap = word.y - 0.55f - (n.top + Height); // lo que hay que subir
                if (gap > (standingOnly ? -0.1f : 2.4f) || n.top > word.y + 0.4f) continue;
                bool blocked = false;
                for (float h = 0f; h <= Mathf.Max(0f, gap); h += 0.2f) blocked |= OverlapsSolid(n.x, n.top + h);
                if (!blocked) set.Add(n.index);
            }
            return set;
        }
    }
}
#endif
