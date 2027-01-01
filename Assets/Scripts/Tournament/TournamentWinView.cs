using System;
using DG.Tweening;
using General;
using Sound;
using TMPro;
using UI.General;
using UnityEngine;
using UnityEngine.UI;

namespace Tournament
{
    public class TournamentWinView : BaseView
    {
        private const float ScaleDuration = 0.4f;
        private const float StepDelay = 0.3f;
        private const float HeaderStartScale = 3f;
        private const float PlayerStretchDurationRatio = 0.5f;
        private const float PlayerSquashDurationRatio = 0.25f;

        private static readonly Vector3 PlayerStretchScale = new Vector3(0.9f, 1.1f, 1f);
        private static readonly Vector3 PlayerSquashScale = new Vector3(1.1f, 0.9f, 1f);

        [SerializeField] private Button okButton;
        [SerializeField] private TextMeshProUGUI coinPrizeText;
        [SerializeField] private TextMeshProUGUI sharingPrizeText;
        [SerializeField] private TextMeshProUGUI totalPrizeText;
        [SerializeField] private Image headerImage;
        [SerializeField] private Transform prizeImage;
        [SerializeField] private Transform goldImage;
        [SerializeField] private Transform playerImage;
        [SerializeField] private Transform opponentImage;
        [SerializeField] private ParticleSystem goldParticle;

        public event Action OkClicked;

        private Sequence _animationSequence;
        private ISoundService _soundService;

        protected override void Awake()
        {
            base.Awake();
            _soundService = ServiceLocator.GetService<ISoundService>();
            okButton.onClick.AddListener(OnOkClicked);
        }

        public override void Show()
        {
            PrepareVisuals();
            base.Show();
        }

        protected override void OnShown()
        {
            base.OnShown();
            AnimateVisuals();
        }

        public void SetButtonInteractable(bool isInteractable)
        {
            okButton.interactable = isInteractable;
        }

        protected override void OnDestroy()
        {
            _animationSequence?.Kill();
            okButton.onClick.RemoveListener(OnOkClicked);
            base.OnDestroy();
        }

        private void OnOkClicked()
        {
            OkClicked?.Invoke();
        }

        public void SetPrizeAmounts(int coinPrize, int totalPrize)
        {
            coinPrizeText.text = coinPrize.ToString();
            totalPrizeText.text = totalPrize.ToString();
        }

        public void SetSharingWinnerCount(int winningPlayerCount)
        {
            sharingPrizeText.SetText(
                "You are sharing the reward with {0} other winners:",
                winningPlayerCount);
        }

        private void PrepareVisuals()
        {
            _animationSequence?.Kill();
            headerImage.transform.localScale = Vector3.one * HeaderStartScale;
            var headerColor = headerImage.color;
            headerColor.a = 0f;
            headerImage.color = headerColor;
            prizeImage.localScale = Vector3.zero;
            goldImage.localScale = Vector3.zero;
            playerImage.localScale = Vector3.zero;
            opponentImage.localScale = Vector3.zero;
            okButton.transform.localScale = Vector3.zero;
            goldParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void AnimateVisuals()
        {
            var playerScaleSequence = DOTween.Sequence()
                .Append(playerImage.DOScale(
                    PlayerStretchScale,
                    ScaleDuration * PlayerStretchDurationRatio).SetEase(Ease.OutCubic))
                .Append(playerImage.DOScale(
                    PlayerSquashScale,
                    ScaleDuration * PlayerSquashDurationRatio).SetEase(Ease.InOutCubic))
                .Append(playerImage.DOScale(
                    Vector3.one,
                    ScaleDuration * PlayerSquashDurationRatio).SetEase(Ease.OutCubic));

            _animationSequence = DOTween.Sequence().SetLink(gameObject);
            _animationSequence.Insert(
                0f,
                headerImage.transform.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            _animationSequence.Insert(0f, headerImage.DOFade(1f, ScaleDuration).SetEase(Ease.Linear));
            _animationSequence.Insert(
                StepDelay,
                prizeImage.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            _animationSequence.Insert(
                StepDelay * 2f,
                goldImage.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            _animationSequence.InsertCallback(StepDelay * 2f, PlayGoldRewardEffect);
            _animationSequence.Insert(StepDelay * 3f, playerScaleSequence);
            _animationSequence.Insert(
                StepDelay * 4f,
                opponentImage.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            _animationSequence.Insert(
                StepDelay * 5f,
                okButton.transform.DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
        }

        private void PlayGoldRewardEffect()
        {
            goldParticle.Play();
            _soundService.PlaySound(ClipName.DcWinView);
        }
    }
}