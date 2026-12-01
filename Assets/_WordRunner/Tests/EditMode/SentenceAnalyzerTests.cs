// ============================================================================
// Pruebas EditMode del analizador de oraciones (RF3).
// Window > General > Test Runner > EditMode > Run All
// Usan el catálogo real (Resources/Catalog) para validar también los datos.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WordRunner.Core;
using WordRunner.Words;
using WordRunner.Words.Analysis;

namespace WordRunner.Tests
{
    public class SentenceAnalyzerTests
    {
        private WordCatalog _catalog;
        private SentenceAnalyzer _analyzer;

        [OneTimeSetUp]
        public void LoadCatalog()
        {
            _catalog = WordCatalog.LoadFromResources();
            _analyzer = new SentenceAnalyzer(_catalog);
        }

        // ---------- utilidades ----------
        private List<WordEntry> W(params string[] ids) => ids.Select(id =>
        {
            var w = _catalog.GetWord(id);
            Assert.IsNotNull(w, $"La palabra '{id}' no existe en el catálogo");
            return w;
        }).ToList();

        private SentenceAnalysisResult Analyze(string sentenceId, params string[] wordIds)
        {
            var target = _catalog.GetSentence(sentenceId);
            Assert.IsNotNull(target, $"La oración '{sentenceId}' no existe");
            return _analyzer.Analyze(W(wordIds), target);
        }

        private static string Dump(SentenceAnalysisResult r) =>
            $"correct={r.isCorrect} pattern={r.patternId}\n" + string.Join("\n", r.errors.Select(e => e.ToString()));

        // =====================================================================
        // Correctas
        // =====================================================================

        [Test]
        public void Correct_ExactTarget_IsAccepted()
        {
            var r = Analyze("s_001", "w_i", "w_eat", "w_an", "w_apple");
            Assert.IsTrue(r.isCorrect, Dump(r));
            Assert.AreEqual("S_V_O", r.patternId);
            Assert.IsEmpty(r.errors);
        }

        [Test]
        public void Correct_VariantWithDifferentDeterminer_IsAccepted()
        {
            // "A cat is on the table" en lugar de "The cat is on the table".
            var r = Analyze("s_003", "w_a", "w_cat", "w_is", "w_on", "w_the", "w_table");
            Assert.IsTrue(r.isCorrect, Dump(r));
        }

        [Test]
        public void Correct_VariantWithDifferentPronoun_IsAccepted()
        {
            // "He is happy" en lugar de "She is happy": cambia una palabra funcional, no de contenido.
            var r = Analyze("s_002", "w_he", "w_is", "w_happy");
            Assert.IsTrue(r.isCorrect, Dump(r));
        }

        [Test]
        public void Correct_OptionalSlots_CostZero()
        {
            var birds = Analyze("s_004", "w_birds", "w_fly");          // S_V sin adverbio
            var runs = Analyze("s_007", "w_he", "w_runs", "w_fast");   // S_V con adverbio opcional
            Assert.IsTrue(birds.isCorrect, Dump(birds));
            Assert.IsTrue(runs.isCorrect, Dump(runs));
        }

        [Test]
        public void Correct_EveryCatalogSentence_IsAcceptedWithItsOwnWords()
        {
            Assert.IsEmpty(_catalog.Validate(), string.Join("\n", _catalog.Validate()));
            foreach (var s in _catalog.AllSentences)
            {
                var r = _analyzer.Analyze(_catalog.ResolveWords(s.wordIds), s);
                Assert.IsTrue(r.isCorrect, $"{s.id}: " + Dump(r));
                Assert.AreEqual(s.patternId, r.patternId, $"{s.id} debería encajar en su propio patrón");
            }
        }

        // =====================================================================
        // Desordenadas
        // =====================================================================

        [Test]
        public void WrongOrder_AdjectiveAfterNoun_GivesSpecificHint()
        {
            var r = Analyze("s_006", "w_it", "w_is", "w_a", "w_dog", "w_big");
            Assert.IsFalse(r.isCorrect);
            Assert.AreEqual(1, r.errors.Count, Dump(r));
            var e = r.errors[0];
            Assert.AreEqual(SentenceErrorType.WrongOrder, e.type);
            Assert.AreEqual(3, e.position);
            Assert.AreEqual(PartOfSpeech.Adjective, e.expected);
            Assert.AreEqual("big", e.wordText);
            Assert.AreEqual("El adjetivo va antes del sustantivo", e.hintEs);
        }

        [Test]
        public void WrongOrder_VerbBeforeSubject_IsTransposition()
        {
            var r = Analyze("s_002", "w_is", "w_she", "w_happy");
            Assert.IsFalse(r.isCorrect);
            Assert.AreEqual(1, r.errors.Count, Dump(r));
            Assert.AreEqual(SentenceErrorType.WrongOrder, r.errors[0].type);
            Assert.AreEqual(0, r.errors[0].position);
            StringAssert.StartsWith("El sujeto va antes", r.errors[0].hintEs);
        }

        [Test]
        public void WrongOrder_WordFarFromItsPlace_IsMergedIntoOneError()
        {
            // "Happy she is": no es un intercambio adyacente; sobra+falta se fusiona en "fuera de lugar".
            var r = Analyze("s_002", "w_happy", "w_she", "w_is");
            Assert.IsFalse(r.isCorrect);
            Assert.AreEqual(1, r.errors.Count, Dump(r));
            Assert.AreEqual(SentenceErrorType.WrongOrder, r.errors[0].type);
            Assert.AreEqual("happy", r.errors[0].wordText);
            StringAssert.Contains("después del verbo 'to be'", r.errors[0].hintEs);
        }

        // =====================================================================
        // Palabra faltante
        // =====================================================================

        [Test]
        public void Missing_Verb_AfterSubject()
        {
            var r = Analyze("s_001", "w_i", "w_an", "w_apple");
            Assert.IsFalse(r.isCorrect);
            var e = r.errors.Single(x => x.type == SentenceErrorType.MissingWord);
            Assert.AreEqual(PartOfSpeech.Verb, e.expected);
            Assert.AreEqual(1, e.position);
            Assert.AreEqual("eat", e.wordText);
            Assert.AreEqual("Falta un verbo después del sujeto", e.hintEs);
        }

        [Test]
        public void Missing_Determiner_InPrepositionalPhrase()
        {
            var r = Analyze("s_003", "w_the", "w_cat", "w_is", "w_on", "w_table");
            Assert.IsFalse(r.isCorrect);
            Assert.AreEqual(1, r.errors.Count, Dump(r));
            var e = r.errors[0];
            Assert.AreEqual(SentenceErrorType.MissingWord, e.type);
            Assert.AreEqual(PartOfSpeech.Determiner, e.expected);
            Assert.AreEqual(4, e.position);
            Assert.AreEqual("the", e.wordText);
            Assert.AreEqual("Falta un artículo después de la preposición", e.hintEs);
        }

        [Test]
        public void Missing_ContentWord_EvenIfAnotherPatternMatches()
        {
            // "I eat" encaja perfecto en S_V, pero no usa "apple": se explica con el patrón objetivo.
            var r = Analyze("s_001", "w_i", "w_eat");
            Assert.IsFalse(r.isCorrect);
            Assert.AreEqual("S_V_O", r.patternId);
            var e = r.errors.Single();
            Assert.AreEqual(SentenceErrorType.MissingWord, e.type);
            Assert.AreEqual(PartOfSpeech.Noun, e.expected);
            Assert.AreEqual("apple", e.wordText);
        }

        [Test]
        public void Missing_Subject_AtStart()
        {
            var r = Analyze("s_002", "w_is", "w_happy");
            Assert.IsFalse(r.isCorrect);
            var e = r.errors.Single();
            Assert.AreEqual(SentenceErrorType.MissingWord, e.type);
            Assert.AreEqual(0, e.position);
            Assert.AreEqual(PartOfSpeech.Pronoun, e.expected);
            Assert.AreEqual("Falta el sujeto al inicio de la oración", e.hintEs);
        }

        // =====================================================================
        // Palabra sobrante
        // =====================================================================

        [Test]
        public void Extra_DistractorAtEnd_MarksTheForeignWord()
        {
            var r = Analyze("s_002", "w_she", "w_is", "w_happy", "w_blue");
            Assert.IsFalse(r.isCorrect);
            Assert.AreEqual(1, r.errors.Count, Dump(r));
            var e = r.errors[0];
            Assert.AreEqual(SentenceErrorType.ExtraWord, e.type);
            Assert.AreEqual(3, e.position);
            Assert.AreEqual("blue", e.wordText);
            Assert.AreEqual("Sobra la palabra 'blue'", e.hintEs);
        }

        [Test]
        public void Extra_FunctionWord()
        {
            var r = Analyze("s_004", "w_birds", "w_is", "w_fly");
            Assert.IsFalse(r.isCorrect);
            var e = r.errors.Single();
            Assert.AreEqual(SentenceErrorType.ExtraWord, e.type);
            Assert.AreEqual("is", e.wordText);
        }

        [Test]
        public void Extra_WrongContentWordWithSameCategory()
        {
            // "She is sad": estructura perfecta, pero el adjetivo no es el del objetivo.
            var r = Analyze("s_002", "w_she", "w_is", "w_sad");
            Assert.IsFalse(r.isCorrect);
            var e = r.errors.Single();
            Assert.AreEqual(SentenceErrorType.ExtraWord, e.type);
            Assert.AreEqual(PartOfSpeech.Adjective, e.expected);
            Assert.AreEqual("sad", e.wordText);
        }

        // =====================================================================
        // Combinaciones
        // =====================================================================

        [Test]
        public void Combination_MissingBeAndExtraWord()
        {
            var r = Analyze("s_003", "w_the", "w_cat", "w_on", "w_the", "w_table", "w_big");
            Assert.IsFalse(r.isCorrect);
            Assert.IsTrue(r.errors.Any(e => e.type == SentenceErrorType.MissingWord && e.expected == PartOfSpeech.Be), Dump(r));
            Assert.IsTrue(r.errors.Any(e => e.type == SentenceErrorType.ExtraWord && e.wordText == "big"), Dump(r));
            // Los errores salen ordenados por posición.
            CollectionAssert.IsOrdered(r.errors.Select(e => e.position).ToList());
        }

        [Test]
        public void Combination_WrongOrderAndMissing()
        {
            // "apple I eat": el objeto va al principio y falta el artículo opcional (no cuenta).
            var r = Analyze("s_001", "w_apple", "w_i", "w_eat");
            Assert.IsFalse(r.isCorrect);
            Assert.IsTrue(r.errors.Any(e => e.type == SentenceErrorType.WrongOrder && e.wordText == "apple"), Dump(r));
        }

        [Test]
        public void Empty_Submission_IsIncorrect()
        {
            var r = _analyzer.Analyze(new List<WordEntry>(), _catalog.GetSentence("s_002"));
            Assert.IsFalse(r.isCorrect);
            Assert.IsNotEmpty(r.errors);
            Assert.IsTrue(r.errors.All(e => e.type == SentenceErrorType.MissingWord));
        }

        // =====================================================================
        // Concordancia (opcional)
        // =====================================================================

        [Test]
        public void Agreement_AAn()
        {
            var r = Analyze("s_001", "w_i", "w_eat", "w_a", "w_apple");
            Assert.IsFalse(r.isCorrect);
            var e = r.errors.Single();
            Assert.AreEqual(2, e.position);
            StringAssert.Contains("'an'", e.hintEs);
        }

        [Test]
        public void Agreement_BeWithPronoun()
        {
            var r = Analyze("s_002", "w_she", "w_are", "w_happy");
            Assert.IsFalse(r.isCorrect);
            var e = r.errors.Single();
            Assert.AreEqual("are", e.wordText);
            StringAssert.Contains("'is'", e.hintEs);
        }

        [Test]
        public void Agreement_ThirdPersonS_ReportedOnce()
        {
            var r = Analyze("s_007", "w_he", "w_run", "w_fast");
            Assert.IsFalse(r.isCorrect);
            var e = r.errors.Single(); // sin duplicar con el error de contenido
            Assert.AreEqual("run", e.wordText);
            StringAssert.Contains("'runs'", e.hintEs);
        }

        [Test]
        public void Agreement_CanBeDisabled()
        {
            var lenient = new SentenceAnalyzer(_catalog) { CheckAgreement = false };
            var r = lenient.Analyze(W("w_i", "w_eat", "w_a", "w_apple"), _catalog.GetSentence("s_001"));
            Assert.IsTrue(r.isCorrect, Dump(r));
        }
    }
}
