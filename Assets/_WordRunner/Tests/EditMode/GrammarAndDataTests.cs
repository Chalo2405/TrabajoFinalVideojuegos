// ============================================================================
// Pruebas de los patrones (datos), del catálogo JSON y del cálculo de estrellas.
// ============================================================================
using System.Linq;
using NUnit.Framework;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Words;
using WordRunner.Words.Analysis;

namespace WordRunner.Tests
{
    public class GrammarAndDataTests
    {
        [Test]
        public void Library_HasTheSixPatterns()
        {
            var ids = GrammarPatternLibrary.Default.All.Select(p => p.Id).ToArray();
            CollectionAssert.AreEquivalent(new[] { "S_BE_ADJ", "S_BE_NP", "S_BE_PP", "S_V", "S_V_O", "S_V_PP" }, ids);
        }

        [Test]
        public void Subject_Macro_ExpandsToPronounOrDeterminerNoun()
        {
            var p = GrammarPatternLibrary.Default.Get("S_BE_ADJ");
            Assert.AreEqual(2, p.Variants.Count);
            Assert.AreEqual(3, p.Variants[0].Count); // Pronoun Be Adjective
            Assert.AreEqual(4, p.Variants[1].Count); // Determiner? Noun Be Adjective
            Assert.IsTrue(p.Variants[1][0].Optional);
            Assert.IsTrue(p.Variants[1][1].IsSubjectHead);
        }

        [Test]
        public void Aligner_TranspositionCostsOne()
        {
            var p = GrammarPatternLibrary.Default.Get("S_BE_ADJ").Variants[0];
            var a = PatternAligner.Align(new[] { PartOfSpeech.Pronoun, PartOfSpeech.Adjective, PartOfSpeech.Be }, p);
            Assert.AreEqual(1, a.Cost);
            Assert.IsTrue(a.Ops.Any(o => o.Kind == AlignOpKind.Transpose));
        }

        [Test]
        public void Parse_InvalidCategory_Throws()
        {
            Assert.Throws<System.FormatException>(() =>
                GrammarPattern.Parse("BAD", "Pronoun Banana", GrammarPatternLibrary.DefaultMacros));
        }

        [Test]
        public void Catalog_ParsesEnumsAsStrings()
        {
            var c = WordCatalog.FromJson(
                "{\"words\":[{\"id\":\"w_i\",\"text\":\"I\",\"pos\":\"Pronoun\",\"level\":\"A1\",\"topic\":\"people\",\"frequency\":5}]}",
                "{\"sentences\":[{\"id\":\"s_x\",\"wordIds\":[\"w_i\"],\"patternId\":\"S_V\",\"level\":\"A2\",\"topic\":\"t\",\"distractorIds\":[],\"translationEs\":\"Yo\"}]}");
            Assert.AreEqual(PartOfSpeech.Pronoun, c.GetWord("w_i").pos);
            Assert.AreEqual(CefrLevel.A2, c.GetSentence("s_x").level);
            Assert.AreEqual(1, c.GetWordsByTopic("PEOPLE").Count());
            Assert.AreEqual(1, c.GetSentencesByLevel(CefrLevel.A2).Count());
        }

        [Test]
        public void Catalog_FromResources_IsValid()
        {
            var c = WordCatalog.LoadFromResources();
            Assert.Greater(c.AllWords.Count, 40);
            Assert.GreaterOrEqual(c.AllSentences.Count, 12);
            CollectionAssert.IsEmpty(c.Validate());
            // Todos los patrones usados por las oraciones existen.
            foreach (var s in c.AllSentences)
                Assert.IsNotNull(GrammarPatternLibrary.Default.Get(s.patternId), s.id);
        }

        [TestCase(0, 60f, 3)]
        [TestCase(1, 60f, 2)]
        [TestCase(0, 150f, 2)]
        [TestCase(3, 60f, 1)]
        [TestCase(0, 500f, 1)]
        public void Stars_DependOnMistakesAndTime(int mistakes, float time, int expected)
        {
            Assert.AreEqual(expected, StarCalculator.Calculate(mistakes, time, 120f, 0, 2));
        }
    }
}
