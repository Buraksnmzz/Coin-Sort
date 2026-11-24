using System;
using Collectible;
using General;
using General.EventDispatcher;
using SavedData;
using Sound;
using UI.General;
using UI.Shop;
using UnityEngine;

namespace Shop
{
    public class ShopPresenter : BasePresenter<ShopView>
    {
        ISavedDataService _savedDataService;
        IEventDispatcherService _eventDispatcherService;
        ISoundService _soundService;
        IHapticService _hapticService;
        private ProgressiveOfferService _progressiveOfferService;
        private string _currentOfferProductId;
        private long _lastOfferRefreshSecond = -1;

        protected override void OnInitialize()
        {
            base.OnInitialize();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _soundService = ServiceLocator.GetService<ISoundService>();
            _eventDispatcherService.AddListener<RewardGivenSignal>(OnRewardGiven);
            _eventDispatcherService.AddListener<ShopRewardClosedSignal>(OnShopRewardClosed);
            _hapticService = ServiceLocator.GetService<IHapticService>();
            _progressiveOfferService = new ProgressiveOfferService();
            View.ProgressiveOfferPurchased += OnProgressiveOfferPurchased;
            View.OfferRefreshRequested += OnOfferRefreshRequested;
        }

        private void OnShopRewardClosed(ShopRewardClosedSignal shopRewardClosedSignal)
        {
            if (shopRewardClosedSignal.isNoAdsOnly)
            {
                View.Hide();
                return;
            }

            View.PlayCoinFly(_savedDataService.GetModel<CollectibleModel>().TotalGolds,
                shopRewardClosedSignal.PurchaseButtonTransform);
        }

        private void OnRewardGiven(RewardGivenSignal rewardGivenSignal)
        {
            _soundService.PlaySound(ClipName.ShopPurchase);
            _hapticService.HapticLow();
        }

        public override void ViewShown()
        {
            base.ViewShown();
            _eventDispatcherService.AddListener<CoinChangedSignal>(OnCoinChanged);
            View.SetCoinCount(_savedDataService.GetModel<CollectibleModel>().TotalGolds);
            RefreshProgressiveOffer();
            YoogoLabManager.HideBanner();
        }

        public override void ViewHidden()
        {
            if (_eventDispatcherService != null)
                _eventDispatcherService.RemoveListener<CoinChangedSignal>(OnCoinChanged);

            base.ViewHidden();
        }

        public override void Cleanup()
        {
            View.ProgressiveOfferPurchased -= OnProgressiveOfferPurchased;
            View.OfferRefreshRequested -= OnOfferRefreshRequested;
            if (_eventDispatcherService != null)
            {
                _eventDispatcherService.RemoveListener<RewardGivenSignal>(OnRewardGiven);
                _eventDispatcherService.RemoveListener<ShopRewardClosedSignal>(OnShopRewardClosed);
                _eventDispatcherService.RemoveListener<CoinChangedSignal>(OnCoinChanged);
            }

            base.Cleanup();
        }

        private void OnCoinChanged(CoinChangedSignal _)
        {
            View.SetCoinCount(_savedDataService.GetModel<CollectibleModel>().TotalGolds);
        }

        private void RefreshProgressiveOffer()
        {
            _currentOfferProductId = _progressiveOfferService.TryGetAvailableOffer(out var productId, out _)
                ? productId
                : null;
            View.SetCurrentOffer(_currentOfferProductId);
        }

        private void OnProgressiveOfferPurchased()
        {
            _progressiveOfferService.RecordPurchase(_currentOfferProductId);
            RefreshProgressiveOffer();
        }

        private void OnOfferRefreshRequested()
        {
            var currentSecond = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
            if (currentSecond == _lastOfferRefreshSecond)
                return;

            _lastOfferRefreshSecond = currentSecond;
            var productId = _progressiveOfferService.TryGetAvailableOffer(out var availableProductId, out _)
                ? availableProductId
                : null;
            if (_currentOfferProductId != productId)
                RefreshProgressiveOffer();
        }
    }
}