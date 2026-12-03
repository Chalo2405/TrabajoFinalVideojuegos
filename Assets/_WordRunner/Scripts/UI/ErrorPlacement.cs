// ============================================================================
// Traduce los errores del analizador a posiciones de chips (lógica pura, sin
// UnityEngine, para poder probarla en EditMode).
//
// El contrato de SentenceError dice, por tipo:
//   WrongOrder  -> 'position' es el índice de la palabra mal ubicada. En una
//                  transposición ("She happy is") 'position' es el primer chip
//                  del par y 'wordText' es el chip que debía ir primero.
//   MissingWord -> 'position' es el hueco donde debería insertarse la palabra.
//   ExtraWord   -> 'position' es el índice de la palabra que sobra.
// ============================================================================
using System;
using WordRunner.Core;

namespace WordRunner.UI
{
    public static class ErrorPlacement
    {
        /// <summary>Chip mal ubicado y lugar al que debería ir (-1 si no se puede saber).</summary>
        public readonly struct Move
        {
            public readonly int Misplaced;
            public readonly int Destination;

            public Move(int misplaced, int destination)
            {
                Misplaced = misplaced;
                Destination = destination;
            }

            public bool IsValid => Misplaced >= 0;
            public bool HasDestination => Misplaced >= 0 && Destination >= 0 && Destination != Misplaced;
            /// <summary>True si es un simple intercambio de dos chips contiguos.</summary>
            public bool IsSwap => HasDestination && Math.Abs(Destination - Misplaced) == 1;
        }

        /// <summary>Calcula qué chip está mal ubicado y dónde debería ir.</summary>
        public static Move ResolveWrongOrder(SentenceAnalysisResult result, SentenceError error)
        {
            var words = result?.submitted;
            int n = words?.Count ?? 0;
            if (n == 0 || error == null) return new Move(-1, -1);

            int m = Math.Min(Math.Max(error.position, 0), n - 1);

            // Transposición: 'wordText' es la palabra siguiente, la que debía ir primero.
            if (!string.IsNullOrEmpty(error.wordText) && !Same(words[m].text, error.wordText) &&
                m + 1 < n && Same(words[m + 1].text, error.wordText))
                return new Move(m + 1, m);

            // Destino: lugar que ocupa esa misma palabra en la oración objetivo.
            int destination = -1;
            var targetIds = result.target?.wordIds;
            if (targetIds != null && words[m] != null)
            {
                int occurrence = 0; // cuántas veces apareció antes la misma palabra (a ... a)
                for (int i = 0; i < m; i++)
                    if (words[i] != null && words[i].id == words[m].id) occurrence++;

                int seen = 0;
                for (int j = 0; j < targetIds.Length; j++)
                {
                    if (targetIds[j] != words[m].id) continue;
                    if (seen == occurrence) { destination = j; break; }
                    seen++;
                }
            }
            if (destination >= n) destination = n - 1;
            return new Move(m, destination);
        }

        /// <summary>Índice del chip que sobra (-1 si no hay forma de ubicarlo).</summary>
        public static int ResolveExtra(SentenceAnalysisResult result, SentenceError error)
        {
            var words = result?.submitted;
            int n = words?.Count ?? 0;
            if (n == 0 || error == null) return -1;

            int p = error.position;
            if (p >= 0 && p < n && (string.IsNullOrEmpty(error.wordText) || Same(words[p].text, error.wordText))) return p;

            // La posición no coincide con la palabra: se busca la más cercana con ese texto.
            int best = -1;
            for (int i = 0; i < n; i++)
            {
                if (!Same(words[i].text, error.wordText)) continue;
                if (best < 0 || Math.Abs(i - p) < Math.Abs(best - p)) best = i;
            }
            if (best >= 0) return best;
            return p >= 0 && p < n ? p : -1;
        }

        /// <summary>Hueco (0..n) donde se inserta la casilla fantasma de una palabra que falta.</summary>
        public static int ResolveMissingSlot(SentenceAnalysisResult result, SentenceError error)
        {
            int n = result?.submitted?.Count ?? 0;
            int p = error?.position ?? n;
            return Math.Min(Math.Max(p, 0), n);
        }

        private static bool Same(string a, string b) =>
            !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
