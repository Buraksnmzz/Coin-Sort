using System;
using TMPro;
using UI.General;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay
{
    public class RentSlotView : BaseView
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Button coinButton;
        [SerializeField] private Button videoButton;
        [SerializeField] private TextMeshProUGUI coinButtonCostText;
        [SerializeField] private CoinFlyAnimator coinFlyAnimator;

        public event Action CloseButtonClicked;
        public event Action CoinButtonClicked;
        public event Action VideoButtonClicked;

        private void Start()
        {
            closeButton.onClick.AddListener(() => CloseButtonClicked?.Invoke());
            coinButton.onClick.AddListener(() => CoinButtonClicked?.Invoke());
            videoButton.onClick.AddListener(() => VideoButtonClicked?.Invoke());
        }

        public void SetCoinCost(int cost)
        {
            coinButtonCostText.SetText(cost.ToString());
        }

        public void SetCoinFlyAmount(int totalGolds)
        {
            coinFlyAnimator.SetCoinCount(totalGolds);
        }
    }
}