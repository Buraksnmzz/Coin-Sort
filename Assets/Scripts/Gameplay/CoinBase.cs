using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay
{
    [RequireComponent(typeof(LayoutElement), typeof(CanvasGroup))]
    public class CoinBase : MonoBehaviour
    {
        private const float LandingScaleMultiplier = 0.92f;
        private const float LandingScaleDownDuration = 0.05f;
        private const float LandingScaleRestoreDuration = 0.07f;
        private const float HiddenRevealPunchScale = 0.2f;
        private const float HiddenRevealPunchDuration = 0.2f;
        private const int HiddenRevealPunchVibrato = 1;
        private const float HiddenRevealPunchElasticity = 0.5f;

        [SerializeField] private Image coinImage;
        [SerializeField] private GameObject hiddenVisual;
        [SerializeField] private GameObject hiddenGroupIndicatorVisual;
        [SerializeField] private GameObject rainbowVisual;
        [SerializeField] private GameObject stickyVisual;
        [SerializeField] private GameObject icedVisual;
        [SerializeField] private GameObject rewardedVisual;
        [SerializeField] private Image rewardedTimerFillImage;  
        [SerializeField] private TextMeshProUGUI tierText;
        [SerializeField] private TextMeshProUGUI icedCountdownText;
        [SerializeField] private LayoutElement _layoutElement;
        private CanvasGroup _canvasGroup;

        public int Tier { get; private set; }
        public CoinType Type { get; private set; }
        public bool IsHiddenGroupCenter { get; private set; }
        public int ObstacleGroupId { get; private set; }
        public int IcedCountdown { get; private set; }

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        public Tween FadeOut(float duration)
        {
            return _canvasGroup.DOFade(0f, duration).SetEase(Ease.OutQuad);
        }

        public void RestoreOpacity()
        {
            _canvasGroup.alpha = 1f;
        }

        public void Initialize(CoinState coinState, CoinSpriteConfig coinSpriteConfig)
        {
            Tier = coinState.Tier;
            Type = coinState.Type;
            IsHiddenGroupCenter = coinState.IsHiddenGroupCenter;
            ObstacleGroupId = coinState.ObstacleGroupId;
            IcedCountdown = coinState.IcedCountdown;
            SetTierVisuals(coinSpriteConfig);

            hiddenVisual.SetActive(coinState.Type == CoinType.Hidden);
            hiddenGroupIndicatorVisual.SetActive(coinState.Type == CoinType.Hidden && coinState.IsHiddenGroupCenter);
            rainbowVisual.SetActive(coinState.Type == CoinType.Rainbow);
            stickyVisual.SetActive(coinState.Type == CoinType.Sticky);
            icedVisual.SetActive(coinState.Type == CoinType.Iced);
            rewardedVisual.SetActive(coinState.Type == CoinType.Rewarded);
            icedCountdownText.SetText("{0}", IcedCountdown);
            icedCountdownText.gameObject.SetActive(false);
        }

        public void SetRewardedVisual(bool visible)
        {
            rewardedVisual.SetActive(visible);
            rewardedTimerFillImage.fillAmount = 1f;
        }

        public void SetRewardedTimeRemaining(float fraction)
        {
            rewardedTimerFillImage.fillAmount = fraction;
        }

        public void UnwrapRewarded()
        {
            Type = CoinType.Standard;
            rewardedVisual.SetActive(false);
        }

        public void RevealHidden()
        {
            Type = CoinType.Standard;
            IsHiddenGroupCenter = false;
            hiddenVisual.SetActive(false);
            hiddenGroupIndicatorVisual.SetActive(false);
            PlayRevealPunchScale();
        }

        public void BreakIce()
        {
            Type = CoinType.Standard;
            IcedCountdown = 0;
            icedVisual.SetActive(false);
            icedCountdownText.gameObject.SetActive(false);
            PlayRevealPunchScale();
        }

        public void SetIcedCountdownVisible(bool visible)
        {
            icedCountdownText.gameObject.SetActive(visible);
        }

        public void SetIcedCountdown(int countdown)
        {
            IcedCountdown = countdown;
            icedCountdownText.SetText("{0}", countdown);
        }

        public void ConvertStickyToStandard()
        {
            Type = CoinType.Standard;
            ObstacleGroupId = 0;
            stickyVisual.SetActive(false);
        }

        public void TransformRainbow(int tier, CoinSpriteConfig coinSpriteConfig)
        {
            Tier = tier;
            Type = CoinType.Standard;
            SetTierVisuals(coinSpriteConfig);
            rainbowVisual.SetActive(false);
        }

        private void SetTierVisuals(CoinSpriteConfig coinSpriteConfig)
        {
            coinImage.sprite = coinSpriteConfig.GetSprite(Tier);
            tierText.SetText("{0}", Tier);
        }

        private void PlayRevealPunchScale()
        {
            transform.DOPunchScale(
                Vector3.one * HiddenRevealPunchScale,
                HiddenRevealPunchDuration,
                HiddenRevealPunchVibrato,
                HiddenRevealPunchElasticity);
        }

        public void SetIgnoredByLayout(bool isIgnored)
        {
            _layoutElement.ignoreLayout = isIgnored;
        }

        public Tween MoveTo(Vector3 position, float duration)
        {
            return DOTween.Sequence()
                .Append(JumpTo(position, duration))
                .Append(transform.DOScale(Vector3.one * LandingScaleMultiplier, LandingScaleDownDuration))
                .Append(transform.DOScale(Vector3.one, LandingScaleRestoreDuration));
        }

        public Tween JumpTo(Vector3 position, float duration)
        {
            return transform.DOJump(position, 7, 1, duration).SetEase(Ease.Linear);
        }

        public Tween MoveStraightTo(Vector3 position, float duration)
        {
            return transform.DOMove(position, duration);
        }
    }
}
