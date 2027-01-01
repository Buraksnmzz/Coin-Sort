using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using UI.General;

namespace Booster
{
    public class GetBoosterView : BaseView
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Image boosterImage;
        [SerializeField] private TextMeshProUGUI boosterInfoText;
        [SerializeField] private TextMeshProUGUI boosterNameText;
        [SerializeField] private TextMeshProUGUI coinButtonAmountText;
        [SerializeField] private TextMeshProUGUI coinButtonCoinText;
        [SerializeField] private TextMeshProUGUI videoButtonAmountText;
        [SerializeField] private Button coinButton;
        [SerializeField] private Button videoButton;
        [SerializeField] private Sprite hammerSprite;
        [SerializeField] private Sprite fanSprite;
        [SerializeField] private Sprite handSprite;
        [SerializeField] private Sprite swapSprite;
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

        public void SetCoinFlyAmount(int totalGolds)
        {
            coinFlyAnimator.SetCoinCount(totalGolds);
        }

        public void SetBooster(BoosterType boosterType, int coinAmount, int coinCost, int videoAmount)
        {
            switch (boosterType)
            {
                case BoosterType.Shuffle:
                    boosterImage.sprite = fanSprite;
                    boosterNameText.SetText("Fan");
                    boosterInfoText.SetText("You can shuffle all coins on the board.");
                    break;
                case BoosterType.Hammer:
                    boosterImage.sprite = hammerSprite;
                    boosterNameText.SetText("Hammer");
                    boosterInfoText.SetText("You can break one coin on the board.");
                    break;
                case BoosterType.Hand:
                    boosterImage.sprite = handSprite;
                    boosterNameText.SetText("Hand");
                    boosterInfoText.SetText("You can move one coin to another slot.");
                    break;
                case BoosterType.Swap:
                    boosterImage.sprite = swapSprite;
                    boosterNameText.SetText("Swap");
                    boosterInfoText.SetText("You can reverse all coins in one slot.");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(boosterType), boosterType, null);
            }

            coinButtonAmountText.SetText(coinAmount.ToString());
            coinButtonCoinText.SetText(coinCost.ToString());
            videoButtonAmountText.SetText(videoAmount.ToString());
        }
    }
}