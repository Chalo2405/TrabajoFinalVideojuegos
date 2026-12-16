// ============================================================================
// Validador de mapas: comprueba que el plataformeo de cada mapa TENGA SENTIDO.
//
// Calcula, con la física del salto del jugador, a qué superficies puede llegar
// desde el inicio (búsqueda en anchura sobre las casillas donde se puede estar
// de pie) y avisa si algo no se puede alcanzar:
//   - cada palabra (punto de aparición), cada bandera y la puerta de salida
//   - sin "escalar" paredes: a un bloque sólido solo se sube si está a 2 casillas
//     o menos; a una plataforma de un solo sentido (se atraviesa desde abajo), a 3
//   - huecos: 3 casillas vacías como mucho al mismo nivel, 2 si hay que subir
//   - trampolines: elevan hasta 6 casillas; plataformas móviles y ascensores
//     cuentan como superficies a lo largo de todo su recorrido
// Lo usa una prueba EditMode (MapsTests) y el menú WordRunner > Validar mapas.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WordRunner.EditorTools
{
    public static class MapValidator
    {
        public const int MaxSolidRise = 2;      // subir a un bloque sólido (salto de 3.6 con margen cómodo)
        public const int MaxPlatformRise = 3;   // subir a una plataforma one-way
        public const int MaxSpringRise = 6;     // trampolín
        public const float MaxPickupHeight = 3.4f; // altura de una palabra sobre la superficie para tocarla saltando

        private enum Kind { Solid, OneWay }

        [MenuItem("WordRunner/Validar mapas (alcanzables)", priority = 42)]
        public static void ValidateMenu()
        {
            var problems = ValidateAll();
            if (problems.Count == 0) Debug.Log("[Mapas] Todo es alcanzable sin escalar paredes.");
            else foreach (var p in problems) Debug.LogWarning("[Mapas] " + p);
        }

        /// <summary>Problemas de todos los mapas del juego (lista vacía = todo correcto).</summary>
        public static List<string> ValidateAll()
        {
            var problems = new List<string>();
            foreach (var spec in WordRunnerBuilder.AllMapSpecs()) problems.AddRange(Validate(spec));
            return problems;
        }

        internal static List<string> Validate(ContentFactory.MapSpec s)
        {
            var problems = new List<string>();
            var solid = new HashSet<(int, int)>();
            foreach (var (x0, x1, h) in s.ground)
                for (int x = x0; x < x1; x++) for (int y = -4; y < h; y++) solid.Add((x, y));
            foreach (var (bx, by, bw, bh) in s.blocks)
                for (int x = bx; x < bx + bw; x++) for (int y = by; y < by + bh; y++) solid.Add((x, y));
            bool Solid(int x, int y) => solid.Contains((x, y));

            // --- Casillas donde se puede estar de pie: (columna, altura de los pies) ---
            var stand = new Dictionary<(int, int), Kind>();
            foreach (var (x, y) in solid)
                if (!Solid(x, y + 1) && x >= 0 && x < s.width) stand[(x, y + 1)] = Kind.Solid;
            foreach (var (px, py, len) in s.platforms)
                for (int i = 0; i < len; i++)
                    if (!Solid(px + i, py + 1)) stand.TryAdd((px + i, py + 1), Kind.OneWay);
            foreach (var (pos, travel, _) in s.movers)
            {
                int xa = Mathf.FloorToInt(Mathf.Min(pos.x, pos.x + travel.x) - 1.5f);
                int xb = Mathf.CeilToInt(Mathf.Max(pos.x, pos.x + travel.x) + 1.5f) - 1;
                int ya = Mathf.RoundToInt(Mathf.Min(pos.y, pos.y + travel.y) + 0.25f);
                int yb = Mathf.RoundToInt(Mathf.Max(pos.y, pos.y + travel.y) + 0.25f);
                for (int x = xa; x <= xb; x++) for (int y = ya; y <= yb; y++) stand.TryAdd((x, y), Kind.OneWay);
            }
            var springs = s.springs.Select(p => (Mathf.FloorToInt(p.x), Mathf.RoundToInt(p.y))).ToList();

            // Spikes: no se puede estar de pie sobre ellos.
            foreach (var (sx, sy) in s.spikes) stand.Remove((sx, sy));

            // --- Búsqueda en anchura desde el inicio ---
            var start = Nearest(stand, s.playerStart);
            if (start == null) { problems.Add($"{s.name}: el inicio no está sobre el suelo"); return problems; }
            var reached = new HashSet<(int, int)> { start.Value };
            var queue = new Queue<(int, int)>();
            queue.Enqueue(start.Value);
            var cells = stand.Keys.ToList();
            while (queue.Count > 0)
            {
                var (x1, y1) = queue.Dequeue();
                bool onSpring = springs.Any(sp => Math.Abs(sp.Item1 - x1) <= 0 && sp.Item2 == y1);
                foreach (var c in cells)
                {
                    if (reached.Contains(c)) continue;
                    var (x2, y2) = c;
                    int dx = Math.Abs(x2 - x1), dy = y2 - y1;
                    bool ok;
                    if (dy <= 0) ok = dx <= 4 + Math.Min(3, -dy / 2);
                    else
                    {
                        int maxRise = stand[c] == Kind.OneWay ? MaxPlatformRise : MaxSolidRise;
                        ok = dy <= maxRise && dx <= (dy <= 1 ? 4 : 3);
                        if (!ok && onSpring) ok = dy <= MaxSpringRise && dx <= 2;
                    }
                    // Un salto hacia arriba no puede atravesar un bloque sólido justo encima del jugador.
                    if (ok && dy > 0 && Solid(x1, y1 + 2) && dx <= 1) ok = false;
                    if (!ok) continue;
                    reached.Add(c);
                    queue.Enqueue(c);
                }
            }

            // --- Lo que debe poder alcanzarse ---
            void Require(string what, Vector2 p, float maxHeight)
            {
                bool hit = reached.Any(c => Mathf.Abs(c.Item1 + 0.5f - p.x) <= 1.5f && p.y - c.Item2 >= -0.2f && p.y - c.Item2 <= maxHeight);
                if (!hit) problems.Add($"{s.name}: {what} en ({p.x}, {p.y}) es inalcanzable");
                if (Solid(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))) problems.Add($"{s.name}: {what} en ({p.x}, {p.y}) está dentro de un bloque");
            }
            foreach (var sp in s.spawnPoints) Require("la palabra", sp, MaxPickupHeight);
            foreach (var cp in s.checkpoints) Require("la bandera", cp, 0.6f);
            Require("la puerta", s.door, 0.6f);
            if (s.spawnPoints.Length < 12) problems.Add($"{s.name}: solo {s.spawnPoints.Length} puntos de palabra (hacen falta 12 para 6 palabras + distractores)");
            foreach (var sp in s.spawnPoints)
                if (s.spikes.Any(k => Mathf.Abs(k.x + 0.5f - sp.x) < 0.8f && sp.y - k.y < 1.6f && sp.y >= k.y))
                    problems.Add($"{s.name}: la palabra en ({sp.x}, {sp.y}) está encima de pinchos");
            return problems;
        }

        private static (int, int)? Nearest(Dictionary<(int, int), Kind> stand, Vector2 p)
        {
            (int, int)? best = null;
            float bestD = 1.2f;
            foreach (var c in stand.Keys)
            {
                float d = Mathf.Abs(c.Item1 + 0.5f - p.x) + Mathf.Abs(c.Item2 - p.y);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }
    }
}
