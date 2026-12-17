using System;
using UnityEngine;
using UnityEngine.UI;
using Shop;
using UI.General;

namespace OutOfMoves
{
    public class OutOfMovesView: BaseView
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Button continueWithCoinButton;
        [SerializeField] private Button continueWithVideoButton;
        [SerializeField] private ShopPackButton endGameOfferButton;
        [SerializeField] private CoinFlyAnimator coinFlyAnimator;

        public event Action CloseButtonClicked;
        public event Action ContinueWithCoinButtonClicked;
        public event Action ContinueWithVideoButtonClicked;
        public event Action EndGameOfferPurchased;

        protected override void Awake()
        {
            base.Awake();
            closeButton.onClick.AddListener(OnCloseButtonClicked);
            continueWithCoinButton.onClick.AddListener(OnContinueWithCoinButtonClicked);
            continueWithVideoButton.onClick.AddListener(OnContinueWithVideoButtonClicked);
            endGameOfferButton.Purchased += () => EndGameOfferPurchased?.Invoke();
        }

        protected override void OnShown()
        {
            base.OnShown();
        }

        public void SetCoinAmount(int coinAmount)
        {
            coinFlyAnimator.SetCoinCount(coinAmount);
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

        private void OnContinueWithCoinButtonClicked()
        {
            ContinueWithCoinButtonClicked?.Invoke();
        }

        private void OnContinueWithVideoButtonClicked()
        {
            ContinueWithVideoButtonClicked?.Invoke();
        }
    }
}