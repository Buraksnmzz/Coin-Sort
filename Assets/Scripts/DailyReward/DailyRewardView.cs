using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UI.General;
using UnityEngine;
using UnityEngine.UI;

namespace DailyReward
{
    public class DailyRewardView : BaseView
    {
        private const float FillBarAnimationDuration = 0.6f;
        private const float FillBarStep = 1f / 3f;

        [SerializeField] private List<DailyRewardCard> dailyRewardCards;
        [SerializeField] private TextMeshProUGUI oneHourRewardText;
        [SerializeField] private TextMeshProUGUI oneHourRemainingTime;
        [SerializeField] private TextMeshProUGUI refreshRemainingTime;
        [SerializeField] private Button oneHourRewardCollectButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject readyImage;
        [SerializeField] private GameObject notReadyImage;
        [SerializeField] private Image fillBar;
        [SerializeField] private CoinFlyAnimator coinFlyAnimator;

        public event Action<int> DailyRewardCardClicked;
        public event Action OneHourRewardCollectClicked;
        public event Action TimerUpdated;

        protected override void Awake()
        {
            base.Awake();

            foreach (var dailyRewardCard in dailyRewardCards)
            {
                dailyRewardCard.Clicked += OnDailyRewardCardClicked;
            }

            oneHourRewardCollectButton.onClick.AddListener(OnOneHourRewardCollectClicked);
        }

        private void Start()
        {
            closeButton.onClick.AddListener(Hide);
        }

        private void Update()
        {
            TimerUpdated?.Invoke();
        }

        public void SetDailyRewardCard(int cardIndex, string rewardText, DailyRewardCardState state)
        {
            dailyRewardCards[cardIndex].SetState(cardIndex, rewardText, state);
        }

        public void SetOneHourReward(int rewardAmount, bool isAvailable, long remainingSeconds)
        {
            oneHourRewardText.text = "x" + rewardAmount;
            oneHourRewardCollectButton.interactable = isAvailable;
            oneHourRemainingTime.text = FormatRemainingTime(remainingSeconds);
            readyImage.SetActive(isAvailable);
            notReadyImage.SetActive(!isAvailable);
        }

        public void SetRefreshRemainingTime(bool isActive, long remainingSeconds)
        {
            refreshRemainingTime.gameObject.SetActive(isActive);
            refreshRemainingTime.text = FormatRefreshRemainingTime(remainingSeconds);
        }

        public void SetCoinCount(int coinCount)
        {
            coinFlyAnimator.SetCoinCount(coinCount);
        }

        public void PlayDailyRewardCoinFly(int cardIndex, int finalCoinCount)
        {
            coinFlyAnimator.Play(dailyRewardCards[cardIndex].transform.position, finalCoinCount);
        }

        public void PlayOneHourRewardCoinFly(int finalCoinCount)
        {
            coinFlyAnimator.Play(oneHourRewardCollectButton.transform.position, finalCoinCount);
        }

        public void SetFillBar(int completedCardCount)
        {
            fillBar.DOKill();
            fillBar.fillAmount = GetFillAmount(completedCardCount);
        }

        public void AnimateFillBar(int completedCardCount, Action completed)
        {
            fillBar.DOKill();
            fillBar.DOFillAmount(GetFillAmount(completedCardCount), FillBarAnimationDuration)
                .SetEase(Ease.InOutSine)
                .OnComplete(() => completed.Invoke());
        }

        private void OnDailyRewardCardClicked(int cardIndex)
        {
            DailyRewardCardClicked?.Invoke(cardIndex);
        }

        private void OnOneHourRewardCollectClicked()
        {
            OneHourRewardCollectClicked?.Invoke();
        }

        private static string FormatRemainingTime(long remainingSeconds)
        {
            var minutes = remainingSeconds / 60;
            var seconds = remainingSeconds % 60;
            return $"{minutes:00}m {seconds:00}s";
        }

        private static string FormatRefreshRemainingTime(long remainingSeconds)
        {
            var hours = remainingSeconds / 3600;
            var minutes = remainingSeconds % 3600 / 60;
            return $"Resets in: {hours}h {minutes} min";
        }

        private static float GetFillAmount(int completedCardCount)
        {
            return Mathf.Clamp01((completedCardCount - 1) * FillBarStep);
        }
    }
}