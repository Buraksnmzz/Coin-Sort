using System;
using DG.Tweening;
using General;
using IAP;
using TMPro;
using UI.General;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    public class WelcomeOfferView : BaseView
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

        protected override void Awake()
        {
            base.Awake();
            purchaseButton.onClick.AddListener(() => PurchaseClicked?.Invoke());
            closeButton.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public void Refresh()
        {
            var reward = OfferPurchase.GetReward(ProductIds.WelcomeOffer);
            coinsText.SetText(reward.coins.ToString());
            fansText.SetText("x" + reward.fans.ToString());
            handsText.SetText("x" + reward.hands.ToString());
            hammersText.SetText("x" + reward.hammers.ToString());
            livesHoursText.SetText(reward.unlimitedLivesDurationHours.ToString() + "h");
            var price = ServiceLocator.GetService<IIAPService>().GetLocalizedPrice(ProductIds.WelcomeOffer);
            purchaseButton.interactable = !string.IsNullOrEmpty(price);
            purchaseValueText.SetText(string.IsNullOrEmpty(price) ? "--" : price);
            closeButton.transform.localScale = Vector3.zero;
        }

        public void EnableClose()
        {
            closeButton.transform.DOScale(1, 0.4f).SetEase(Ease.OutBack);
        }

        public Transform PurchaseTransform => purchaseButton.transform;
    }
}
