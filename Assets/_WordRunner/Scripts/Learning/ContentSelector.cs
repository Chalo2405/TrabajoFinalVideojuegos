// ============================================================================
// RF5 + generación aleatoria - Elige la siguiente oración y sus distractores.
//
// Todo sale del catálogo (words.json / sentences.json), pero cada partida es distinta:
//   1) Se filtran las oraciones que permite el nivel actual (MCER y longitud).
//   2) Se quitan las ya usadas en esta partida y, si quedan suficientes, también las
//      vistas hace poco en partidas anteriores (historial guardado): no se repiten.
//   3) Se reparten en tres grupos según el modelo de dominio:
//        - DÉBILES : patrón o palabras que el jugador ya vio pero no domina (reforzar)
//        - NUEVAS  : nunca vistas (introducir lo nuevo)
//        - REPASO  : el resto
//      y se sortea el grupo (35 % débiles, 50 % nuevas, 15 % repaso).
//   4) Dentro del grupo se sortea con pesos: más peso al MCER del nivel, menos al
//      mismo patrón que la oración anterior (para variar).
// Los distractores también se sortean: primero los "trampa" de la oración (is/are...)
// y después palabras aleatorias de las mismas categorías gramaticales.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using WordRunner.Core;
using WordRunner.Words;

namespace WordRunner.Learning
{
    public class ContentSelector
    {
        public const int RecentCapacity = 40;     // oraciones recordadas entre partidas
        public const float WeakChance = 0.35f;
        public const float NewChance = 0.50f;     // acumulado: 0.35 + 0.50 = 0.85; el resto, repaso

        private readonly IWordRepository _catalog;
        private readonly PlayerModel _model;
        private readonly Random _rng;
        private readonly HashSet<string> _usedThisRun = new();
        private string _lastPattern;

        /// <summary>Grupo del que salió la última oración (para el panel de depuración y las pruebas).</summary>
        public string LastBucket { get; private set; }
        public IReadOnlyCollection<string> UsedThisRun => _usedThisRun;

        public ContentSelector(IWordRepository catalog, PlayerModel model, Random rng)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _model = model;
            _rng = rng ?? new Random();
        }

        // ------------------------------------------------------------------
        // Oración
        // ------------------------------------------------------------------
        public SentenceEntry NextSentence(DifficultyTier tier)
        {
            var all = _catalog.AllSentences;
            var candidates = all.Where(s => tier.Allows(s) && !_usedThisRun.Contains(s.id)).ToList();

            // Si el nivel se queda sin oraciones se relaja la longitud, y como último recurso se
            // permite repetir (nunca la última que salió).
            if (candidates.Count == 0)
                candidates = all.Where(s => tier.allowed.Contains(s.level) && !_usedThisRun.Contains(s.id) &&
                                            s.wordIds.Length >= tier.minLength - 1 && s.wordIds.Length <= tier.maxLength + 1).ToList();
            if (candidates.Count == 0)
            {
                _usedThisRun.Clear();
                candidates = all.Where(s => tier.Allows(s)).ToList();
                if (candidates.Count == 0) candidates = all.ToList();
            }
            if (candidates.Count == 0) return null;

            // Evitar lo visto hace poco en otras partidas (si queda donde elegir).
            if (_model != null)
            {
                var recent = new HashSet<string>(_model.Data.recentSentences);
                var fresh = candidates.Where(s => !recent.Contains(s.id)).ToList();
                if (fresh.Count >= 3) candidates = fresh;
            }

            var weak = new List<SentenceEntry>();
            var unseen = new List<SentenceEntry>();
            var review = new List<SentenceEntry>();
            foreach (var s in candidates)
            {
                if (_model != null && _model.Weakness(s) > 0.05f) weak.Add(s);
                else if (_model == null || !_model.HasSeenSentence(s.id)) unseen.Add(s);
                else review.Add(s);
            }

            double roll = _rng.NextDouble();
            List<SentenceEntry> bucket;
            if (roll < WeakChance && weak.Count > 0) { bucket = weak; LastBucket = "débil"; }
            else if (roll < WeakChance + NewChance && unseen.Count > 0) { bucket = unseen; LastBucket = "nueva"; }
            else if (review.Count > 0) { bucket = review; LastBucket = "repaso"; }
            else if (unseen.Count > 0) { bucket = unseen; LastBucket = "nueva"; }
            else { bucket = weak; LastBucket = "débil"; }

            var chosen = PickWeighted(bucket, s =>
            {
                double w = s.level == tier.cefr ? 3.0 : 1.0;
                if (s.patternId == _lastPattern) w *= 0.3;
                if (_model != null) w *= 1.0 + _model.Weakness(s);
                return w;
            });

            _usedThisRun.Add(chosen.id);
            _lastPattern = chosen.patternId;
            _model?.MarkShown(chosen, RecentCapacity);
            return chosen;
        }

        // ------------------------------------------------------------------
        // Distractores
        // ------------------------------------------------------------------
        public List<WordEntry> PickDistractors(SentenceEntry sentence, int count, DifficultyTier tier)
        {
            var result = new List<WordEntry>();
            if (sentence == null || count <= 0) return result;

            var targetIds = new HashSet<string>(sentence.wordIds);
            var usedTexts = new HashSet<string>(sentence.wordIds.Select(id => _catalog.GetWord(id)?.text ?? id), StringComparer.OrdinalIgnoreCase);

            // 1) Los distractores pensados para esa oración (errores típicos), en orden aleatorio.
            var own = sentence.distractorIds.Select(_catalog.GetWord).Where(w => w != null).ToList();
            Shuffle(own);
            foreach (var w in own)
            {
                if (result.Count >= count) break;
                if (targetIds.Contains(w.id) || !usedTexts.Add(w.text)) continue;
                result.Add(w);
            }

            // 2) Relleno aleatorio: palabras de las mismas categorías que la oración (más creíbles).
            if (result.Count < count)
            {
                var categories = new HashSet<PartOfSpeech>(sentence.wordIds.Select(id => _catalog.GetWord(id)).Where(w => w != null).Select(w => w.pos));
                var maxLevel = tier != null ? tier.allowed.Max() : sentence.level;
                var pool = _catalog.AllWords.Where(w => categories.Contains(w.pos) && w.level <= maxLevel && !targetIds.Contains(w.id)).ToList();
                if (pool.Count < count) pool = _catalog.AllWords.Where(w => !targetIds.Contains(w.id)).ToList();
                Shuffle(pool);
                foreach (var w in pool)
                {
                    if (result.Count >= count) break;
                    if (!usedTexts.Add(w.text)) continue;
                    result.Add(w);
                }
            }
            return result;
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private T PickWeighted<T>(IList<T> items, Func<T, double> weight)
        {
            double total = 0;
            var weights = new double[items.Count];
            for (int i = 0; i < items.Count; i++) { weights[i] = Math.Max(0.0001, weight(items[i])); total += weights[i]; }
            double roll = _rng.NextDouble() * total;
            for (int i = 0; i < items.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0) return items[i];
            }
            return items[items.Count - 1];
        }
    }
}
