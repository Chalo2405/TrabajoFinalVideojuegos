// ============================================================================
// RF11 - Aviso "¡Logro desbloqueado!" que entra por la derecha.
// Es persistente (sobrevive a los cambios de escena) y encola los avisos si se
// desbloquean varios logros a la vez. PATRÓN OBSERVER: escucha AchievementUnlocked.
// ============================================================================
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WordRunner.Core;
using WordRunner.Learning;

namespace WordRunner.UI
{
    public class AchievementToast : MonoBehaviour
    {
        public static AchievementToast Instance { get; private set; }

        private readonly Queue<AchievementDefinition> _queue = new();
        private RectTransform _card;
        private TextMeshProUGUI _icon, _title, _desc;
        private Coroutine _routine;

        /// <summary>Último logro mostrado (para pruebas).</summary>
        public string LastShownId { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            GameEvents.AchievementUnlocked -= OnUnlocked;
            GameEvents.AchievementUnlocked += OnUnlocked;
        }

        private static void OnUnlocked(string id)
        {
            var def = AchievementCatalog.Default.Get(id);
            if (def == null) return;
            if (Instance == null)
            {
                var canvas = UIKit.CreateCanvas("[AchievementToast]", 60);
                DontDestroyOnLoad(canvas.gameObject);
                canvas.gameObject.AddComponent<AchievementToast>();
            }
            Instance.Enqueue(def);
        }

        private void Awake()
        {
            Instance = this;
            var root = (RectTransform)transform;
            var body = UITheme.Current.bodyFont;

            _card = UIKit.CreateRect("Card", root);
            UIKit.Place(_card, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(560f, -190f), new Vector2(540f, 130f));
            UIKit.AddImage(_card, new Color(WordRunnerPalette.Panel.r, WordRunnerPalette.Panel.g, WordRunnerPalette.Panel.b, 0.96f), 28f);

            var medal = UIKit.CreateRect("Medal", _card);
            UIKit.Place(medal, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(96f, 96f));
            UIKit.AddImage(medal, WordRunnerPalette.Pronoun, 48f);
            var iconRt = UIKit.CreateRect("Icon", medal);
            UIKit.Stretch(iconRt);
            _icon = UIKit.AddText(iconRt, "", 34f, UIKit.ChipText, FontStyles.Bold, TextAlignmentOptions.Center, body);

            var cap = UIKit.CreateRect("Caption", _card);
            UIKit.Place(cap, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, -12f), new Vector2(390f, 26f));
            var capText = UIKit.AddText(cap, "¡LOGRO DESBLOQUEADO!", 18f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.Left, body);
            capText.characterSpacing = 4f;

            var title = UIKit.CreateRect("Title", _card);
            UIKit.Place(title, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, -38f), new Vector2(390f, 40f));
            _title = UIKit.AddText(title, "", 32f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Left, body);

            var desc = UIKit.CreateRect("Description", _card);
            UIKit.Place(desc, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, -78f), new Vector2(390f, 44f));
            _desc = UIKit.AddText(desc, "", 19f, new Color(1f, 1f, 1f, 0.75f), FontStyles.Normal, TextAlignmentOptions.TopLeft, body, wrap: true);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void Enqueue(AchievementDefinition def)
        {
            _queue.Enqueue(def);
            _routine ??= StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            while (_queue.Count > 0)
            {
                var def = _queue.Dequeue();
                LastShownId = def.id;
                _icon.text = def.icon;
                _title.text = def.title;
                _desc.text = def.description;
                UIAudio.PlayStar(2);
                yield return Tween.Run(0.45f, Ease.OutBack, k => _card.anchoredPosition = new Vector2(Mathf.LerpUnclamped(560f, -28f, k), -190f), unscaled: true);
                yield return new WaitForSecondsRealtime(2.8f);
                yield return Tween.Run(0.35f, Ease.OutQuad, k => _card.anchoredPosition = new Vector2(Mathf.Lerp(-28f, 560f, k), -190f), unscaled: true);
            }
            _routine = null;
        }
    }
}
