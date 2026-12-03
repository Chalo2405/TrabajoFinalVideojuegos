// ============================================================================
// Pruebas de ErrorPlacement: a qué chip apunta cada error del analizador real.
// ============================================================================
using System.Linq;
using NUnit.Framework;
using WordRunner.Core;
using WordRunner.UI;
using WordRunner.Words;
using WordRunner.Words.Analysis;

namespace WordRunner.Tests
{
    public class FeedbackPlacementTests
    {
        private WordCatalog _catalog;
        private SentenceAnalyzer _analyzer;

        [OneTimeSetUp]
        public void LoadCatalog()
        {
            _catalog = WordCatalog.LoadFromResources();
            _analyzer = new SentenceAnalyzer(_catalog);
        }

        private SentenceAnalysisResult Analyze(string sentenceId, params string[] wordIds)
        {
            var target = _catalog.GetSentence(sentenceId);
            Assert.IsNotNull(target, sentenceId);
            return _analyzer.Analyze(wordIds.Select(id => _catalog.GetWord(id)).ToList(), target);
        }

        private static SentenceError First(SentenceAnalysisResult r, SentenceErrorType type)
        {
            var error = r.errors.FirstOrDefault(e => e.type == type);
            Assert.IsNotNull(error, $"No hay error {type}: " + string.Join(" | ", r.errors));
            return error;
        }

        [Test]
        public void Transposition_PointsToTheChipThatMustGoFirst()
        {
            // "she happy is": 'is' (chip 2) debe ir en la posición 1.
            var r = Analyze("s_002", "w_she", "w_happy", "w_is");
            var move = ErrorPlacement.ResolveWrongOrder(r, First(r, SentenceErrorType.WrongOrder));
            Assert.AreEqual(2, move.Misplaced);
            Assert.AreEqual(1, move.Destination);
            Assert.IsTrue(move.IsSwap);
        }

        [Test]
        public void OutOfPlaceWord_UsesItsPositionInTheTargetSentence()
        {
            // "I eat apple an": 'an' (chip 3) pertenece a la posición 2.
            var r = Analyze("s_001", "w_i", "w_eat", "w_apple", "w_an");
            var move = ErrorPlacement.ResolveWrongOrder(r, First(r, SentenceErrorType.WrongOrder));
            Assert.AreEqual(3, move.Misplaced);
            Assert.AreEqual(2, move.Destination);
        }

        [Test]
        public void AdjectiveAfterNoun_IsSwapped()
        {
            var r = Analyze("s_006", "w_it", "w_is", "w_a", "w_dog", "w_big");
            var move = ErrorPlacement.ResolveWrongOrder(r, First(r, SentenceErrorType.WrongOrder));
            Assert.AreEqual(4, move.Misplaced);
            Assert.AreEqual(3, move.Destination);
            Assert.IsTrue(move.IsSwap);
        }

        [Test]
        public void ExtraWord_FindsTheChipThatIsTooMuch()
        {
            var r = Analyze("s_002", "w_she", "w_is", "w_happy", "w_fast");
            Assert.AreEqual(3, ErrorPlacement.ResolveExtra(r, First(r, SentenceErrorType.ExtraWord)));
        }

        [Test]
        public void MissingWord_GivesTheSlotWhereItBelongs()
        {
            var r = Analyze("s_002", "w_she", "w_is");
            Assert.AreEqual(2, ErrorPlacement.ResolveMissingSlot(r, First(r, SentenceErrorType.MissingWord)));
        }

        [Test]
        public void Placement_ToleratesEmptyResults()
        {
            var empty = new SentenceAnalysisResult { submitted = new System.Collections.Generic.List<WordEntry>() };
            var error = new SentenceError { type = SentenceErrorType.WrongOrder, position = 3 };
            Assert.IsFalse(ErrorPlacement.ResolveWrongOrder(empty, error).IsValid);
            Assert.AreEqual(-1, ErrorPlacement.ResolveExtra(empty, error));
            Assert.AreEqual(0, ErrorPlacement.ResolveMissingSlot(empty, error));
        }
    }
}
