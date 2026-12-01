// ============================================================================
// HUD de depuración (OnGUI) para probar el núcleo sin el HUD definitivo.
// Muestra: estado, oración objetivo, palabras recogidas (con su color),
// resultado del analizador con errores y pistas, y el resultado del nivel.
// F1 lo muestra/oculta. Se puede borrar cuando el HUD de A y B esté listo.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Levels;
using WordRunner.Words;

namespace WordRunner.UI
{
    public class DebugHUD : MonoBehaviour
    {
        [SerializeField] private bool visible = true;
        [SerializeField] private int fontSize = 18;

        private SentenceEntry _target;
        private readonly List<WordEntry> _collected = new();
        private SentenceAnalysisResult _lastResult;
        private LevelResult _levelResult;
        private bool _paused;
        private int _damageCount;
        private GUIStyle _box, _label, _title;

        private void OnEnable()
        {
            GameEvents.TargetSentenceChanged += OnTarget;
            GameEvents.WordCollected += OnCollected;
            GameEvents.WordDiscarded += OnDiscarded;
            GameEvents.SentenceAnalyzed += OnAnalyzed;
            GameEvents.LevelCompleted += OnLevelCompleted;
            GameEvents.PauseToggled += OnPause;
            GameEvents.PlayerDamaged += OnDamaged;
        }

        private void OnDisable()
        {
            GameEvents.TargetSentenceChanged -= OnTarget;
            GameEvents.WordCollected -= OnCollected;
            GameEvents.WordDiscarded -= OnDiscarded;
            GameEvents.SentenceAnalyzed -= OnAnalyzed;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GameEvents.PauseToggled -= OnPause;
            GameEvents.PlayerDamaged -= OnDamaged;
        }

        private void OnTarget(SentenceEntry s) { _target = s; _collected.Clear(); }
        private void OnCollected(WordEntry w) => SyncFromBuilder();
        private void OnDiscarded(WordEntry w) => SyncFromBuilder();
        private void OnAnalyzed(SentenceAnalysisResult r) { _lastResult = r; _collected.Clear(); }
        private void OnLevelCompleted(LevelResult r) => _levelResult = r;
        private void OnPause(bool p) => _paused = p;
        private void OnDamaged() => _damageCount++;

        private void SyncFromBuilder()
        {
            _collected.Clear();
            if (SentenceBuilder.Active != null) _collected.AddRange(SentenceBuilder.Active.Words);
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) visible = !visible;
        }

        private void BuildStyles()
        {
            if (_box != null) return;
            var bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, WordRunnerPalette.Panel);
            bg.Apply();
            _box = new GUIStyle(GUI.skin.box) { normal = { background = bg }, padding = new RectOffset(12, 12, 10, 10) };
            _label = new GUIStyle(GUI.skin.label) { richText = true, fontSize = fontSize, wordWrap = true, normal = { textColor = WordRunnerPalette.Text } };
            _title = new GUIStyle(_label) { fontStyle = FontStyle.Bold, fontSize = fontSize + 4 };
        }

        private static string Colored(string text, Color c) => $"<color=#{WordRunnerPalette.ToRichHex(c)}>{text}</color>";

        private void OnGUI()
        {
            if (!visible) return;
            BuildStyles();
            var gm = GameManager.Instance;
            float scale = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float w = 620f;

            GUILayout.BeginArea(new Rect(16, 16, w, 1050));
            GUILayout.BeginVertical(_box);
            GUILayout.Label("WordRunner · Debug HUD (F1)", _title);

            if (gm != null)
            {
                GUILayout.Label($"Nivel: <b>{(gm.Level != null ? gm.Level.displayName : "-")}</b>   Estado: <b>{gm.State}</b>", _label);
                GUILayout.Label($"Oraciones: {gm.SentencesCorrect}/{gm.SentencesTotal}   Errores: {gm.Mistakes}   Golpes: {_damageCount}   Tiempo: {gm.ElapsedTime:0.0}s", _label);
                if (gm.DoorOpen && gm.State == GameState.Playing)
                    GUILayout.Label(Colored("¡Puerta abierta! Ve a la salida.", WordRunnerPalette.Correct), _label);
            }

            // --- Oración objetivo ---
            GUILayout.Space(6);
            if (_target != null)
            {
                GUILayout.Label($"Objetivo: <b>{_target.translationEs}</b>  <i>({_target.patternId}, {_target.level})</i>", _label);
                var catalog = WordCatalog.Default;
                var preview = string.Join(" ", _target.wordIds.Select(id => catalog.GetWord(id)).Where(x => x != null)
                    .Select(x => Colored(WordRunnerPalette.NameEs(x.pos), WordRunnerPalette.ForPos(x.pos))));
                GUILayout.Label("Estructura: " + preview, _label);
            }
            else GUILayout.Label("Objetivo: (ninguno)", _label);

            // --- Palabras recogidas ---
            var words = SentenceBuilder.Active != null ? SentenceBuilder.Active.Words : (IReadOnlyList<WordEntry>)_collected;
            var sb = new StringBuilder("Recogidas: ");
            if (words.Count == 0) sb.Append("<i>(vacío)</i>");
            foreach (var x in words) sb.Append("[").Append(Colored(x.text, WordRunnerPalette.ForPos(x.pos))).Append("] ");
            GUILayout.Label(sb.ToString(), _label);
            GUILayout.Label("<size=14>Enter/E/Y = enviar · Backspace/Q/X = descartar · Esc/P/Start = pausa</size>", _label);

            // --- Último análisis ---
            if (_lastResult != null)
            {
                GUILayout.Space(6);
                string sent = string.Join(" ", _lastResult.submitted.Select(x => x.text));
                if (_lastResult.isCorrect)
                    GUILayout.Label(Colored($"✔ Correcto: \"{sent}\"  [{_lastResult.patternId}]", WordRunnerPalette.Correct), _label);
                else
                {
                    GUILayout.Label(Colored($"✘ Incorrecto: \"{sent}\"  [patrón usado: {_lastResult.patternId}]", WordRunnerPalette.Error), _label);
                    foreach (var e in _lastResult.errors)
                        GUILayout.Label($"  • {Colored(e.type.ToString(), WordRunnerPalette.Warning)} pos {e.position}" +
                                        $"{(e.expected.HasValue ? " · esperado " + WordRunnerPalette.NameEs(e.expected.Value) : "")}" +
                                        $"{(string.IsNullOrEmpty(e.wordText) ? "" : $" · '{e.wordText}'")}\n    {e.hintEs}", _label);
                }
            }

            // --- Pausa / fin de nivel ---
            if (_paused)
            {
                GUILayout.Space(8);
                GUILayout.Label(Colored("PAUSA", WordRunnerPalette.Warning), _title);
                if (GUILayout.Button("Continuar") && gm != null) gm.SetPaused(false);
                if (GUILayout.Button("Reiniciar nivel")) SceneFlow.RestartLevel();
            }
            if (_levelResult != null)
            {
                GUILayout.Space(8);
                GUILayout.Label(Colored($"¡Nivel completado! {new string('★', _levelResult.stars)}{new string('☆', 3 - _levelResult.stars)}", WordRunnerPalette.Correct), _title);
                GUILayout.Label($"Oraciones {_levelResult.sentencesCorrect}/{_levelResult.sentencesTotal} · Errores {_levelResult.mistakes} · {_levelResult.timeSeconds:0.0}s", _label);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Siguiente nivel")) SceneFlow.LoadNextLevel();
                if (GUILayout.Button("Reintentar")) SceneFlow.RestartLevel();
                GUILayout.EndHorizontal();
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
