// ============================================================================
// Validador de mapas: comprueba que el plataformeo de cada mapa TENGA SENTIDO, con
// la física real del jugador (ver MapNavigation):
//   1) IR:     cada palabra, cada bandera y la puerta se alcanzan con saltos cómodos.
//   2) VOLVER: desde cualquier lugar al que se pueda llegar (o caer) se puede regresar
//              al inicio con saltos cómodos. Así ninguna palabra queda fuera de alcance
//              por haber avanzado o por haberse caído de una plataforma.
//   3) SIN ADORNOS ENGAÑOSOS: toda superficie del mapa que parece pisable se puede pisar
//      (una plataforma a la que no se llega de ninguna forma confunde al jugador).
//   4) Las palabras no están dentro de bloques ni encima de pinchos, y hay suficientes.
// Lo usa una prueba EditMode (MapsTests) y el menú WordRunner > Validar mapas.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using WordRunner.Levels;
using WordRunner.Player;

namespace WordRunner.EditorTools
{
    public static class MapValidator
    {
        [MenuItem("WordRunner/Validar mapas (ida y vuelta)", priority = 42)]
        public static void ValidateMenu()
        {
            var problems = ValidateAll();
            if (problems.Count == 0) Debug.Log("[Mapas] Todo se alcanza y desde todas partes se puede volver.");
            else foreach (var p in problems) Debug.LogWarning("[Mapas] " + p);
        }

        /// <summary>Problemas de todos los mapas del juego (lista vacía = todo correcto).</summary>
        public static List<string> ValidateAll() => WordRunnerBuilder.AllMapSpecs().SelectMany(Validate).ToList();

        internal static MapGeometry Geometry(ContentFactory.MapSpec s)
        {
            var g = new MapGeometry { name = s.name, width = s.width };
            foreach (var (x0, x1, h) in s.ground)
                for (int x = x0; x < x1; x++) for (int y = -4; y < h; y++) g.solid.Add((x, y));
            foreach (var (bx, by, bw, bh) in s.blocks)
                for (int x = bx; x < bx + bw; x++) for (int y = by; y < by + bh; y++) g.solid.Add((x, y));
            foreach (var (px, py, len) in s.platforms) for (int i = 0; i < len; i++) g.oneWay.Add((px + i, py));
            foreach (var sp in s.spikes) g.spikes.Add(sp);
            g.springs.AddRange(s.springs);
            foreach (var (pos, travel, _) in s.movers) g.movers.Add((pos, travel));
            return g;
        }

        internal static List<string> Validate(ContentFactory.MapSpec s)
        {
            var problems = new List<string>();
            var map = Geometry(s);
            var nav = new MapNavigation(map, ScriptableObject.CreateInstance<PlayerMovementConfig>());

            var start = nav.Nearest(s.playerStart);
            if (start == null) { problems.Add($"{s.name}: el inicio no está sobre el suelo"); return problems; }
            var reach = nav.Reach(new[] { start.index }, nav.Easy);                  // ir (cómodo)
            var could = nav.Reach(new[] { start.index }, nav.Any);                   // a dónde podría llegar o caer
            var back = nav.Reach(new[] { start.index }, nav.Easy, reverse: true);    // desde dónde se vuelve (cómodo)

            var traps = could.Where(i => !back.Contains(i)).Select(i => nav.Nodes[i]).OrderBy(n => n.x).ToList();
            if (traps.Count > 0)
                problems.Add($"{s.name}: desde {traps.Count} lugares no se puede volver: {string.Join(" ", traps.Take(40))}");

            var unreachable = nav.Nodes.Where(n => !reach.Contains(n.index)).OrderBy(n => n.x).ToList();
            if (unreachable.Count > 0)
                problems.Add($"{s.name}: a {unreachable.Count} superficies no se puede llegar: {string.Join(" ", unreachable.Take(60))}");

            foreach (var w in s.spawnPoints)
            {
                if (!nav.NodesTouching(w).Any(reach.Contains)) problems.Add($"{s.name}: la palabra en ({w.x}, {w.y}) es inalcanzable");
                if (map.Solid(Mathf.FloorToInt(w.x), Mathf.FloorToInt(w.y))) problems.Add($"{s.name}: la palabra en ({w.x}, {w.y}) está dentro de un bloque");
                if (s.spikes.Any(k => Mathf.Abs(k.x + 0.5f - w.x) < 0.8f && w.y - k.y < 1.6f && w.y >= k.y))
                    problems.Add($"{s.name}: la palabra en ({w.x}, {w.y}) está encima de pinchos");
            }
            void Stand(string what, Vector2 p)
            {
                var n = nav.Nearest(p, 0.8f, 0.3f, movers: false);
                if (n == null || !reach.Contains(n.index)) problems.Add($"{s.name}: {what} en ({p.x}, {p.y}) es inalcanzable");
            }
            foreach (var cp in s.checkpoints) Stand("la bandera", cp);
            Stand("la puerta", s.door);
            // 6 palabras como máximo + 5 distractores (A2 · Avanzado en modo desafío).
            if (s.spawnPoints.Length < 12) problems.Add($"{s.name}: solo {s.spawnPoints.Length} puntos de palabra (hacen falta 12)");
            return problems;
        }
    }
}
