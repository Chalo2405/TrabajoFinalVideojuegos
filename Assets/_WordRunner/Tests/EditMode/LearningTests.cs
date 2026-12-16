// ============================================================================
// Pruebas de la entrega final:
//   RF5  modelo de dominio (palabras, patrones, sub-destrezas)
//   Vidas: completar sube un nivel de inglés, perder las 3 vidas baja uno
//   RF6  dificultad dinámica: ayuda al fallar, desafío al acertar, vidas de vuelta
//   Generación aleatoria sin repetir (ContentSelector)
//   RF11 logros con condiciones compuestas y rachas
//   RF15 guardado versión 3 (aprendizaje) y migración desde la versión 2
//   RF10 audios TTS generados con sus tiempos por palabra
//   RF13 Audio Mixer con grupos, parámetros expuestos y snapshots
// ============================================================================
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using WordRunner.Core;
using WordRunner.Learning;
using WordRunner.Progression;
using WordRunner.Speech;
using WordRunner.Words;
using WordRunner.Words.Analysis;

namespace WordRunner.Tests
{
    public class LearningTests
    {
        private static WordCatalog Catalog => WordCatalog.Default;
        private static DifficultyConfig Config => DifficultyConfig.Default;

        // =====================================================================
        // RF6 - Dificultad dinámica
        // =====================================================================
        [Test]
        public void DifficultyConfig_HasSixTiers_FromA1ToA2_AndEveryTierHasEnoughSentences()
        {
            Assert.AreEqual(6, Config.TierCount);
            Assert.AreEqual(CefrLevel.A1, Config.Get(0).cefr);
            Assert.AreEqual(CefrLevel.A2, Config.Get(5).cefr);
            for (int i = 0; i < Config.TierCount; i++)
            {
                var tier = Config.Get(i);
                int available = Catalog.AllSentences.Count(tier.Allows);
                Assert.GreaterOrEqual(available, tier.sentencesPerStage * 3, $"{tier.nameEs}: solo {available} oraciones");
                if (i > 0) Assert.GreaterOrEqual(tier.speed, Config.Get(i - 1).speed, "La velocidad no baja al subir de nivel");
            }
        }

        [Test]
        public void Lives_CompletingAStage_PromotesOneEnglishLevel()
        {
            var d = new DifficultyDirector(Config);
            Assert.AreEqual(3, Config.rules.lives, "Cada nivel tiene 3 vidas");
            var change = d.RegisterStageCompleted();
            Assert.IsTrue(change.Promoted);
            Assert.AreEqual(1, d.Tier);
            for (int i = 0; i < 10; i++) d.RegisterStageCompleted();
            Assert.AreEqual(Config.MaxTier, d.Tier, "No pasa del último nivel");
        }

        [Test]
        public void Lives_LosingAStage_DemotesOneLevel_ButTheFirstLevelIsJustRetried()
        {
            var first = new DifficultyDirector(Config);
            var retry = first.RegisterStageFailed();
            Assert.IsFalse(retry.Changed, "En A1 · Inicial no hay nivel anterior: se reintenta");
            Assert.AreEqual(0, first.Tier);

            var d = new DifficultyDirector(Config, tier: 1);
            var change = d.RegisterStageFailed();
            Assert.IsTrue(change.Demoted, "Perder en el nivel 2 devuelve al nivel 1");
            Assert.AreEqual(0, d.Tier);
            Assert.IsTrue(d.PendingComeback);
            Assert.IsTrue(d.ConsumeComeback(d.RegisterStageCompleted()), "Recuperar el nivel cuenta como remontada");
        }

        [Test]
        public void Rf6_EachLostLife_MakesTheGameEasier_UntilTheHintAppears()
        {
            var d = new DifficultyDirector(Config, tier: 2);
            d.BeginStage();
            var normal = d.CurrentTier;
            Assert.AreEqual(Config.Get(2).distractors, normal.distractors);

            d.RegisterMistake();
            Assert.AreEqual(1, d.Assist);
            Assert.AreEqual(normal.distractors - 1, d.CurrentTier.distractors, "Menos distractores");
            Assert.Less(d.CurrentTier.speed, normal.speed, "Más lento");
            Assert.Less(d.CurrentTier.maxLength, normal.maxLength, "Oraciones más cortas");
            Assert.IsFalse(d.ShowsHint);

            d.RegisterMistake();
            Assert.AreEqual(2, d.Assist);
            Assert.IsTrue(d.ShowsHint, "Con mucha ayuda se muestra la primera palabra");
            d.RegisterMistake();
            Assert.AreEqual(Config.rules.maxAssist, d.Assist, "La ayuda tiene un máximo");
            Assert.GreaterOrEqual(d.CurrentTier.distractors, 0);
            Assert.GreaterOrEqual(d.CurrentTier.maxLength, d.CurrentTier.minLength);
        }

        [Test]
        public void Rf6_WithHelp_TwoCorrectSentencesInARow_GiveBackALife()
        {
            var d = new DifficultyDirector(Config, tier: 1);
            d.BeginStage();
            d.RegisterMistake();
            d.RegisterMistake();
            d.RegisterCorrect(firstTry: false, out bool restore1);
            Assert.IsFalse(restore1);
            d.RegisterCorrect(firstTry: true, out bool restore2);
            Assert.IsTrue(restore2, "Dos aciertos seguidos con ayuda devuelven una vida");
        }

        [Test]
        public void Rf6_PlayingWell_RemovesHelp_AndThenProposesAChallenge()
        {
            var d = new DifficultyDirector(Config, tier: 1);
            d.BeginStage();
            d.RegisterMistake();
            Assert.AreEqual(1, d.Assist);
            d.RegisterCorrect(true, out _);
            Assert.AreEqual(0, d.Assist, "Un acierto limpio quita la ayuda");
            for (int i = 0; i < Config.rules.challengeStreak; i++) d.RegisterCorrect(true, out _);
            Assert.IsTrue(d.IsChallenge, "Muchos aciertos limpios seguidos proponen un desafío");
            Assert.AreEqual(Config.Get(1).distractors + 1, d.CurrentTier.distractors, "Desafío: un distractor más");
            Assert.Greater(d.CurrentTier.speed, Config.Get(1).speed);
        }

        [Test]
        public void Rf6_AfterLosingAStage_TheNextAttemptStartsWithHelp()
        {
            var d = new DifficultyDirector(Config, tier: 2);
            d.RegisterStageFailed();
            d.BeginStage();
            Assert.Greater(d.Assist, 0, "Tras perder, el siguiente intento empieza con ayuda");
            d.RegisterStageCompleted();
            d.BeginStage();
            Assert.LessOrEqual(d.Assist, 0, "Tras completar, se juega sin ayuda");
        }

        [Test]
        public void Lives_LosingTheHighestLevel_LocksIt_UntilThePreviousIsCompletedAgain()
        {
            var d = new DifficultyDirector(Config, tier: 3); // en A2 · Inicial
            d.BeginStage();
            Assert.IsTrue(d.RegisterStageFailed().Demoted);
            Assert.AreEqual(2, d.Tier, "Baja a A1 · Avanzado: A2 · Inicial queda bloqueado");
            d.BeginStage(3);
            Assert.AreEqual(2, d.StageTier, "No se puede empezar un nivel bloqueado");
            d.RegisterStageCompleted();
            Assert.AreEqual(3, d.Tier, "Al superar el anterior se desbloquea otra vez");
        }

        [Test]
        public void Lives_ReplayingALowerLevel_NeverLosesTheUnlockedOnes()
        {
            var d = new DifficultyDirector(Config, tier: 4);
            d.BeginStage(1);
            Assert.AreEqual(1, d.StageTier);
            var won = d.RegisterStageCompleted();
            Assert.AreEqual(4, d.Tier, "Completar un nivel inferior no rebaja lo desbloqueado");
            Assert.AreEqual(2, won.newTier, "Siguiente nivel = el siguiente al repetido");

            d.BeginStage(1);
            var lost = d.RegisterStageFailed();
            Assert.AreEqual(4, d.Tier, "Perder un nivel inferior tampoco bloquea los de arriba");
            Assert.AreEqual(1, lost.newTier, "Se reintenta el mismo nivel");
        }

        [Test]
        public void Lives_AfterTwoLostStagesInARow_TheNextAttemptHasFiveHearts()
        {
            var d = new DifficultyDirector(Config, tier: 0);
            Assert.AreEqual(3, d.LivesForStage);
            d.BeginStage(); d.RegisterStageFailed();
            Assert.AreEqual(3, d.LivesForStage, "Una derrota: siguen siendo 3");
            d.BeginStage(); d.RegisterStageFailed();
            Assert.AreEqual(Config.rules.extraLives, d.LivesForStage, "Dos derrotas seguidas: 5 vidas");
            Assert.AreEqual(5, Config.rules.extraLives);
            d.BeginStage(); d.RegisterStageCompleted();
            Assert.AreEqual(3, d.LivesForStage, "Al superar el nivel se vuelve a 3 vidas");
        }

        [Test]
        public void Difficulty_JumpToTier_StartsThere()
        {
            var d = new DifficultyDirector(Config);
            d.JumpToTier(3);
            Assert.AreEqual(3, d.Tier);
            Assert.AreEqual(CefrLevel.A2, d.CurrentTier.cefr);
        }

        // =====================================================================
        // RF5 - Modelo de dominio
        // =====================================================================
        private static SentenceAnalysisResult Analyze(SentenceEntry target, IEnumerable<string> ids) =>
            new SentenceAnalyzer(Catalog).Analyze(Catalog.ResolveWords(ids), target);

        [Test]
        public void PlayerModel_CorrectSentence_RaisesWordsPatternAndBothSkills()
        {
            var model = new PlayerModel(new LearningSaveData(), Catalog);
            var s = Catalog.GetSentence("s_001");
            model.Record(Analyze(s, s.wordIds));
            foreach (var id in s.wordIds) Assert.Greater(model.WordMastery(id), 0.4f, id);
            Assert.Greater(model.PatternMastery(s.patternId), 0.4f);
            Assert.Greater(model.Vocabulary.value, 0f);
            Assert.Greater(model.WordOrder.value, 0f);
        }

        [Test]
        public void PlayerModel_WrongOrder_LowersWordOrder_ButNotVocabulary()
        {
            var model = new PlayerModel(new LearningSaveData(), Catalog);
            var s = Catalog.GetSentence("s_001");
            for (int i = 0; i < 3; i++) model.Record(Analyze(s, s.wordIds));
            float vocab = model.Vocabulary.value, order = model.WordOrder.value;

            var swapped = s.wordIds.ToList();
            (swapped[0], swapped[1]) = (swapped[1], swapped[0]);
            var result = Analyze(s, swapped);
            Assume.That(result.errors.All(e => e.type == SentenceErrorType.WrongOrder), "El análisis debe ver solo orden");
            model.Record(result);
            Assert.Less(model.WordOrder.value, order, "El orden de palabras baja");
            Assert.GreaterOrEqual(model.Vocabulary.value, vocab, "El vocabulario no se castiga por un error de orden");
        }

        [Test]
        public void PlayerModel_MissingWord_LowersVocabulary_AndBlamesThatWord()
        {
            var model = new PlayerModel(new LearningSaveData(), Catalog);
            var s = Catalog.GetSentence("s_001");
            model.Record(Analyze(s, s.wordIds));
            float before = model.WordMastery(s.wordIds.Last());
            model.Record(Analyze(s, s.wordIds.Take(s.wordIds.Length - 1)));
            Assert.Less(model.WordMastery(s.wordIds.Last()), before, "La palabra que faltó pierde dominio");
            Assert.Greater(model.Weakness(s), 0f, "La oración pasa a ser 'débil' (para reforzar)");
            CollectionAssert.Contains(model.WeakestWords(2).Select(w => w.id).ToList(), s.wordIds.Last(), "Aparece entre las palabras para reforzar");
        }

        // =====================================================================
        // Generación aleatoria sin repetir
        // =====================================================================
        [Test]
        public void Selector_RespectsTheTier_AndNeverRepeatsInARun()
        {
            var model = new PlayerModel(new LearningSaveData(), Catalog);
            var selector = new ContentSelector(Catalog, model, new System.Random(7));
            var tier = Config.Get(1);
            int available = Catalog.AllSentences.Count(tier.Allows);
            var seen = new HashSet<string>();
            for (int i = 0; i < available; i++)
            {
                var s = selector.NextSentence(tier);
                Assert.IsTrue(tier.Allows(s), $"{s.id} no es de {tier.nameEs}");
                Assert.IsTrue(seen.Add(s.id), $"{s.id} se repitió antes de agotar el nivel");
            }
        }

        [Test]
        public void Selector_DifferentSeeds_GiveDifferentStages()
        {
            string Stage(int seed)
            {
                var sel = new ContentSelector(Catalog, new PlayerModel(new LearningSaveData(), Catalog), new System.Random(seed));
                return string.Join(",", Enumerable.Range(0, 4).Select(_ => sel.NextSentence(Config.Get(2)).id));
            }
            var stages = new HashSet<string>(Enumerable.Range(1, 6).Select(Stage));
            Assert.GreaterOrEqual(stages.Count, 5, "Cada partida debe ser distinta");
        }

        [Test]
        public void Selector_AvoidsSentencesSeenInRecentRuns()
        {
            var data = new LearningSaveData();
            var model = new PlayerModel(data, Catalog);
            var tier = Config.Get(0);
            var first = new ContentSelector(Catalog, model, new System.Random(1));
            var run1 = Enumerable.Range(0, 3).Select(_ => first.NextSentence(tier).id).ToList();
            CollectionAssert.AreEquivalent(run1, data.recentSentences, "Se guardan las oraciones vistas");

            var second = new ContentSelector(Catalog, model, new System.Random(1)); // misma semilla
            var run2 = Enumerable.Range(0, 3).Select(_ => second.NextSentence(tier).id).ToList();
            CollectionAssert.IsEmpty(run1.Intersect(run2), "La partida siguiente no repite las oraciones recientes");
        }

        [Test]
        public void Selector_ReinforcesWeakContent()
        {
            var data = new LearningSaveData();
            var model = new PlayerModel(data, Catalog);
            var tier = Config.Get(1);
            // El jugador falla mucho el patrón S_BE_PP: debe aparecer más que su proporción normal.
            data.patterns["S_BE_PP"] = new MasteryStat { value = 0.1f, seen = 6, correct = 1 };
            var pool = Catalog.AllSentences.Where(tier.Allows).ToList();
            float baseShare = pool.Count(s => s.patternId == "S_BE_PP") / (float)pool.Count;

            int weakPicks = 0, total = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var sel = new ContentSelector(Catalog, new PlayerModel(data, Catalog), new System.Random(seed));
                data.recentSentences.Clear();
                if (sel.NextSentence(tier).patternId == "S_BE_PP") weakPicks++;
                total++;
            }
            Assert.Greater(weakPicks / (float)total, baseShare, "Lo débil se refuerza más de lo que saldría al azar");
        }

        [Test]
        public void Selector_Distractors_AreUnique_NotInTheSentence_AndMatchTheTierCount()
        {
            var sel = new ContentSelector(Catalog, null, new System.Random(3));
            foreach (var s in Catalog.AllSentences.Take(40))
            {
                var tier = Config.Get(5);
                var d = sel.PickDistractors(s, tier.distractors, tier);
                Assert.AreEqual(tier.distractors, d.Count, s.id);
                Assert.IsFalse(d.Any(w => s.wordIds.Contains(w.id)), $"{s.id}: un distractor es una palabra de la oración");
                Assert.AreEqual(d.Count, d.Select(w => w.text.ToLowerInvariant()).Distinct().Count(), $"{s.id}: distractores repetidos");
            }
        }

        // =====================================================================
        // RF11 - Logros con condiciones compuestas
        // =====================================================================
        private const string TrioJson = @"{ ""achievements"": [
            { ""id"": ""trio"", ""title"": ""Trío"", ""condition"": { ""streak"": { ""scope"": ""stage"", ""count"": 3, ""where"": { ""all"": [
                { ""stat"": ""stage.mistakes"", ""max"": 0 }, { ""stat"": ""stage.secondsPerSentence"", ""max"": 25 } ] } } } },
            { ""id"": ""mixto"", ""title"": ""Mixto"", ""condition"": { ""all"": [ { ""stat"": ""stagesCompleted"", ""min"": 2 },
                { ""any"": [ { ""stat"": ""coins"", ""min"": 999 }, { ""stat"": ""orderSkill"", ""min"": 0.5 } ] } ] } } ] }";

        private static StatBag Stage(int mistakes, float secondsPerSentence) =>
            new StatBag().Set("stage.mistakes", mistakes).Set("stage.secondsPerSentence", secondsPerSentence);

        [Test]
        public void Achievements_StreakOfThreePerfectFastStages_UnlocksOnlyWhenConsecutive()
        {
            var data = new LearningSaveData();
            var tracker = new AchievementTracker(AchievementCatalog.FromJson(TrioJson), data);
            Assert.IsEmpty(tracker.Process("stage", Stage(0, 20)));
            Assert.IsEmpty(tracker.Process("stage", Stage(0, 20)));
            Assert.IsEmpty(tracker.Process("stage", Stage(1, 20)), "Un error rompe la racha");
            Assert.IsEmpty(tracker.Process("stage", Stage(0, 40)), "Demasiado lento: tampoco cuenta");
            Assert.IsEmpty(tracker.Process("stage", Stage(0, 20)));
            Assert.IsEmpty(tracker.Process("stage", Stage(0, 20)));
            var unlocked = tracker.Process("stage", Stage(0, 18));
            Assert.AreEqual("trio", unlocked.Single().id);
            Assert.IsTrue(tracker.IsUnlocked("trio"));
            Assert.IsEmpty(tracker.Process("stage", Stage(0, 18)), "No se desbloquea dos veces");
        }

        [Test]
        public void Achievements_AllAndAny_CombineLifetimeStats()
        {
            var data = new LearningSaveData();
            var tracker = new AchievementTracker(AchievementCatalog.FromJson(TrioJson), data);
            var stats = new StatBag().Set("stagesCompleted", 2).Set("coins", 10).Set("orderSkill", 0.3f);
            Assert.IsEmpty(tracker.Process(null, stats), "Falta la segunda parte (any)");
            stats.Set("orderSkill", 0.6f);
            Assert.AreEqual("mixto", tracker.Process(null, stats).Single().id);
        }

        [Test]
        public void Achievements_GameCatalog_IsValid_AndShowsStreakProgress()
        {
            var catalog = AchievementCatalog.Default;
            Assert.GreaterOrEqual(catalog.achievements.Count, 8);
            Assert.AreEqual(catalog.achievements.Count, catalog.achievements.Select(a => a.id).Distinct().Count(), "Ids únicos");
            Assert.IsTrue(catalog.achievements.All(a => a.condition != null && !string.IsNullOrEmpty(a.title) && !string.IsNullOrEmpty(a.description)));
            Assert.IsTrue(catalog.achievements.Any(a => a.condition.streak != null && a.condition.streak.where?.all != null),
                "Debe existir al menos un logro con racha y condición compuesta");

            var data = new LearningSaveData();
            var tracker = new AchievementTracker(catalog, data);
            tracker.Process("stage", Stage(0, 10).Set("stage.time", 30).Set("stage.tier", 0).Set("stage.stars", 3));
            var progress = tracker.Progress(catalog.Get("trio_perfecto"), new StatBag());
            Assert.AreEqual(1f, progress.current);
            Assert.AreEqual(3f, progress.target);
        }

        // =====================================================================
        // RF15 - Guardado versión 3
        // =====================================================================
        [Test]
        public void Save_V3_PersistsTheWholeLearningProfile()
        {
            string dir = Path.Combine(Path.GetTempPath(), "wr_learning_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var store = new JsonFileProgressStore(dir, migrateLegacy: false);
                var profile = new LearningProfile(store.LoadLearning(), store, Catalog, Config);
                var s = Catalog.GetSentence("s_001");
                profile.Model.Record(Analyze(s, s.wordIds));
                profile.Model.MarkShown(s, ContentSelector.RecentCapacity);
                profile.Difficulty.RegisterStageCompleted();
                profile.Data.achievements.Add("primer_paso");
                profile.Data.stats.stagesCompleted = 4;
                profile.Save();

                var reloaded = new JsonFileProgressStore(dir, migrateLegacy: false);
                Assert.AreEqual("principal", reloaded.LoadedFrom);
                var data = reloaded.LoadLearning();
                Assert.AreEqual(1, data.currentTier, "Nivel de inglés");
                Assert.AreEqual(1, data.highestTier);
                Assert.Greater(data.words[s.wordIds[0]].value, 0f, "Dominio por palabra");
                Assert.Greater(data.patterns[s.patternId].value, 0f, "Dominio por patrón");
                Assert.Greater(data.vocabulary.seen, 0, "Sub-destreza vocabulario");
                Assert.Contains("s_001", data.recentSentences);
                Assert.Contains("primer_paso", data.achievements);
                Assert.AreEqual(4, data.stats.stagesCompleted);
                StringAssert.Contains($"\"version\": {JsonFileProgressStore.CurrentVersion}", File.ReadAllText(reloaded.SavePath));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void Save_V2File_IsMigratedToV3_KeepingProgressAndAchievements()
        {
            var v2 = new JsonFileProgressStore.SaveData
            {
                version = 2, level = 3, coins = 50,
                stars = new Dictionary<string, int> { { "level_01", 3 } },
                achievements = new List<string> { "primer_paso" },
                learning = null
            };
            JsonFileProgressStore.Migrate(v2);
            Assert.AreEqual(JsonFileProgressStore.CurrentVersion, v2.version);
            Assert.IsNotNull(v2.characters, "v4: aparece la tienda");
            Assert.AreEqual(WordRunner.Characters.CharacterCatalog.DefaultId, v2.characters.selected);
            Assert.IsNotNull(v2.learning);
            Assert.AreEqual(1, v2.learning.currentTier, "Un nivel fijo completado equivale a A1 · Básico");
            Assert.Contains("primer_paso", v2.learning.achievements);
            Assert.AreEqual(50, v2.coins, "La economía se conserva");
        }

        // =====================================================================
        // RF10 - Voz (TTS) y RF13 - Audio Mixer
        // =====================================================================
        [Test]
        public void Tts_EverySentenceAndWord_HasAudio_AndOneStartTimePerWord()
        {
            foreach (var s in Catalog.AllSentences)
            {
                Assert.IsTrue(TtsSpeaker.HasAudio(s.id), $"Falta el audio de {s.id} (ejecuta Tools/GenerateTts.ps1)");
                var starts = TtsSpeaker.WordStarts(s.id);
                Assert.IsNotNull(starts, s.id);
                Assert.AreEqual(s.wordIds.Length, starts.Length, $"{s.id}: un instante por palabra");
                for (int i = 1; i < starts.Length; i++) Assert.Greater(starts[i], starts[i - 1], $"{s.id}: tiempos crecientes");
            }
            foreach (var w in Catalog.AllWords)
                Assert.IsNotNull(Resources.Load<AudioClip>($"TTS/words/{w.id}"), $"Falta el audio de la palabra {w.id}");
        }

        [Test]
        public void Mixer_HasMusicSfxVoiceGroups_ExposedVolumes_AndPerformanceSnapshots()
        {
            var mixer = Resources.Load<AudioMixer>(AudioMixerRouter.ResourcePath);
            Assert.IsNotNull(mixer, "Falta Resources/Audio/WordRunnerMixer.mixer (WordRunner/Audio/Crear Audio Mixer)");
            foreach (var g in new[] { "Music", "SFX", "Voice" })
                Assert.IsTrue(mixer.FindMatchingGroups(g).Any(x => x.name == g), $"Falta el grupo {g}");
            foreach (var p in new[] { AudioMixerRouter.MusicParam, AudioMixerRouter.SfxParam, AudioMixerRouter.VoiceParam })
                Assert.IsTrue(mixer.GetFloat(p, out _), $"Falta el parámetro expuesto {p}");
            foreach (var snap in new[] { "Normal", "Tension", "Triumph" })
                Assert.IsNotNull(mixer.FindSnapshot(snap), $"Falta el snapshot {snap}");
            Assert.AreEqual(-80f, AudioMixerRouter.LinearToDb(0f));
            Assert.AreEqual(0f, AudioMixerRouter.LinearToDb(1f), 0.001f);
        }
    }
}
