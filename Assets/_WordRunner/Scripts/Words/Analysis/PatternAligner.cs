// ============================================================================
// RF3 - Alineación por programación dinámica tipo Damerau-Levenshtein (OSA)
// entre la secuencia de categorías enviada y los slots de un patrón.
//
// Operaciones y costos:
//   Match       slot acepta la categoría                    -> 0
//   Missing     falta un slot (inserción)                   -> 1 (0 si es opcional)
//   Extra       sobra una palabra (borrado)                 -> 1
//   Substitute  palabra en un slot que no le corresponde,
//               pero su categoría SÍ existe en otro slot    -> 1  (WrongOrder)
//   Transpose   dos palabras adyacentes intercambiadas      -> 1  (WrongOrder)
// ============================================================================
using System.Collections.Generic;
using WordRunner.Core;

namespace WordRunner.Words.Analysis
{
    public enum AlignOpKind { Match, Substitute, Transpose, Extra, Missing }

    /// <summary>Una operación de la alineación (en orden de lectura).</summary>
    public readonly struct AlignOp
    {
        public readonly AlignOpKind Kind;
        /// <summary>Índice de palabra. En Missing es el punto de inserción; en Transpose la primera del par.</summary>
        public readonly int WordIndex;
        /// <summary>Índice de slot. En Transpose el primero del par; en Extra el slot siguiente (contexto).</summary>
        public readonly int SlotIndex;

        public AlignOp(AlignOpKind kind, int wordIndex, int slotIndex)
        {
            Kind = kind; WordIndex = wordIndex; SlotIndex = slotIndex;
        }

        public override string ToString() => $"{Kind}(w{WordIndex},s{SlotIndex})";
    }

    /// <summary>Resultado de alinear una oración con una variante de un patrón.</summary>
    public sealed class Alignment
    {
        public GrammarPattern Pattern;
        public int VariantIndex;
        public IReadOnlyList<GrammarSlot> Slots;
        /// <summary>Costo estructural (número de operaciones de edición). 0 = encaja perfecto.</summary>
        public int Cost;
        /// <summary>Costo interno con desempates (Cost * Scale + penalizaciones menores).</summary>
        public int RawCost;
        public List<AlignOp> Ops = new();
    }

    public static class PatternAligner
    {
        /// <summary>
        /// Factor de escala: cada operación cuesta 'Scale'. Las penalizaciones de desempate
        /// (1 punto) nunca suman una operación completa, así que no alteran el costo estructural.
        /// Se usan para que, ante dos palabras de la misma categoría, se marque como sobrante
        /// la que NO pertenece a la oración objetivo ("She is happy blue" => sobra 'blue').
        /// </summary>
        public const int Scale = 100;

        /// <summary>Alinea contra todas las variantes del patrón y devuelve la de menor costo.
        /// En empate gana 'preferredVariant' (la que usa la oración objetivo) y luego la primera.</summary>
        public static Alignment AlignBest(IReadOnlyList<PartOfSpeech> sequence, GrammarPattern pattern,
                                          int preferredVariant = -1, IReadOnlyList<bool> foreign = null)
        {
            Alignment best = null;
            for (int v = 0; v < pattern.Variants.Count; v++)
            {
                var a = Align(sequence, pattern.Variants[v], foreign);
                a.Pattern = pattern;
                a.VariantIndex = v;
                bool better = best == null || a.Cost < best.Cost ||
                              (a.Cost == best.Cost && (v == preferredVariant || (best.VariantIndex != preferredVariant && a.RawCost < best.RawCost)));
                if (better) best = a;
            }
            return best;
        }

        /// <summary>Índice de la primera variante con la que la secuencia encaja a costo 0 (o -1).</summary>
        public static int FindExactVariant(IReadOnlyList<PartOfSpeech> sequence, GrammarPattern pattern)
        {
            if (pattern == null) return -1;
            for (int v = 0; v < pattern.Variants.Count; v++)
                if (Align(sequence, pattern.Variants[v]).Cost == 0) return v;
            return -1;
        }

        /// <summary>Damerau-Levenshtein (Optimal String Alignment) con slots opcionales.</summary>
        /// <param name="foreign">Opcional: true en las palabras de contenido que no están en el objetivo
        /// (solo se usa para desempatar, nunca cambia el costo estructural).</param>
        public static Alignment Align(IReadOnlyList<PartOfSpeech> s, IReadOnlyList<GrammarSlot> p, IReadOnlyList<bool> foreign = null)
        {
            int n = s.Count, m = p.Count;
            var cost = new int[n + 1, m + 1];
            var op = new AlignOpKind[n + 1, m + 1];

            // Primera columna: todo lo enviado sobra.
            for (int i = 1; i <= n; i++) { cost[i, 0] = i * Scale; op[i, 0] = AlignOpKind.Extra; }
            // Primera fila: faltan todos los slots (los opcionales no cuestan).
            for (int j = 1; j <= m; j++) { cost[0, j] = cost[0, j - 1] + MissingCost(p[j - 1]); op[0, j] = AlignOpKind.Missing; }

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    var word = s[i - 1];
                    var slot = p[j - 1];
                    int best = int.MaxValue;
                    AlignOpKind bestOp = AlignOpKind.Extra;

                    // Penalización mínima por "aceptar" en un slot una palabra ajena al objetivo.
                    int foreignPenalty = foreign != null && i - 1 < foreign.Count && foreign[i - 1] ? 1 : 0;

                    // El orden de evaluación define el desempate (gana el primero con '<').
                    if (slot.Accepts(word))
                        Try(cost[i - 1, j - 1] + foreignPenalty, AlignOpKind.Match, ref best, ref bestOp);

                    if (i >= 2 && j >= 2 && slot.Accepts(s[i - 2]) && p[j - 2].Accepts(word) &&
                        !(slot.Accepts(word) && p[j - 2].Accepts(s[i - 2])))
                        Try(cost[i - 2, j - 2] + Scale, AlignOpKind.Transpose, ref best, ref bestOp);

                    if (!slot.Accepts(word) && !slot.Optional && AcceptedElsewhere(p, j - 1, word))
                        Try(cost[i - 1, j - 1] + Scale, AlignOpKind.Substitute, ref best, ref bestOp);

                    Try(cost[i - 1, j] + Scale, AlignOpKind.Extra, ref best, ref bestOp);
                    Try(cost[i, j - 1] + MissingCost(slot), AlignOpKind.Missing, ref best, ref bestOp);

                    cost[i, j] = best;
                    op[i, j] = bestOp;
                }
            }

            // Reconstrucción del camino (backtrace) desde la esquina inferior derecha.
            var result = new Alignment { Slots = p, RawCost = cost[n, m], Cost = cost[n, m] / Scale };
            int bi = n, bj = m;
            while (bi > 0 || bj > 0)
            {
                var k = op[bi, bj];
                switch (k)
                {
                    case AlignOpKind.Match:
                    case AlignOpKind.Substitute:
                        result.Ops.Add(new AlignOp(k, bi - 1, bj - 1)); bi--; bj--; break;
                    case AlignOpKind.Transpose:
                        result.Ops.Add(new AlignOp(k, bi - 2, bj - 2)); bi -= 2; bj -= 2; break;
                    case AlignOpKind.Extra:
                        result.Ops.Add(new AlignOp(k, bi - 1, bj)); bi--; break;
                    default: // Missing
                        result.Ops.Add(new AlignOp(AlignOpKind.Missing, bi, bj - 1)); bj--; break;
                }
            }
            result.Ops.Reverse();
            return result;
        }

        private static int MissingCost(GrammarSlot slot) => slot.Optional ? 0 : Scale;

        private static void Try(int candidate, AlignOpKind kind, ref int best, ref AlignOpKind bestOp)
        {
            if (candidate < best) { best = candidate; bestOp = kind; }
        }

        private static bool AcceptedElsewhere(IReadOnlyList<GrammarSlot> slots, int except, PartOfSpeech pos)
        {
            for (int k = 0; k < slots.Count; k++)
                if (k != except && slots[k].Accepts(pos)) return true;
            return false;
        }
    }
}
