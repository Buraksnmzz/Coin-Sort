using System;
using TMPro;
using UI.General;
using UnityEngine;
using UnityEngine.UI;

namespace OutOfLives
{
    public class OutOfLivesView : BaseView
    {
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Button coinButton;
        [SerializeField] private Button videoButton;
        [SerializeField] private TextMeshProUGUI coinAmountText;
        [SerializeField] private TextMeshProUGUI coinButtonLiveAmountText;
        [SerializeField] private TextMeshProUGUI videoButtonLiveAmountText;

        public event Action CoinButtonClicked;
        public event Action VideoButtonClicked;
        public event Action TimerRefreshRequested;

        private void Start()
        {
            coinButton.onClick.AddListener(() => CoinButtonClicked?.Invoke());
            videoButton.onClick.AddListener(() => VideoButtonClicked?.Invoke());
        }

        private void Update()
        {
            TimerRefreshRequested?.Invoke();
        }

        public void SetRewards(int coinCost, int coinLives, int videoLives)
        {
            coinAmountText.SetText(coinCost.ToString());
            coinButtonLiveAmountText.SetText("+" + coinLives);
            videoButtonLiveAmountText.SetText("+" + videoLives);
        }

        public void SetRemainingTime(long remainingSeconds)
        {
            timerText.SetText($"{remainingSeconds / 60:00}:{remainingSeconds % 60:00}");
        }
    }
}