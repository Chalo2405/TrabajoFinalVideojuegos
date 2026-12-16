// ============================================================================
// RF12 + RF14 - Perfil del jugador: panel de progreso MCER.
// Muestra lo que estima el modelo de dominio (RF5):
//   - nivel de inglés actual, la escalera de niveles y el progreso al siguiente
//   - dominio por SUB-DESTREZA: vocabulario frente a orden de palabras
//   - dominio estimado de cada nivel MCER (A1, A2)
//   - dominio por patrón de oración (sujeto + verbo + objeto, ser/estar + adjetivo...)
//   - palabras para reforzar (las de menor dominio) y estadísticas
// Se vuelve a dibujar cada vez que se abre, así siempre refleja el último guardado.
// ============================================================================
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WordRunner.Core;
using WordRunner.Learning;
using WordRunner.Words;

namespace WordRunner.UI
{
    public class ProfileScreen : MonoBehaviour
    {
        /// <summary>Nombre en español de cada patrón de oración del catálogo.</summary>
        public static readonly Dictionary<string, string> PatternNames = new()
        {
            { "S_V", "Sujeto + verbo" },
            { "S_V_O", "Sujeto + verbo + objeto" },
            { "S_V_PP", "Sujeto + verbo + lugar" },
            { "S_BE_ADJ", "Ser/estar + adjetivo" },
            { "S_BE_NP", "Ser + nombre" },
            { "S_BE_PP", "Estar + lugar" },
        };

        private RectTransform _body;
        private Button _back;
        private MenuScreen _screen;

        /// <summary>Valores mostrados en la última actualización (para pruebas).</summary>
        public Dictionary<string, float> Shown { get; } = new();

        public static MenuScreen Build(Transform parent, UnityAction onBack)
        {
            var screen = MenuLayout.CreateScreen(parent, "Perfil", "Perfil", out var content, spacing: 16f);
            var view = screen.gameObject.AddComponent<ProfileScreen>();
            view._screen = screen;
            view._body = UIKit.CreateRect("Body", content);
            view._body.sizeDelta = new Vector2(1560f, 650f);
            // Panel oscuro detrás: el fondo del menú tiene palabras flotando que restarían legibilidad.
            UIKit.AddImage(view._body, WordRunnerPalette.Panel, 40f);
            view._back = MenuButton.Create(content, "Volver", onBack, new Vector2(420f, 84f));
            screen.firstSelected = view._back;
            screen.Showing = view.Rebuild;
            view.Rebuild();
            return screen;
        }

        private void Rebuild()
        {
            foreach (Transform child in _body) Destroy(child.gameObject);
            Shown.Clear();

            var profile = LearningProfile.Current;
            var model = profile.Model;
            var data = profile.Data;
            var config = profile.Config;
            var catalog = WordCatalog.Default;
            var font = UITheme.Current.bodyFont;

            // --- Cabecera: nivel actual y progreso ---
            var tier = profile.CurrentTierInfo;
            int t = profile.CurrentTier;
            var head = Rect("Header", _body, new Vector2(0f, -14f), new Vector2(1500f, 56f), top: true);
            var headText = UIKit.AddText(head, "", 40f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, font);
            headText.richText = true;
            int best = Mathf.Max(data.highestTier, t);
            string next = $"  ·  mejor nivel: {config.Get(best).nameEs}";
            headText.text = $"Nivel de inglés: <color={UIKit.Hex(DifficultyHud.TierColor(t))}>{tier.nameEs}</color><size=28>{next}</size>";

            // --- Escalera de niveles ---
            float pillW = 230f, gap = 14f;
            float startX = -(config.TierCount * pillW + (config.TierCount - 1) * gap) / 2f + pillW / 2f;
            for (int i = 0; i < config.TierCount; i++)
            {
                bool reached = i <= Mathf.Max(data.highestTier, t);
                var pill = Rect($"Tier{i}", _body, new Vector2(startX + i * (pillW + gap), -84f), new Vector2(pillW, 50f), top: true);
                Color c = i == t ? DifficultyHud.TierColor(i) : reached ? new Color(1f, 1f, 1f, 0.22f) : new Color(1f, 1f, 1f, 0.07f);
                UIKit.AddImage(pill, c, 25f);
                var label = Rect("Text", pill, Vector2.zero, Vector2.zero);
                UIKit.Stretch(label);
                UIKit.AddText(label, config.Get(i).nameEs, 24f, i == t ? UIKit.ChipText : reached ? WordRunnerPalette.Text : new Color(1f, 1f, 1f, 0.4f),
                    FontStyles.Bold, TextAlignmentOptions.Center, font);
            }

            // --- Columna izquierda: sub-destrezas y MCER ---
            float colY = -164f;
            Section("Sub-destrezas", new Vector2(-380f, colY));
            Bar("Vocabulario", data.vocabulary.value, WordRunnerPalette.Noun, new Vector2(-380f, colY - 50f), null);
            Bar("Orden de palabras", data.wordOrder.value, WordRunnerPalette.Verb, new Vector2(-380f, colY - 104f), null);

            Section("Dominio estimado por nivel MCER", new Vector2(-380f, colY - 176f));
            var sentences = catalog.AllSentences;
            Bar("A1", model.CefrMastery(CefrLevel.A1, sentences), WordRunnerPalette.Correct, new Vector2(-380f, colY - 226f), null);
            Bar("A2", model.CefrMastery(CefrLevel.A2, sentences), WordRunnerPalette.Warning, new Vector2(-380f, colY - 280f), null);

            // --- Columna derecha: patrones de oración ---
            Section("Patrones de oración", new Vector2(380f, colY));
            int row = 0;
            foreach (var kv in PatternNames)
            {
                float v = model.PatternMastery(kv.Key);
                int seen = model.PatternSeen(kv.Key);
                Bar(kv.Value, v, WordRunnerPalette.Adjective, new Vector2(380f, colY - 50f - row * 54f), seen == 0 ? "nuevo" : null);
                row++;
            }

            // --- Palabras para reforzar ---
            var weak = model.WeakestWords(8).Where(w => w.mastery < PlayerModel.MasteredThreshold)
                            .Select(w => catalog.GetWord(w.id)?.text).Where(x => x != null).ToList();
            var weakRt = Rect("Weak", _body, new Vector2(0f, -530f), new Vector2(1500f, 44f), top: true);
            var weakText = UIKit.AddText(weakRt, "", 28f, WordRunnerPalette.Text, FontStyles.Normal, TextAlignmentOptions.Center, font);
            weakText.richText = true;
            weakText.text = weak.Count == 0
                ? "Para reforzar: <i>juega un poco para que el modelo te conozca</i>"
                : $"Para reforzar: <color={UIKit.Hex(WordRunnerPalette.Pronoun)}><b>{string.Join(", ", weak)}</b></color>";

            // --- Estadísticas ---
            var s = data.stats;
            float accuracy = s.sentencesAttempted == 0 ? 0f : s.sentencesCorrect / (float)s.sentencesAttempted;
            var statsRt = Rect("Stats", _body, new Vector2(0f, -584f), new Vector2(1500f, 40f), top: true);
            UIKit.AddText(statsRt,
                $"Niveles completados {s.stagesCompleted} (perdidos {s.stagesFailed})   ·   Oraciones correctas {s.sentencesCorrect}   ·   Precisión {Mathf.RoundToInt(accuracy * 100f)} %" +
                $"   ·   Palabras dominadas {model.WordsMastered}   ·   Mejor racha {s.bestFirstTryStreak}",
                24f, new Color(1f, 1f, 1f, 0.7f), FontStyles.Normal, TextAlignmentOptions.Center, font);
        }

        // ------------------------------------------------------------------
        private RectTransform Rect(string name, RectTransform parent, Vector2 pos, Vector2 size, bool top = false)
        {
            var rt = UIKit.CreateRect(name, parent);
            if (top) UIKit.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, size);
            else { rt.anchoredPosition = pos; rt.sizeDelta = size; }
            return rt;
        }

        private void Section(string title, Vector2 pos)
        {
            var rt = Rect($"Section_{title}", _body, pos, new Vector2(700f, 40f), top: true);
            var text = UIKit.AddText(rt, title.ToUpperInvariant(), 22f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.Left, UITheme.Current.bodyFont);
            text.characterSpacing = 4f;
        }

        /// <summary>Fila: etiqueta, barra de dominio 0..1 y porcentaje (o una nota corta, p. ej. "nuevo").</summary>
        private void Bar(string label, float value, Color color, Vector2 pos, string note)
        {
            value = Mathf.Clamp01(value);
            Shown[label] = value;
            var font = UITheme.Current.bodyFont;
            var row = Rect($"Bar_{label}", _body, pos, new Vector2(700f, 44f), top: true);

            var l = UIKit.CreateRect("Label", row);
            UIKit.Place(l, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(300f, 40f));
            var lt = UIKit.AddText(l, label, 26f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Left, font);
            lt.enableAutoSizing = true;
            lt.fontSizeMin = 18f;
            lt.fontSizeMax = 26f;

            var track = UIKit.CreateRect("Track", row);
            UIKit.Place(track, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(310f, 0f), new Vector2(250f, 22f));
            UIKit.AddImage(track, new Color(1f, 1f, 1f, 0.12f), 11f);
            var fill = UIKit.CreateRect("Fill", track);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(value, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            UIKit.AddImage(fill, color, 11f);

            var p = UIKit.CreateRect("Value", row);
            UIKit.Place(p, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(570f, 0f), new Vector2(130f, 40f));
            UIKit.AddText(p, note ?? $"{Mathf.RoundToInt(value * 100f)} %", 26f, note != null ? new Color(1f, 1f, 1f, 0.5f) : color,
                FontStyles.Bold, TextAlignmentOptions.Left, font);
        }
    }
}
