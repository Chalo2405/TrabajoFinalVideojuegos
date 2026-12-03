// ============================================================================
// RF7 - HUD de progresión (arriba a la izquierda): insignia con el nivel del jugador,
// barra de XP con relleno suave y contador de monedas con animación de conteo.
//
// PATRÓN OBSERVER: esta vista SOLO escucha eventos (XPChanged, CoinsChanged). No conoce
// al ProgressionManager ni al XPSystem; si se elimina, la progresión sigue igual.
// ============================================================================
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WordRunner.Core;

namespace WordRunner.UI
{
    public class XPHud : MonoBehaviour
    {
        private RectTransform _fill, _badge, _coinIcon;
        private TextMeshProUGUI _levelText, _xpText, _coinText;

        private bool _hasXp, _hasCoins;
        private int _xp, _toNext = 1, _level = 1, _shownLevel = 1;
        private float _fillAmount, _fillVelocity;

        private int _coins;
        private float _coinsShown;

        private Coroutine _badgePop, _coinPop;

        private void Awake()
        {
            UIKit.EnsureCanvas(gameObject);
            Build();
        }

        private void OnEnable()
        {
            GameEvents.XPChanged += OnXPChanged;
            GameEvents.CoinsChanged += OnCoinsChanged;
        }

        private void OnDisable()
        {
            GameEvents.XPChanged -= OnXPChanged;
            GameEvents.CoinsChanged -= OnCoinsChanged;
        }

        // ------------------------------------------------------------------
        private void Build()
        {
            var root = (RectTransform)transform;
            UIKit.Stretch(root);

            var panel = UIKit.CreateRect("Panel", root);
            UIKit.Place(panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(520f, 132f));
            UIKit.AddImage(panel, WordRunnerPalette.Panel, 30f);

            // Insignia del nivel.
            _badge = UIKit.CreateRect("Badge", panel);
            UIKit.Place(_badge, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(76f, 0f), new Vector2(104f, 104f));
            var ring = UIKit.AddImage(_badge, WordRunnerPalette.Pronoun);
            ring.sprite = UIKit.Circle;
            var inner = UIKit.CreateRect("Inner", _badge);
            UIKit.Stretch(inner, 8f);
            var innerImage = UIKit.AddImage(inner, new Color(0.051f, 0.106f, 0.165f, 1f));
            innerImage.sprite = UIKit.Circle;
            var levelRt = UIKit.CreateRect("Level", _badge);
            UIKit.Stretch(levelRt);
            _levelText = UIKit.AddText(levelRt, "1", 52f, WordRunnerPalette.Pronoun, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.titleFont);
            var tag = UIKit.CreateRect("Tag", _badge);
            UIKit.Place(tag, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(80f, 28f));
            UIKit.AddText(tag, "NIVEL", 17f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.Center, UITheme.Current.bodyFont);

            // Barra de XP.
            var track = UIKit.CreateRect("XpTrack", panel);
            UIKit.Place(track, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -46f), new Vector2(344f, 26f));
            UIKit.AddImage(track, new Color(1f, 1f, 1f, 0.16f), 13f);
            _fill = UIKit.CreateRect("Fill", track);
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(0f, 1f);
            _fill.offsetMin = Vector2.zero;
            _fill.offsetMax = Vector2.zero;
            UIKit.AddImage(_fill, WordRunnerPalette.Correct, 13f);

            var xpRt = UIKit.CreateRect("XpText", panel);
            UIKit.Place(xpRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -12f), new Vector2(344f, 30f));
            _xpText = UIKit.AddText(xpRt, "0 / 100 XP", 22f, WordRunnerPalette.Text, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, UITheme.Current.bodyFont);

            // Monedas.
            _coinIcon = UIKit.CreateRect("CoinIcon", panel);
            UIKit.Place(_coinIcon, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(168f, 30f), new Vector2(36f, 36f));
            var coinImage = UIKit.AddImage(_coinIcon, WordRunnerPalette.Warning);
            coinImage.sprite = UIKit.Circle;
            var coinInner = UIKit.CreateRect("Shine", _coinIcon);
            UIKit.Stretch(coinInner, 7f);
            var shine = UIKit.AddImage(coinInner, new Color(1f, 0.85f, 0.35f, 1f));
            shine.sprite = UIKit.Ring;

            var coinRt = UIKit.CreateRect("CoinText", panel);
            UIKit.Place(coinRt, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(198f, 30f), new Vector2(200f, 40f));
            _coinText = UIKit.AddText(coinRt, "0", 34f, WordRunnerPalette.Warning, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, UITheme.Current.bodyFont);

            SetFill(0f);
        }

        // ------------------------------------------------------------------
        // Eventos
        // ------------------------------------------------------------------
        private void OnXPChanged(int current, int toNext, int level)
        {
            _xp = current;
            _toNext = Mathf.Max(1, toNext);
            _level = Mathf.Max(1, level);
            _xpText.text = $"{_xp} / {_toNext} XP";

            if (!_hasXp)
            {
                // Primer anuncio (estado guardado): se muestra sin animar.
                _hasXp = true;
                _shownLevel = _level;
                _fillAmount = Mathf.Clamp01(_xp / (float)_toNext);
                _fillVelocity = 0f;
                _levelText.text = _level.ToString();
                SetFill(_fillAmount);
            }
        }

        private void OnCoinsChanged(int coins)
        {
            bool increased = _hasCoins && coins > _coins;
            _coins = coins;
            if (!_hasCoins)
            {
                _hasCoins = true;
                _coinsShown = coins;
                _coinText.text = coins.ToString();
                return;
            }
            if (increased)
            {
                UIAudio.PlayCoin();
                if (_coinPop != null) StopCoroutine(_coinPop);
                _coinPop = StartCoroutine(Pop(_coinIcon, 1.35f));
            }
        }

        // ------------------------------------------------------------------
        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Barra: relleno suave. Si el nivel subió, primero se llena hasta el final y luego
            // empieza de cero en el nivel nuevo.
            if (_hasXp)
            {
                bool leveling = _level > _shownLevel;
                float target = leveling ? 1f : Mathf.Clamp01(_xp / (float)_toNext);
                _fillAmount = Mathf.SmoothDamp(_fillAmount, target, ref _fillVelocity, 0.3f, Mathf.Infinity, dt);
                if (leveling && _fillAmount >= 0.985f)
                {
                    _shownLevel++;
                    _fillAmount = 0f;
                    _fillVelocity = 0f;
                    _levelText.text = _shownLevel.ToString();
                    if (_badgePop != null) StopCoroutine(_badgePop);
                    _badgePop = StartCoroutine(Pop(_badge, 1.3f));
                }
                SetFill(_fillAmount);
            }

            // Monedas: el número cuenta hasta el valor real.
            if (_hasCoins && !Mathf.Approximately(_coinsShown, _coins))
            {
                float speed = Mathf.Max(25f, Mathf.Abs(_coins - _coinsShown) * 4f);
                _coinsShown = Mathf.MoveTowards(_coinsShown, _coins, speed * dt);
                _coinText.text = Mathf.RoundToInt(_coinsShown).ToString();
            }
        }

        private void SetFill(float amount)
        {
            // Mínimo visible para que la barra no desaparezca cuando hay muy poca XP.
            float visible = amount <= 0f ? 0f : Mathf.Max(amount, 0.04f);
            _fill.anchorMax = new Vector2(visible, 1f);
            _fill.gameObject.SetActive(visible > 0f);
        }

        private static System.Collections.IEnumerator Pop(RectTransform target, float peak)
        {
            yield return Tween.Run(0.35f, Ease.Linear, k =>
            {
                if (target != null) target.localScale = Vector3.one * (1f + (peak - 1f) * Mathf.Sin(k * Mathf.PI));
            }, unscaled: true);
            if (target != null) target.localScale = Vector3.one;
        }
    }
}
