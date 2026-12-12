using System;
using UnityEngine;
using UnityEngine.UI;
using Shop;

namespace OutOfMoves
{
    public class OutOfMovesView: BaseView
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private ShopPackButton endGameOfferButton;

        public event Action CloseButtonClicked;
        public event Action ContinueButtonClicked;
        public event Action EndGameOfferPurchased;

        protected override void Awake()
        {
            base.Awake();
            closeButton.onClick.AddListener(OnCloseButtonClicked);
            continueButton.onClick.AddListener(OnContinueButtonClicked);
            endGameOfferButton.Purchased += () => EndGameOfferPurchased?.Invoke();
        }

        public void RefreshOffer()
        {
            endGameOfferButton.gameObject.SetActive(true);
            endGameOfferButton.Refresh();
        }

        private void OnCloseButtonClicked()
        {
            CloseButtonClicked?.Invoke();
        }

        private void OnContinueButtonClicked()
        {
            ContinueButtonClicked?.Invoke();
        }
    }
}