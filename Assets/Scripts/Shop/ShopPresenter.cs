using System;
using Collectible;
using General;
using General.EventDispatcher;
using IAP;
using SavedData;
using Sound;
using UI.General;
using UI.Settings;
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
        private IIAPService _iapService;
        private ProgressiveOfferService _progressiveOfferService;
        private string _currentOfferProductId;
        private bool _isCurrentOfferInitialized;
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
            _iapService = ServiceLocator.GetService<IIAPService>();
            _progressiveOfferService = new ProgressiveOfferService();
            View.CurrentOfferPurchased += OnCurrentOfferPurchased;
            View.OfferRefreshRequested += OnOfferRefreshRequested;
            View.Closed += OnClosed;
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
            RefreshOffers();
        }

        public override void ViewShown()
        {
            base.ViewShown();
            _eventDispatcherService.AddListener<CoinChangedSignal>(OnCoinChanged);
            View.SetCoinCount(_savedDataService.GetModel<CollectibleModel>().TotalGolds);
            RefreshOffers();
            View.PlayContentEntrance();
            //YoogoLabManager.HideBanner();
        }

        public override void ViewHidden()
        {
            if (_eventDispatcherService != null)
                _eventDispatcherService.RemoveListener<CoinChangedSignal>(OnCoinChanged);

            base.ViewHidden();
        }

        public override void Cleanup()
        {
            View.CurrentOfferPurchased -= OnCurrentOfferPurchased;
            View.OfferRefreshRequested -= OnOfferRefreshRequested;
            View.Closed -= OnClosed;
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

        private void RefreshOffers()
        {
            var isStoreInitialized = _iapService.IsInitialized;
            var ownsNoAds = _savedDataService.GetModel<SettingsModel>().IsNoAds ||
                            _iapService.IsPurchased(ProductIds.NoAdsOnly) ||
                            _iapService.IsPurchased(ProductIds.NoAdsPack);
            var isNoAdsOfferVisible = isStoreInitialized && !ownsNoAds;
            View.SetNonConsumableOffers(
                isStoreInitialized && !_iapService.IsPurchased(ProductIds.BeginnerPack),
                isNoAdsOfferVisible,
                isNoAdsOfferVisible);

            var productId = GetCurrentOfferProductId();
            if (_isCurrentOfferInitialized && _currentOfferProductId == productId)
                return;

            _isCurrentOfferInitialized = true;
            _currentOfferProductId = productId;
            View.SetCurrentOffer(productId);
        }

        private string GetCurrentOfferProductId()
        {
            if (!_iapService.IsInitialized)
                return null;

            if (!_iapService.IsPurchased(ProductIds.WelcomeOffer))
                return ProductIds.WelcomeOffer;

            return _progressiveOfferService.TryGetAvailableOffer(out var productId, out _)
                ? productId
                : null;
        }

        private void OnCurrentOfferPurchased()
        {
            if (_currentOfferProductId == ProductIds.WelcomeOffer)
            {
                var settings = _savedDataService.GetModel<SettingsModel>();
                settings.WelcomeOfferPurchased = true;
                _savedDataService.SaveData(settings);
            }
            else
            {
                _progressiveOfferService.RecordPurchase(_currentOfferProductId);
            }

            RefreshOffers();
        }

        private void OnOfferRefreshRequested()
        {
            var currentSecond = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
            if (currentSecond == _lastOfferRefreshSecond)
                return;

            _lastOfferRefreshSecond = currentSecond;
            RefreshOffers();
        }

        private void OnClosed()
        {
            _eventDispatcherService.Dispatch(new ShopClosedSignal());
        }
    }

    public sealed class ShopClosedSignal : ISignal
    {
    }
}