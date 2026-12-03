// ============================================================================
// Disparador de eventos de prueba. Permite ver el HUD y el feedback funcionando
// SIN el núcleo jugable: solo lanza eventos por el bus GameEvents.
//
//   F1 = recoger una palabra aleatoria del catálogo
//   F2 = descartar la última palabra recogida
//   F3 = oración correcta (falsa)
//   F4 = WrongOrder (falso)
//   F5 = MissingWord (falso)
//   F6 = ExtraWord (falso)
//   F7 = oración correcta falsa (suma XP y monedas)
//   F8 = LevelCompleted falso con 3 estrellas
//   F9 = sumar 100 XP
//
// F3-F6 montan solos una oración de ejemplo (nueva oración objetivo + palabras que
// entran una a una) y luego lanzan el SentenceAnalyzed correspondiente.
// Solo se debe añadir a escenas de prueba, no a Gameplay (F1 también muestra/oculta
// el DebugHUD del núcleo).
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using WordRunner.Core;
using WordRunner.Progression;
using WordRunner.Words;

namespace WordRunner.UI
{
    public class DebugEventTrigger : MonoBehaviour
    {
        [SerializeField] private bool showHelp = true;
        [Tooltip("F1-F6: HUD de la oración y feedback.")]
        [SerializeField] private bool enableSentenceKeys = true;
        [Tooltip("F7-F9: XP, monedas y pantalla de nivel completado.")]
        [SerializeField] private bool enableProgressionKeys = true;
        [Tooltip("Segundos entre una palabra y la siguiente al montar una oración de ejemplo.")]
        [SerializeField] private float wordInterval = 0.22f;
        [SerializeField] private int maxCollected = 8;

        private enum Scenario { Correct, WrongOrder, MissingWord, ExtraWord }

        private readonly List<WordEntry> _collected = new();
        private SentenceEntry _target;
        private bool _busy;
        private string _status = "";

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (enableSentenceKeys)
            {
                if (kb.f1Key.wasPressedThisFrame) CollectRandomWord();
                if (kb.f2Key.wasPressedThisFrame) DiscardLastWord();
                if (kb.f3Key.wasPressedThisFrame) Run(Scenario.Correct);
                if (kb.f4Key.wasPressedThisFrame) Run(Scenario.WrongOrder);
                if (kb.f5Key.wasPressedThisFrame) Run(Scenario.MissingWord);
                if (kb.f6Key.wasPressedThisFrame) Run(Scenario.ExtraWord);
            }
            if (enableProgressionKeys)
            {
                if (kb.f7Key.wasPressedThisFrame) FakeCorrectSentence();
                if (kb.f8Key.wasPressedThisFrame) FakeLevelCompleted();
                if (kb.f9Key.wasPressedThisFrame) AddXp(100);
            }
        }

        // ------------------------------------------------------------------
        // F7-F9: progresión
        // ------------------------------------------------------------------

        /// <summary>F7: lanza un SentenceAnalyzed correcto (el ProgressionManager da XP y monedas).</summary>
        public void FakeCorrectSentence()
        {
            var target = RandomSentence(2, 8);
            var words = target != null ? WordCatalog.Default.ResolveWords(target.wordIds) : new List<WordEntry>();
            GameEvents.RaiseSentenceAnalyzed(new SentenceAnalysisResult
            {
                isCorrect = true,
                patternId = target != null ? target.patternId : "S_V",
                target = target,
                submitted = words
            });
            _status = "F7: oración correcta falsa";
        }

        /// <summary>F8: lanza un LevelCompleted con 3 estrellas.</summary>
        public void FakeLevelCompleted()
        {
            GameEvents.RaiseLevelCompleted(new LevelResult
            {
                levelId = "debug_level",
                sentencesCorrect = 3,
                sentencesTotal = 3,
                mistakes = 0,
                timeSeconds = 47f,
                stars = 3
            });
            _status = "F8: nivel completado (3 estrellas)";
        }

        /// <summary>F9: suma XP directamente (para ver la barra y el banner LEVEL UP).</summary>
        public void AddXp(int amount)
        {
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.GrantXp(amount);
            _status = ProgressionManager.Instance != null ? $"F9: +{amount} XP" : "F9: no hay ProgressionManager en la escena";
        }

        // ------------------------------------------------------------------
        // F1 / F2: acciones sueltas
        // ------------------------------------------------------------------
        public void CollectRandomWord()
        {
            if (_busy || _collected.Count >= maxCollected) return;
            var words = WordCatalog.Default.AllWords;
            if (words.Count == 0) return;
            if (_target == null) SetTarget(RandomSentence(3, 6));
            Collect(words[Random.Range(0, words.Count)]);
            _status = "F1: palabra recogida";
        }

        public void DiscardLastWord()
        {
            if (_busy || _collected.Count == 0) return;
            var last = _collected[_collected.Count - 1];
            _collected.RemoveAt(_collected.Count - 1);
            GameEvents.RaiseWordDiscarded(last);
            _status = "F2: palabra descartada";
        }

        // ------------------------------------------------------------------
        // F3-F6: resultados falsos
        // ------------------------------------------------------------------
        private void Run(Scenario scenario)
        {
            if (_busy) return;
            StartCoroutine(RunScenario(scenario));
        }

        private IEnumerator RunScenario(Scenario scenario)
        {
            _busy = true;
            var catalog = WordCatalog.Default;

            SetTarget(RandomSentence(3, 6));
            if (_target == null) { _busy = false; yield break; }
            var sequence = catalog.ResolveWords(_target.wordIds);
            var errors = new List<SentenceError>();

            switch (scenario)
            {
                case Scenario.WrongOrder: MakeWrongOrder(sequence, errors); break;
                case Scenario.MissingWord: MakeMissing(sequence, errors); break;
                case Scenario.ExtraWord: MakeExtra(catalog, _target, sequence, errors); break;
            }
            _status = $"{scenario}: {string.Join(" ", sequence.Select(w => w.text))}";

            yield return new WaitForSecondsRealtime(0.4f); // deja ver la pista nueva
            foreach (var word in sequence)
            {
                Collect(word);
                yield return new WaitForSecondsRealtime(wordInterval);
            }
            yield return new WaitForSecondsRealtime(0.4f);

            var result = new SentenceAnalysisResult
            {
                isCorrect = errors.Count == 0,
                patternId = _target.patternId,
                target = _target,
                submitted = new List<WordEntry>(sequence),
                errors = errors
            };
            _collected.Clear(); // igual que el SentenceBuilder al enviar
            GameEvents.RaiseSentenceAnalyzed(result);
            _busy = false;
        }

        /// <summary>Intercambia dos palabras contiguas distintas (igual que una transposición del analizador).</summary>
        private static void MakeWrongOrder(List<WordEntry> sequence, List<SentenceError> errors)
        {
            var candidates = Enumerable.Range(0, sequence.Count - 1).Where(i => sequence[i].id != sequence[i + 1].id).ToList();
            if (candidates.Count == 0) return;
            int i = candidates[Random.Range(0, candidates.Count)];
            (sequence[i], sequence[i + 1]) = (sequence[i + 1], sequence[i]);

            var shouldGoFirst = sequence[i + 1];
            errors.Add(new SentenceError
            {
                type = SentenceErrorType.WrongOrder,
                position = i,
                expected = shouldGoFirst.pos,
                wordText = shouldGoFirst.text,
                hintEs = $"'{shouldGoFirst.text}' va antes de '{sequence[i].text}'"
            });
        }

        /// <summary>Quita una palabra (no la primera) y avisa dónde falta.</summary>
        private static void MakeMissing(List<WordEntry> sequence, List<SentenceError> errors)
        {
            int index = Random.Range(1, sequence.Count);
            var removed = sequence[index];
            sequence.RemoveAt(index);
            errors.Add(new SentenceError
            {
                type = SentenceErrorType.MissingWord,
                position = index,
                expected = removed.pos,
                wordText = removed.text,
                hintEs = $"Falta un {WordRunnerPalette.NameEs(removed.pos)} en esta posición"
            });
        }

        /// <summary>Añade un distractor de la oración (o una palabra cualquiera) en medio de ella.</summary>
        private static void MakeExtra(WordCatalog catalog, SentenceEntry target, List<WordEntry> sequence, List<SentenceError> errors)
        {
            var pool = catalog.ResolveWords(target.distractorIds).Where(w => sequence.All(s => s.id != w.id)).ToList();
            if (pool.Count == 0) pool = catalog.AllWords.Where(w => sequence.All(s => s.id != w.id)).ToList();
            var extra = pool[Random.Range(0, pool.Count)];
            int index = Random.Range(1, sequence.Count + 1);
            sequence.Insert(index, extra);
            errors.Add(new SentenceError
            {
                type = SentenceErrorType.ExtraWord,
                position = index,
                expected = null,
                wordText = extra.text,
                hintEs = $"Sobra la palabra '{extra.text}'"
            });
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------
        private void Collect(WordEntry word)
        {
            _collected.Add(word);
            GameEvents.RaiseWordCollected(word);
        }

        private void SetTarget(SentenceEntry sentence)
        {
            _target = sentence;
            _collected.Clear();
            GameEvents.RaiseTargetSentenceChanged(sentence);
        }

        private static SentenceEntry RandomSentence(int minWords, int maxWords)
        {
            var options = WordCatalog.Default.AllSentences
                .Where(s => s.wordIds.Length >= minWords && s.wordIds.Length <= maxWords).ToList();
            return options.Count == 0 ? null : options[Random.Range(0, options.Count)];
        }

        private void OnGUI()
        {
            if (!showHelp) return;
            float scale = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            var style = new GUIStyle(GUI.skin.label) { fontSize = 20, richText = true, normal = { textColor = WordRunnerPalette.Text } };
            GUI.Label(new Rect(20, 20, 640, 220),
                "<b>Pruebas de interfaz</b>\n" +
                "F1 recoger palabra   F2 descartar\n" +
                "F3 correcta   F4 WrongOrder\n" +
                "F5 MissingWord   F6 ExtraWord\n" +
                $"<color=#{WordRunnerPalette.ToRichHex(WordRunnerPalette.Warning)}>{_status}</color>", style);
        }
    }
}
