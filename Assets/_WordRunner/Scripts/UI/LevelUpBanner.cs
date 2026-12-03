// ============================================================================
// RF7 - Banner "LEVEL UP!" con partículas cuando el jugador sube de nivel.
// PATRÓN OBSERVER: solo escucha PlayerLeveledUp; no sabe quién lo provoca.
// ============================================================================
using System.Collections;
using TMPro;
using UnityEngine;
using WordRunner.Core;

namespace WordRunner.UI
{
    public class LevelUpBanner : MonoBehaviour
    {
        private RectTransform _banner;
        private CanvasGroup _group;
        private TextMeshProUGUI _subtitle;
        private UIConfetti _confetti;
        private Coroutine _routine;

        private void Awake()
        {
            UIKit.EnsureCanvas(gameObject);
            var root = (RectTransform)transform;
            UIKit.Stretch(root);

            _confetti = UIKit.CreateRect("Particles", root).gameObject.AddComponent<UIConfetti>();
            UIKit.Stretch((RectTransform)_confetti.transform);

            _banner = UIKit.CreateRect("Banner", root);
            UIKit.Place(_banner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1000f, 260f));
            _group = _banner.gameObject.AddComponent<CanvasGroup>();

            var back = UIKit.CreateRect("Back", _banner);
            UIKit.Stretch(back);
            UIKit.AddImage(back, new Color(WordRunnerPalette.Panel.r, WordRunnerPalette.Panel.g, WordRunnerPalette.Panel.b, 0.9f), 56f);

            var title = UIKit.CreateRect("Title", _banner);
            UIKit.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(960f, 150f));
            var titleText = UIKit.AddText(title, "LEVEL UP!", 130f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);
            titleText.outlineWidth = 0.15f;
            titleText.outlineColor = new Color32(13, 27, 42, 255);

            var sub = UIKit.CreateRect("Subtitle", _banner);
            UIKit.Place(sub, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(900f, 60f));
            _subtitle = UIKit.AddText(sub, "", 46f, WordRunnerPalette.Correct, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);

            _group.alpha = 0f;
            _banner.gameObject.SetActive(false);
        }

        private void OnEnable() => GameEvents.PlayerLeveledUp += OnLeveledUp;
        private void OnDisable() => GameEvents.PlayerLeveledUp -= OnLeveledUp;

        private void OnLeveledUp(int level)
        {
            _subtitle.text = $"¡Ahora eres nivel {level}!";
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            _banner.gameObject.SetActive(true);
            UIAudio.PlayLevelUp();

            yield return Tween.Run(0.45f, Ease.OutBack, k =>
            {
                _group.alpha = Mathf.Clamp01(k * 2f);
                _banner.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, k);
            }, unscaled: true);
            _banner.localScale = Vector3.one;

            _confetti.BurstFrom(_banner, 90, 1300f, 80f);
            yield return new WaitForSecondsRealtime(0.25f);
            _confetti.BurstFrom(_banner, 60, 1100f, 85f);

            yield return new WaitForSecondsRealtime(2.2f);
            yield return Tween.Run(0.4f, Ease.OutQuad, k => _group.alpha = 1f - k, unscaled: true);
            _banner.gameObject.SetActive(false);
            _routine = null;
        }
    }
}
