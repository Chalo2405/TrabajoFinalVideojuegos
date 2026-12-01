// ============================================================================
// RF3 - Analizador de oraciones. Valida el ORDEN de categorías contra patrones
// gramaticales (no compara literalmente con la oración objetivo).
//
// Algoritmo:
//   a) La oración enviada se convierte en su secuencia de PartOfSpeech.
//   b) Se alinea contra cada patrón con DP tipo Damerau-Levenshtein (PatternAligner).
//   c) Se prueba primero el patrón del objetivo y luego los demás; gana el de menor costo
//      (en empate, el del objetivo). Al elegir, descartar una palabra de contenido del
//      objetivo cuenta como un error más ("apple I eat" no se lee como S_V + sobra 'apple').
//   d) Es correcta si costo == 0, usa las palabras de contenido del objetivo
//      (sustantivos, verbos, adjetivos) y pasa las reglas de concordancia.
//      Así se aceptan variantes válidas ("A cat is on the table", "He is happy").
//   e) Cada error lleva posición, categoría esperada, palabra y pista en español.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using WordRunner.Core;

namespace WordRunner.Words.Analysis
{
    /// <summary>Interfaz para poder sustituir el analizador (p. ej. por uno con modelo de dominio).</summary>
    public interface ISentenceAnalyzer
    {
        SentenceAnalysisResult Analyze(List<WordEntry> submitted, SentenceEntry target);
    }

    public sealed class SentenceAnalyzer : ISentenceAnalyzer
    {
        /// <summary>Categorías consideradas "de contenido".</summary>
        public static readonly HashSet<PartOfSpeech> ContentPos = new()
            { PartOfSpeech.Noun, PartOfSpeech.Verb, PartOfSpeech.Adjective };

        private readonly IWordRepository _repository;
        private readonly GrammarPatternLibrary _library;

        /// <summary>Activa/desactiva las reglas de concordancia (a/an, am/is/are, -s).</summary>
        public bool CheckAgreement { get; set; } = true;

        public SentenceAnalyzer(IWordRepository repository, GrammarPatternLibrary library = null)
        {
            _repository = repository;
            _library = library ?? GrammarPatternLibrary.Default;
        }

        public SentenceAnalysisResult Analyze(List<WordEntry> submitted, SentenceEntry target)
        {
            submitted = (submitted ?? new List<WordEntry>()).Where(w => w != null).ToList();
            var result = new SentenceAnalysisResult { target = target, submitted = new List<WordEntry>(submitted) };

            // a) Secuencia de categorías.
            var sequence = submitted.Select(w => w.pos).ToList();
            var targetWords = ResolveTarget(target);
            var targetPattern = _library.Get(target?.patternId);
            int preferredVariant = PatternAligner.FindExactVariant(targetWords.Select(w => w.pos).ToList(), targetPattern);

            // d) (se calcula antes para desempatar) Palabras de contenido ajenas al objetivo.
            var content = CompareContent(submitted, targetWords, target != null);
            var foreign = new bool[submitted.Count];
            foreach (int idx in content.ExtraIndices) foreign[idx] = true;

            // Palabras de contenido que SÍ pertenecen al objetivo: un patrón que las descarta
            // como "sobrantes" no es una interpretación válida, así que se penaliza al elegir.
            var targetContent = new bool[submitted.Count];
            for (int i = 0; i < submitted.Count; i++)
                targetContent[i] = target != null && ContentPos.Contains(submitted[i].pos) && !foreign[i];

            // b) + c) Alinear contra todos los patrones (el del objetivo primero).
            Alignment best = null, targetAlignment = null;
            int bestSelection = int.MaxValue;
            foreach (var pattern in _library.InTryOrder(target?.patternId))
            {
                var a = PatternAligner.AlignBest(sequence, pattern, pattern == targetPattern ? preferredVariant : -1, foreign);
                if (pattern == targetPattern) targetAlignment = a;
                int selection = SelectionCost(a, targetContent, submitted);
                if (selection < bestSelection) { best = a; bestSelection = selection; } // empate: gana el primero (objetivo)
            }
            if (best == null)
            {
                result.errors.Add(new SentenceError { type = SentenceErrorType.MissingWord, position = 0, hintEs = "No hay patrones gramaticales definidos" });
                return result;
            }

            // Si otro patrón encaja perfecto pero no usa el contenido pedido, se explica con el patrón objetivo.
            var chosen = best;
            if (chosen.Cost == 0 && !content.Ok && targetAlignment != null) chosen = targetAlignment;
            result.patternId = chosen.Pattern.Id;

            // e) Errores con pistas.
            var errors = BuildStructuralErrors(chosen, submitted, targetWords);
            var agreement = (chosen.Cost == 0 && CheckAgreement) ? AgreementRules.Check(submitted) : new List<SentenceError>();
            errors.AddRange(agreement);
            AddContentErrors(errors, content, submitted, agreement);

            result.errors = errors.OrderBy(e => e.position).ToList(); // OrderBy es estable
            result.isCorrect = chosen.Cost == 0 && content.Ok && result.errors.Count == 0;
            return result;
        }

        // ------------------------------------------------------------------
        // Errores estructurales a partir de las operaciones de la alineación
        // ------------------------------------------------------------------
        private static List<SentenceError> BuildStructuralErrors(Alignment a, List<WordEntry> words, List<WordEntry> targetWords)
        {
            var errors = new List<SentenceError>();
            var ops = a.Ops;
            var slots = a.Slots;

            // Último slot "lleno" antes de cada operación (para dar contexto a las pistas).
            var prevFilled = new GrammarSlot[ops.Count];
            GrammarSlot last = null;
            for (int k = 0; k < ops.Count; k++)
            {
                prevFilled[k] = last;
                switch (ops[k].Kind)
                {
                    case AlignOpKind.Match:
                    case AlignOpKind.Substitute: last = slots[ops[k].SlotIndex]; break;
                    case AlignOpKind.Transpose: last = slots[ops[k].SlotIndex + 1]; break;
                }
            }

            // Fusionar "sobra X" + "falta un slot que acepta X" => X está fuera de lugar (WrongOrder).
            var consumed = new bool[ops.Count];
            for (int e = 0; e < ops.Count; e++)
            {
                if (ops[e].Kind != AlignOpKind.Extra) continue;
                var pos = words[ops[e].WordIndex].pos;
                int match = FindMissingFor(ops, slots, consumed, pos, requiredOnly: true);
                if (match < 0) match = FindMissingFor(ops, slots, consumed, pos, requiredOnly: false);
                if (match < 0) continue;
                consumed[e] = consumed[match] = true;
                var w = words[ops[e].WordIndex];
                errors.Add(new SentenceError
                {
                    type = SentenceErrorType.WrongOrder,
                    position = ops[e].WordIndex,
                    expected = pos,
                    wordText = w.text,
                    hintEs = SpanishHints.Move(w.text, prevFilled[match])
                });
            }

            // Palabras del objetivo que no se enviaron (para indicar qué palabra falta).
            var unusedTarget = new List<WordEntry>(targetWords);
            foreach (var w in words)
            {
                int idx = unusedTarget.FindIndex(t => t.id == w.id);
                if (idx >= 0) unusedTarget.RemoveAt(idx);
            }

            for (int k = 0; k < ops.Count; k++)
            {
                if (consumed[k]) continue;
                var op = ops[k];
                switch (op.Kind)
                {
                    case AlignOpKind.Extra:
                    {
                        var w = words[op.WordIndex];
                        errors.Add(new SentenceError
                        {
                            type = SentenceErrorType.ExtraWord, position = op.WordIndex, expected = null,
                            wordText = w.text, hintEs = SpanishHints.Extra(w.text)
                        });
                        break;
                    }
                    case AlignOpKind.Missing:
                    {
                        var slot = slots[op.SlotIndex];
                        if (slot.Optional) break; // omitir un slot opcional no es error
                        var expectedPos = PickExpected(slot, unusedTarget);
                        int ti = unusedTarget.FindIndex(t => t.pos == expectedPos);
                        string missingText = null;
                        if (ti >= 0) { missingText = unusedTarget[ti].text; unusedTarget.RemoveAt(ti); }
                        errors.Add(new SentenceError
                        {
                            type = SentenceErrorType.MissingWord, position = op.WordIndex, expected = expectedPos,
                            wordText = missingText, hintEs = SpanishHints.Missing(slot, prevFilled[k])
                        });
                        break;
                    }
                    case AlignOpKind.Substitute:
                    {
                        var slot = slots[op.SlotIndex];
                        var w = words[op.WordIndex];
                        errors.Add(new SentenceError
                        {
                            type = SentenceErrorType.WrongOrder, position = op.WordIndex, expected = slot.Primary,
                            wordText = w.text, hintEs = SpanishHints.Substitute(w.text, slot)
                        });
                        break;
                    }
                    case AlignOpKind.Transpose:
                    {
                        // words[i] y words[i+1] están intercambiadas: words[i+1] debería ir primero.
                        var first = slots[op.SlotIndex];
                        var second = slots[op.SlotIndex + 1];
                        var shouldGoFirst = words[op.WordIndex + 1];
                        errors.Add(new SentenceError
                        {
                            type = SentenceErrorType.WrongOrder, position = op.WordIndex, expected = shouldGoFirst.pos,
                            wordText = shouldGoFirst.text, hintEs = SpanishHints.Transpose(first, second)
                        });
                        break;
                    }
                }
            }
            return errors;
        }

        /// <summary>
        /// Costo para elegir patrón: costo estructural + palabras de contenido del objetivo que el
        /// patrón descarta sin tener un hueco donde reubicarlas (un "sobra" que no es un "fuera de lugar").
        /// </summary>
        private static int SelectionCost(Alignment a, bool[] targetContent, List<WordEntry> words)
        {
            int cost = a.Cost;
            foreach (var op in a.Ops)
            {
                if (op.Kind != AlignOpKind.Extra || op.WordIndex >= targetContent.Length || !targetContent[op.WordIndex]) continue;
                var pos = words[op.WordIndex].pos;
                bool canMove = a.Ops.Any(m => m.Kind == AlignOpKind.Missing && a.Slots[m.SlotIndex].Accepts(pos));
                if (!canMove) cost++;
            }
            return cost;
        }

        private static int FindMissingFor(List<AlignOp> ops, IReadOnlyList<GrammarSlot> slots, bool[] consumed, PartOfSpeech pos, bool requiredOnly)
        {
            for (int k = 0; k < ops.Count; k++)
            {
                if (consumed[k] || ops[k].Kind != AlignOpKind.Missing) continue;
                var slot = slots[ops[k].SlotIndex];
                if (requiredOnly && slot.Optional) continue;
                if (slot.Accepts(pos)) return k;
            }
            return -1;
        }

        /// <summary>Si el slot acepta varias categorías, elige la que usa el objetivo.</summary>
        private static PartOfSpeech PickExpected(GrammarSlot slot, List<WordEntry> unusedTarget)
        {
            foreach (var t in unusedTarget)
                if (slot.Accepts(t.pos)) return t.pos;
            return slot.Primary;
        }

        // ------------------------------------------------------------------
        // Palabras de contenido (multiconjunto por id)
        // ------------------------------------------------------------------
        private sealed class ContentComparison
        {
            public readonly List<int> ExtraIndices = new();     // índices en la oración enviada
            public readonly List<WordEntry> Missing = new();    // palabras del objetivo no usadas
            public bool Ok => ExtraIndices.Count == 0 && Missing.Count == 0;
        }

        private static ContentComparison CompareContent(List<WordEntry> submitted, List<WordEntry> targetWords, bool hasTarget)
        {
            var c = new ContentComparison();
            if (!hasTarget) return c;
            var remaining = targetWords.Where(w => ContentPos.Contains(w.pos)).ToList();
            for (int i = 0; i < submitted.Count; i++)
            {
                if (!ContentPos.Contains(submitted[i].pos)) continue;
                int idx = remaining.FindIndex(t => t.id == submitted[i].id);
                if (idx >= 0) remaining.RemoveAt(idx);
                else c.ExtraIndices.Add(i);
            }
            c.Missing.AddRange(remaining);
            return c;
        }

        private static void AddContentErrors(List<SentenceError> errors, ContentComparison content,
                                             List<WordEntry> submitted, List<SentenceError> agreement)
        {
            if (content.Ok) return;
            var extras = new List<int>(content.ExtraIndices);
            var missing = new List<WordEntry>(content.Missing);

            // 1) Una palabra mal conjugada (concordancia) ya explica el cambio: "run" en vez de "runs".
            foreach (var ag in agreement)
            {
                if (extras.Remove(ag.position))
                {
                    int mi = missing.FindIndex(m => m.pos == submitted[ag.position].pos);
                    if (mi >= 0) missing.RemoveAt(mi);
                }
            }

            // 2) Emparejar "sobra un adjetivo" con "falta un adjetivo" => palabra equivocada.
            foreach (int e in extras.ToList())
            {
                var w = submitted[e];
                int mi = missing.FindIndex(m => m.pos == w.pos);
                if (mi < 0) continue;
                missing.RemoveAt(mi);
                extras.Remove(e);
                if (errors.Any(x => x.position == e && x.type != SentenceErrorType.MissingWord)) continue;
                errors.Add(new SentenceError
                {
                    type = SentenceErrorType.ExtraWord, position = e, expected = w.pos,
                    wordText = w.text, hintEs = SpanishHints.ContentSwap(w.text, w.pos)
                });
            }

            // 3) Palabras de contenido que sobran y no estaban ya señaladas.
            foreach (int e in extras)
            {
                if (errors.Any(x => x.position == e && x.type != SentenceErrorType.MissingWord)) continue;
                errors.Add(new SentenceError
                {
                    type = SentenceErrorType.ExtraWord, position = e, expected = null,
                    wordText = submitted[e].text, hintEs = SpanishHints.ContentExtra(submitted[e].text)
                });
            }

            // 4) Palabras de contenido que faltan y no están ya explicadas por un error estructural.
            foreach (var m in missing)
            {
                bool explained = errors.Any(x =>
                    (x.type == SentenceErrorType.MissingWord && x.wordText == m.text) ||
                    (x.type == SentenceErrorType.MissingWord && x.expected == m.pos && x.wordText == null));
                if (explained) continue;
                errors.Add(new SentenceError
                {
                    type = SentenceErrorType.MissingWord, position = submitted.Count, expected = m.pos,
                    wordText = m.text, hintEs = SpanishHints.ContentMissing(m.pos)
                });
            }
        }

        private List<WordEntry> ResolveTarget(SentenceEntry target)
        {
            var list = new List<WordEntry>();
            if (target?.wordIds == null || _repository == null) return list;
            foreach (var id in target.wordIds)
            {
                var w = _repository.GetWord(id);
                if (w != null) list.Add(w);
            }
            return list;
        }
    }
}
