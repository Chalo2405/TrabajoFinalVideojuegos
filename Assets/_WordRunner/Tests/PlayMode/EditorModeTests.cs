// ============================================================================
// Pruebas del modo editor de la oración, del cupo de palabras y de la pantalla
// de controles del menú de pausa. Perfil aislado (no tocan el guardado real).
// ============================================================================
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Player;
using WordRunner.UI;
using WordRunner.Words;

namespace WordRunner.Tests
{
    public class EditorModeTests
    {
        [SetUp]
        public void Setup()
        {
            UiTestSupport.BeginIsolatedProfile();
            SceneFlow.NotifyLevelStarted(-1);
        }

        [TearDown] public void Teardown() => UiTestSupport.EndIsolatedProfile("tier_0", "tier_1");

        private static IEnumerator OpenGameplay()
        {
            SceneManager.LoadScene(SceneFlow.GameplayScene);
            float timeout = 6f;
            while ((GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || SentenceBuilder.Active?.Target == null) && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(SentenceBuilder.Active?.Target);
            yield return new WaitForSecondsRealtime(0.6f);
        }

        [UnityTest]
        public IEnumerator Capacity_OnlyAsManyWordsAsTheSentenceHas_CanBeCollected()
        {
            yield return OpenGameplay();
            var builder = SentenceBuilder.Active;
            var target = builder.Target;
            Assert.AreEqual(target.wordIds.Length, builder.Capacity);

            foreach (var w in WordCatalog.Default.ResolveWords(target.wordIds)) GameEvents.RaiseWordCollected(w);
            Assert.IsTrue(builder.IsFull);
            Assert.IsFalse(builder.CanAccept, "Con el cupo lleno no se puede recoger otra palabra");
            GameEvents.RaiseWordCollected(WordCatalog.Default.AllWords.First(w => !target.wordIds.Contains(w.id)));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(target.wordIds.Length, builder.Words.Count, "La palabra de más no entra");
            Assert.AreEqual(target.wordIds.Length, SentenceHUD.Instance.LiveChips.Count);
            Assert.IsTrue(SentenceHUD.Instance.FullHintVisible, "Debe avisar que la oración está completa");
        }

        [UnityTest]
        public IEnumerator EditMode_ReordersTheSentence_WithoutDroppingWords_AndFreezesThePlayer()
        {
            yield return OpenGameplay();
            var builder = SentenceBuilder.Active;
            var target = builder.Target;
            var player = Object.FindFirstObjectByType<PlayerController>();

            // Recoge las palabras al revés (orden incorrecto).
            foreach (var w in WordCatalog.Default.ResolveWords(target.wordIds.Reverse())) GameEvents.RaiseWordCollected(w);
            yield return new WaitForSecondsRealtime(0.4f);

            // Tab activa el modo editor.
            yield return UiTestSupport.Press(Key.Tab);
            Assert.IsTrue(builder.IsEditing, "Tab debía activar el modo editor");
            Assert.IsFalse(player.ControlEnabled, "En el editor el jugador se queda quieto");
            Assert.IsTrue(SentenceHUD.Instance.EditBannerVisible);
            Assert.AreEqual(target.wordIds.Length - 1, builder.Cursor, "La selección empieza en la última palabra");

            // A mueve la selección; Espacio agarra la palabra.
            yield return UiTestSupport.Press(Key.A);
            Assert.AreEqual(target.wordIds.Length - 2, builder.Cursor, "A mueve la selección a la izquierda");
            yield return UiTestSupport.Press(Key.Space);
            Assert.IsTrue(builder.Grabbed, "Espacio agarra la palabra");
            Assert.IsTrue(SentenceHUD.Instance.LiveChips[builder.Cursor].EditGrabbed);
            yield return UiTestSupport.Press(Key.Space);
            Assert.IsFalse(builder.Grabbed);

            // Ordena la oración moviendo palabras (sin soltarlas en el mundo).
            int discarded = 0;
            void OnDiscard(WordEntry _) => discarded++;
            GameEvents.WordDiscarded += OnDiscard;
            try
            {
                for (int i = 0; i < target.wordIds.Length; i++)
                {
                    int j = Enumerable.Range(i, builder.Words.Count - i).First(k => builder.Words[k].id == target.wordIds[i]);
                    builder.MoveWord(j, i);
                }
            }
            finally { GameEvents.WordDiscarded -= OnDiscard; }
            yield return null;
            Assert.AreEqual(0, discarded, "Ninguna palabra vuelve al mundo");
            CollectionAssert.AreEqual(target.wordIds, builder.Words.Select(w => w.id).ToArray());
            CollectionAssert.AreEqual(target.wordIds, SentenceHUD.Instance.LiveChips.Select(c => c.Word.id).ToArray(), "Los chips del HUD siguen el nuevo orden");

            var result = builder.Submit();
            Assert.IsTrue(result.isCorrect, "La oración ordenada en el editor es correcta");
            Assert.IsFalse(builder.IsEditing, "Enviar sale del modo editor");
            Assert.IsTrue(player.ControlEnabled, "El jugador vuelve a moverse");
        }

        [UnityTest]
        public IEnumerator EditMode_DiscardRemovesTheSelectedWord_AndTabExits()
        {
            yield return OpenGameplay();
            var builder = SentenceBuilder.Active;
            var words = WordCatalog.Default.ResolveWords(builder.Target.wordIds.Take(2)).ToList();
            foreach (var w in words) GameEvents.RaiseWordCollected(w);
            builder.SetEditing(true);
            builder.MoveCursor(-1);
            Assert.AreEqual(0, builder.Cursor);
            builder.DiscardAt(builder.Cursor);
            Assert.AreEqual(1, builder.Words.Count);
            Assert.AreEqual(words[1].id, builder.Words[0].id, "Se quitó la palabra seleccionada, no la última");
            yield return UiTestSupport.Press(Key.Tab);
            Assert.IsFalse(builder.IsEditing, "Tab sale del modo editor");
        }

        [UnityTest]
        public IEnumerator Pause_HasAControlsScreen_ForKeyboardAndPs5Gamepad()
        {
            yield return OpenGameplay();
            GameManager.Instance.SetPaused(true);
            yield return new WaitForSecondsRealtime(0.6f);
            var button = UiTestSupport.Find<Button>("Button_Controles");
            Assert.IsNotNull(button, "El menú de pausa debe tener 'Controles'");
            EventSystem.current.SetSelectedGameObject(button.gameObject);
            UiTestSupport.Submit(button.gameObject);
            yield return new WaitForSecondsRealtime(0.7f);

            var screen = Object.FindFirstObjectByType<ControlsScreen>();
            Assert.IsNotNull(screen);
            Assert.IsTrue(screen.gameObject.activeInHierarchy, "La pantalla de controles debe verse");
            foreach (var row in new[] { "Teclado: Saltar", "Teclado: Modo editor (ordenar)", "Mando: Pausa", "Mando: Enviar la oración", "Mando: Modo editor (ordenar la oración)" })
                CollectionAssert.Contains(screen.Rows, row);
            Assert.IsNotNull(screen.transform.Find("Content/Body/Gamepad/Controller/Cross"), "Debe dibujarse el mando con el botón Cruz");
            Assert.AreEqual("Button_Volver", UiTestSupport.Selected);

            yield return UiTestSupport.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual("Button_Controles", UiTestSupport.Selected, "Esc vuelve al menú de pausa con el foco en Controles");
        }
    }
}
