using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DailyReward
{
    public class DailyRewardView: BaseView
    {
        [SerializeField] private List<DailyRewardCard>  dailyRewardCards;
        [SerializeField] private TextMeshProUGUI oneHourRewardText;
        [SerializeField] private TextMeshProUGUI oneHourRemainingTime;
        [SerializeField] private Button oneHourRewardCollectButton;
        [SerializeField] private Button closeButton;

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

        public void SetDailyRewardCard(int cardIndex, int rewardAmount, DailyRewardCardState state)
        {
            dailyRewardCards[cardIndex].SetState(cardIndex, rewardAmount, state);
        }

        public void SetOneHourReward(int rewardAmount, bool isAvailable, long remainingSeconds)
        {
            oneHourRewardText.text = rewardAmount.ToString();
            oneHourRewardCollectButton.gameObject.SetActive(isAvailable);
            oneHourRemainingTime.text = FormatRemainingTime(remainingSeconds);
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
    }
}