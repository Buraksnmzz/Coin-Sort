using System;
using General;
using IAP;
using TMPro;
using UI.General;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    public class ProgressiveOfferView : BaseView
    {
        [SerializeField] private Button purchaseButton;
        [SerializeField] private TextMeshProUGUI purchaseValueText;
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI fansText;
        [SerializeField] private TextMeshProUGUI handsText;
        [SerializeField] private TextMeshProUGUI hammersText;
        [SerializeField] private TextMeshProUGUI livesHoursText;
        [SerializeField] private Button closeButton;

        public event Action PurchaseClicked;
        public event Action CloseClicked;
        public event Action AvailabilityRefreshRequested;

        private void Update()
        {
            AvailabilityRefreshRequested?.Invoke();
        }

        protected override void Awake()
        {
            base.Awake();
            purchaseButton.onClick.AddListener(() => PurchaseClicked?.Invoke());
            closeButton.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public void SetProduct(string productId)
        {
            var reward = OfferPurchase.GetReward(productId);
            coinsText.SetText(reward.coins.ToString());
            fansText.SetText("x" + reward.fans.ToString());
            handsText.SetText("x" + reward.hands.ToString());
            hammersText.SetText("x" + reward.hammers.ToString());
            livesHoursText.SetText(reward.unlimitedLivesDurationHours.ToString() + "h");
            var price = ServiceLocator.GetService<IIAPService>().GetLocalizedPrice(productId);
            purchaseButton.interactable = !string.IsNullOrEmpty(price);
            purchaseValueText.SetText(string.IsNullOrEmpty(price) ? "--" : price);
        }

        public Transform PurchaseTransform => purchaseButton.transform;
    }
}
