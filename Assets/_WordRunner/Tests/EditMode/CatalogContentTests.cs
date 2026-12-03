// ============================================================================
// Pruebas del contenido del catálogo (RF4) y de la herramienta de validación.
// Window > General > Test Runner > EditMode > Run All
// ============================================================================
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Words;
using WordRunner.Words.Analysis;

namespace WordRunner.Tests
{
    public class CatalogContentTests
    {
        private static CatalogReport ValidateRealCatalog()
        {
            var words = Resources.Load<TextAsset>(WordCatalog.WordsResourcePath);
            var sentences = Resources.Load<TextAsset>(WordCatalog.SentencesResourcePath);
            Assert.IsNotNull(words, "Falta Resources/Catalog/words.json");
            Assert.IsNotNull(sentences, "Falta Resources/Catalog/sentences.json");
            return CatalogValidator.ValidateJson(words.text, sentences.text);
        }

        // ---------- el catálogo real ----------

        [Test]
        public void RealCatalog_HasNoErrors()
        {
            var report = ValidateRealCatalog();
            Assert.IsFalse(report.HasErrors, report.FullText());
        }

        [Test]
        public void RealCatalog_MeetsMinimumSizes()
        {
            var report = ValidateRealCatalog();
            Assert.GreaterOrEqual(report.WordCount, CatalogValidator.MinWords);
            Assert.GreaterOrEqual(report.SentenceCount, CatalogValidator.MinSentences);
        }

        [Test]
        public void RealCatalog_CoversEveryPartOfSpeechAndRequiredTopic()
        {
            var c = WordCatalog.LoadFromResources();
            foreach (PartOfSpeech pos in System.Enum.GetValues(typeof(PartOfSpeech)))
                Assert.IsTrue(c.AllWords.Any(w => w.pos == pos), $"Falta la categoría {pos}");
            foreach (var topic in CatalogValidator.RequiredTopics)
            {
                Assert.IsTrue(c.GetWordsByTopic(topic).Any(), $"Faltan palabras del tema {topic}");
                Assert.IsTrue(c.GetSentencesByTopic(topic).Any(), $"Faltan oraciones del tema {topic}");
            }
        }

        [Test]
        public void RealCatalog_HasAgreementFormsNeededByThePatterns()
        {
            var c = WordCatalog.LoadFromResources();
            foreach (var id in new[] { "w_am", "w_is", "w_are", "w_a", "w_an", "w_the", "w_my", "w_your" })
                Assert.IsNotNull(c.GetWord(id), $"Falta {id}");
            // Verbos con forma base y con -s.
            foreach (var pair in new[] { ("w_eat", "w_eats"), ("w_run", "w_runs"), ("w_go", "w_goes"), ("w_have", "w_has"), ("w_study", "w_studies") })
            {
                Assert.IsNotNull(c.GetWord(pair.Item1), $"Falta {pair.Item1}");
                Assert.IsNotNull(c.GetWord(pair.Item2), $"Falta {pair.Item2}");
            }
        }

        [Test]
        public void RealCatalog_EveryPatternHasSeveralSentences()
        {
            var c = WordCatalog.LoadFromResources();
            foreach (var pattern in GrammarPatternLibrary.Default.All)
                Assert.GreaterOrEqual(c.AllSentences.Count(s => s.patternId == pattern.Id), 6, pattern.Id);
        }

        [Test]
        public void RealCatalog_EverySentenceHasTwoToFourDistractorsAndATranslation()
        {
            var c = WordCatalog.LoadFromResources();
            foreach (var s in c.AllSentences)
            {
                Assert.That(s.distractorIds.Length, Is.InRange(2, 4), s.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(s.translationEs), s.id);
            }
        }

        // ---------- la herramienta de validación ----------

        private const string Words =
            "{\"words\":[" +
            "{\"id\":\"w_she\",\"text\":\"she\",\"pos\":\"Pronoun\",\"level\":\"A1\",\"topic\":\"people\",\"frequency\":5}," +
            "{\"id\":\"w_is\",\"text\":\"is\",\"pos\":\"Be\",\"level\":\"A1\",\"topic\":\"grammar\",\"frequency\":5}," +
            "{\"id\":\"w_happy\",\"text\":\"happy\",\"pos\":\"Adjective\",\"level\":\"A1\",\"topic\":\"feelings\",\"frequency\":5}," +
            "{\"id\":\"w_cat\",\"text\":\"cat\",\"pos\":\"Noun\",\"level\":\"A1\",\"topic\":\"animals\",\"frequency\":5}]}";

        private static string Sentence(string id, string wordIds, string pattern = "S_BE_ADJ", string distractors = "\"w_cat\",\"w_is\"") =>
            "{\"sentences\":[{\"id\":\"" + id + "\",\"wordIds\":[" + wordIds + "],\"patternId\":\"" + pattern +
            "\",\"level\":\"A1\",\"topic\":\"feelings\",\"distractorIds\":[" + distractors + "],\"translationEs\":\"Ella está feliz\"}]}";

        [Test]
        public void Validator_AcceptsAValidSentence()
        {
            var r = CatalogValidator.ValidateJson(Words, Sentence("s_x", "\"w_she\",\"w_is\",\"w_happy\""));
            Assert.AreEqual(0, r.ErrorCount, r.FullText());
        }

        [Test]
        public void Validator_ReportsMissingWordIds()
        {
            var r = CatalogValidator.ValidateJson(Words, Sentence("s_x", "\"w_she\",\"w_is\",\"w_nope\""));
            Assert.IsTrue(r.Issues.Any(i => i.Message.Contains("w_nope")), r.FullText());
        }

        [Test]
        public void Validator_ReportsMissingDistractors()
        {
            var r = CatalogValidator.ValidateJson(Words, Sentence("s_x", "\"w_she\",\"w_is\",\"w_happy\"", distractors: "\"w_ghost\",\"w_cat\""));
            Assert.IsTrue(r.Issues.Any(i => i.Severity == IssueSeverity.Error && i.Message.Contains("w_ghost")), r.FullText());
        }

        [Test]
        public void Validator_ReportsPatternMismatch()
        {
            // "she is cat" no cumple S_BE_ADJ (falta el adjetivo).
            var r = CatalogValidator.ValidateJson(Words, Sentence("s_x", "\"w_she\",\"w_is\",\"w_cat\""));
            Assert.IsTrue(r.Issues.Any(i => i.Severity == IssueSeverity.Error && i.Message.Contains("S_BE_ADJ")), r.FullText());
        }

        [Test]
        public void Validator_ReportsDuplicateIds()
        {
            string dupWords = Words.Replace("{\"id\":\"w_cat\"", "{\"id\":\"w_is\"");
            var r = CatalogValidator.ValidateJson(dupWords, Sentence("s_x", "\"w_she\",\"w_is\",\"w_happy\""));
            Assert.IsTrue(r.Issues.Any(i => i.Severity == IssueSeverity.Error && i.Message.Contains("duplicado")), r.FullText());
        }

        [Test]
        public void Validator_ReportsUnknownPattern()
        {
            var r = CatalogValidator.ValidateJson(Words, Sentence("s_x", "\"w_she\",\"w_is\",\"w_happy\"", pattern: "S_NOPE"));
            Assert.IsTrue(r.Issues.Any(i => i.Severity == IssueSeverity.Error && i.Message.Contains("S_NOPE")), r.FullText());
        }

        [Test]
        public void Validator_SummaryCountsByLevelTopicAndPattern()
        {
            var r = CatalogValidator.ValidateJson(Words, Sentence("s_x", "\"w_she\",\"w_is\",\"w_happy\""));
            Assert.AreEqual(4, r.WordCount);
            Assert.AreEqual(4, r.WordsByLevel["A1"]);
            Assert.AreEqual(1, r.WordsByTopic["animals"]);
            Assert.AreEqual(1, r.SentencesByPattern["S_BE_ADJ"]);
            Assert.AreEqual(1, r.SentencesByLevel["A1"]);
        }

        [Test]
        public void Validator_ReportsInvalidJson()
        {
            var r = CatalogValidator.ValidateJson("{ esto no es json", "{}");
            Assert.IsTrue(r.HasErrors);
        }
    }
}
