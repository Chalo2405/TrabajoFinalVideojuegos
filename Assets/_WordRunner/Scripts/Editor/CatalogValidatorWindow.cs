// ============================================================================
// Menú "WordRunner > Validar catálogo" (RF4).
// Lee words.json y sentences.json de Resources/Catalog, ejecuta CatalogValidator
// y muestra el resumen (por nivel, tema y patrón) y la lista de problemas.
// También escribe el informe en la consola para poder copiarlo.
// ============================================================================
using UnityEditor;
using UnityEngine;
using WordRunner.Words;

namespace WordRunner.EditorTools
{
    public class CatalogValidatorWindow : EditorWindow
    {
        private CatalogReport _report;
        private Vector2 _scroll;
        private GUIStyle _wrap;

        [MenuItem("WordRunner/Validar catálogo", priority = 30)]
        public static void Open()
        {
            var window = GetWindow<CatalogValidatorWindow>("Validar catálogo");
            window.minSize = new Vector2(560, 420);
            window.Run();
        }

        /// <summary>Validación sin ventana (útil para ejecutarla en modo batch).</summary>
        public static CatalogReport RunAndLog()
        {
            var words = Resources.Load<TextAsset>(WordCatalog.WordsResourcePath);
            var sentences = Resources.Load<TextAsset>(WordCatalog.SentencesResourcePath);

            CatalogReport report;
            if (words == null || sentences == null)
            {
                report = new CatalogReport();
                report.Error("No se encontró Resources/Catalog/words.json o sentences.json");
            }
            else report = CatalogValidator.ValidateJson(words.text, sentences.text);

            string text = report.FullText();
            if (report.HasErrors) Debug.LogError("[Catálogo] Validación con errores\n" + text);
            else if (report.WarningCount > 0) Debug.LogWarning("[Catálogo] Validación con avisos\n" + text);
            else Debug.Log("[Catálogo] Todo correcto\n" + text);
            return report;
        }

        /// <summary>-executeMethod WordRunner.EditorTools.CatalogValidatorWindow.BatchValidate</summary>
        public static void BatchValidate() => EditorApplication.Exit(RunAndLog().HasErrors ? 1 : 0);

        private void Run() => _report = RunAndLog();

        private void OnGUI()
        {
            _wrap ??= new GUIStyle(EditorStyles.label) { wordWrap = true, richText = true };

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Validar de nuevo", EditorStyles.toolbarButton, GUILayout.Width(120))) Run();
                GUILayout.FlexibleSpace();
            }
            if (_report == null) { EditorGUILayout.HelpBox("Pulsa «Validar de nuevo».", MessageType.Info); return; }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            var status = _report.HasErrors ? MessageType.Error : _report.WarningCount > 0 ? MessageType.Warning : MessageType.Info;
            string headline = _report.HasErrors ? $"{_report.ErrorCount} errores que hay que corregir"
                            : _report.WarningCount > 0 ? "Sin errores, con avisos de calidad"
                            : "Catálogo correcto";
            EditorGUILayout.HelpBox(headline, status);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Resumen", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(_report.SummaryText(), _wrap);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Problemas ({_report.Issues.Count})", EditorStyles.boldLabel);
            if (_report.Issues.Count == 0) EditorGUILayout.LabelField("Ninguno.");
            foreach (var issue in _report.Issues)
                EditorGUILayout.HelpBox(issue.Message, issue.Severity == IssueSeverity.Error ? MessageType.Error : MessageType.Warning);

            EditorGUILayout.EndScrollView();
        }
    }
}
