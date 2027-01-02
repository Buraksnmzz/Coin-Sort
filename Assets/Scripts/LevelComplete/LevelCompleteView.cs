using System;
using DG.Tweening;
using Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LevelComplete
{
    public class LevelCompleteView : BaseView
    {
        private const float HeaderDuration = 0.5f;
        private const float StepDelay = 0.25f;
        private const float ScaleDuration = 0.35f;
        private const float TrophyMoveDuration = 0.2f;
        private const float TrophyOffset = 7f;
        private const float TrophyStretchDuration = 0.1f;
        private const float ProgressDuration = 0.4f;
        private const float FillDuration = 0.4f;
        private const float TargetExpandedScale = 2f;
        private const float TargetScaleDuration = 0.5f;
        private const float TargetHoldDuration = 0.6f;
        private const float ButtonInterval = 0.15f;
        private const float TrophyExpandedScale = 1.08f;
        private const float TrophyCompressedScale = 0.94f;
        private const float GlowRotationDuration = 16f;

        [SerializeField] private Button claimButton;
        [SerializeField] private Button claimX2Button;
        [SerializeField] private Image headerImage;
        [SerializeField] private CanvasGroup headerCanvasGroup;
        [SerializeField] private Image glowImage;
        [SerializeField] private Image groundImage;
        [SerializeField] private Image trophyImage;
        [SerializeField] private Transform progress;
        [SerializeField] private Image fillImage;
        [SerializeField] private TextMeshProUGUI fillAmountText;
        [SerializeField] private TextMeshProUGUI coinAmountText;
        [SerializeField] private TextMeshProUGUI coinX2AmountText;
        [SerializeField] private Image targetImage;
        [SerializeField] private Sprite rainbowSprite;
        [SerializeField] private Sprite hiddenSprite;
        [SerializeField] private Sprite stickySprite;
        [SerializeField] private Sprite iceSprite;
        [SerializeField] private ParticleSystem fireworkParticles;
        [SerializeField] private ParticleSystem targetParticle;

        public event Action ClaimButtonClicked;
        public event Action ClaimX2ButtonClicked;

        private Sequence _animationSequence;
        private Tween _glowRotationTween;
        private Vector3 _trophyInitialPosition;
        private Vector3 _glowInitialEulerAngles;
        private float _currentProgress;
        private float _targetProgress;

        protected override void Awake()
        {
            base.Awake();
            _trophyInitialPosition = trophyImage.transform.position;
            _glowInitialEulerAngles = glowImage.transform.localEulerAngles;
            claimButton.onClick.AddListener(OnClaimButtonClicked);
            claimX2Button.onClick.AddListener(OnClaimX2ButtonClicked);
        }

        public override void Show()
        {
            PrepareVisuals();
            base.Show();
        }

        protected override Sequence PlayEntranceAnimation()
        {
            AnimateVisuals();
            fireworkParticles.Play();
            return _animationSequence;
        }

        protected override void OnDestroy()
        {
            _animationSequence?.Kill();
            _glowRotationTween?.Kill();
            claimButton.onClick.RemoveListener(OnClaimButtonClicked);
            claimX2Button.onClick.RemoveListener(OnClaimX2ButtonClicked);
            base.OnDestroy();
        }

        public void SetRewardAmounts(int rewardCoins)
        {
            coinAmountText.SetText("{0}", rewardCoins);
            coinX2AmountText.SetText("{0}", rewardCoins * 2);
        }

        public void SetObstacleProgress(float currentProgress, float targetProgress)
        {
            _currentProgress = currentProgress;
            _targetProgress = targetProgress;
            fillImage.fillAmount = currentProgress;
            SetProgressText(currentProgress);
        }

        public void SetTargetObstacle(CoinType obstacleType)
        {
            targetImage.sprite = obstacleType switch
            {
                CoinType.Rainbow => rainbowSprite,
                CoinType.Hidden => hiddenSprite,
                CoinType.Sticky => stickySprite,
                CoinType.Iced => iceSprite,
                _ => throw new ArgumentOutOfRangeException(nameof(obstacleType), obstacleType, null)
            };
        }

        public void SetButtonsInteractable(bool isInteractable)
        {
            claimButton.interactable = isInteractable;
            claimX2Button.interactable = isInteractable;
        }

        private void OnClaimButtonClicked()
        {
            ClaimButtonClicked?.Invoke();
        }

        private void OnClaimX2ButtonClicked()
        {
            ClaimX2ButtonClicked?.Invoke();
        }

        private void PrepareVisuals()
        {
            _animationSequence?.Kill();
            _glowRotationTween?.Kill();
            headerImage.transform.localScale = Vector3.one * 3f;
            headerCanvasGroup.alpha = 0f;
            groundImage.transform.localScale = Vector3.zero;
            glowImage.transform.localScale = Vector3.zero;
            glowImage.transform.localEulerAngles = _glowInitialEulerAngles;
            trophyImage.transform.localScale = Vector3.zero;
            trophyImage.transform.position = _trophyInitialPosition + Vector3.up * TrophyOffset;
            progress.localScale = Vector3.zero;
            targetImage.transform.localScale = Vector3.one;
            claimButton.transform.localScale = Vector3.zero;
            claimX2Button.transform.localScale = Vector3.zero;
            fillImage.fillAmount = _currentProgress;
            SetProgressText(_currentProgress);
        }

        private void AnimateVisuals()
        {
            var trophyStartTime = StepDelay * 2f;
            var trophyMoveStartTime = trophyStartTime + StepDelay;
            var trophyMoveEndTime = trophyMoveStartTime + TrophyMoveDuration;
            var trophyStretchEndTime = trophyMoveEndTime + TrophyStretchDuration * 2f;
            var progressEndTime = trophyStretchEndTime + ProgressDuration;
            var fillEndTime = progressEndTime + FillDuration;

            _animationSequence = DOTween.Sequence().SetLink(gameObject);
            _animationSequence.Insert(0f, headerImage.transform.DOScale(Vector3.one, HeaderDuration).SetEase(Ease.OutBack));
            _animationSequence.Insert(0f, headerCanvasGroup.DOFade(1f, HeaderDuration).SetEase(Ease.Linear));
            _animationSequence.Insert(StepDelay, groundImage.transform.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            _animationSequence.Insert(trophyStartTime, glowImage.transform.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            _animationSequence.InsertCallback(trophyStartTime + ScaleDuration, StartGlowRotation);
            _animationSequence.Insert(trophyStartTime, trophyImage.transform.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            _animationSequence.Insert(trophyMoveStartTime,
                trophyImage.transform.DOMove(_trophyInitialPosition, TrophyMoveDuration).SetEase(Ease.Linear));
            _animationSequence.Insert(trophyMoveEndTime,
                trophyImage.transform.DOScale(
                    new Vector3(TrophyExpandedScale, TrophyCompressedScale, 1f),
                    TrophyStretchDuration).SetEase(Ease.OutCubic));
            _animationSequence.Insert(trophyMoveEndTime + TrophyStretchDuration,
                trophyImage.transform.DOScale(Vector3.one, TrophyStretchDuration).SetEase(Ease.InOutCubic));
            _animationSequence.Insert(trophyStretchEndTime,
                progress.DOScale(Vector3.one, ProgressDuration).SetEase(Ease.OutBack));
            _animationSequence.Insert(progressEndTime,
                fillImage.DOFillAmount(_targetProgress, FillDuration)
                    .SetEase(Ease.OutSine)
                    .OnUpdate(() => SetProgressText(fillImage.fillAmount)));
            if (_currentProgress < 1f && _targetProgress >= 1f)
            {
                _animationSequence.InsertCallback(fillEndTime, () => targetParticle.Play());
                _animationSequence.Insert(fillEndTime,
                    targetImage.transform.DOScale(TargetExpandedScale, TargetScaleDuration).SetEase(Ease.OutBack));
                _animationSequence.Insert(fillEndTime + TargetScaleDuration + TargetHoldDuration,
                    targetImage.transform.DOScale(Vector3.one, TargetScaleDuration).SetEase(Ease.InOutCubic));
            }

            _animationSequence.Insert(fillEndTime,
                claimButton.transform.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            _animationSequence.Insert(fillEndTime + ButtonInterval,
                claimX2Button.transform.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
        }

        private void StartGlowRotation()
        {
            _glowRotationTween = glowImage.transform
                .DOLocalRotate(new Vector3(0f, 0f, -360f), GlowRotationDuration, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear)
                .SetLoops(-1)
                .SetLink(gameObject);
        }

        private void SetProgressText(float progressValue)
        {
            fillAmountText.SetText("%{0}", Mathf.RoundToInt(progressValue * 100f));
        }
    }
}