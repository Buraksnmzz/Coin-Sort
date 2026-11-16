using System;
using Collectible;
using GameConfig;
using General;
using General.EventDispatcher;
using SavedData;
using Shop;
using UI.General;
using UI.Shop;

namespace Gameplay
{
    public class RentSlotPresenter : BasePresenter<RentSlotView>
    {
        public event Action RentRequested;

        private ISavedDataService _savedDataService;
        private IUIService _uiService;
        private IAdsService _adsService;
        private IEventDispatcherService _eventDispatcherService;
        private int _coinCost;

        protected override void OnInitialize()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.CloseButtonClicked += OnCloseButtonClicked;
            View.CoinButtonClicked += OnCoinButtonClicked;
            View.VideoButtonClicked += OnVideoButtonClicked;
        }

        public override void ViewShown()
        {
            _coinCost = _savedDataService.GetModel<RemoteConfigModel>().rentableSlotCoinCost;
            View.SetCoinCost(_coinCost);
            View.SetCoinFlyAmount(_savedDataService.GetModel<CollectibleModel>().TotalGolds);
        }

        private void OnCloseButtonClicked()
        {
            _uiService.HidePopup<RentSlotPresenter>();
        }

        private void OnCoinButtonClicked()
        {
            var coins = _savedDataService.GetModel<CollectibleModel>();
            if (coins.TotalGolds < _coinCost)
            {
                _uiService.ShowPopup<ShopPresenter>();
                return;
            }

            coins.TotalGolds -= _coinCost;
            _savedDataService.SaveData(coins);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            RentRequested?.Invoke();
            _uiService.HidePopup<RentSlotPresenter>();
        }

        private void OnVideoButtonClicked()
        {
            _adsService.GetReward(success =>
            {
                if (!success)
                {
                    return;
                }

                RentRequested?.Invoke();
                _uiService.HidePopup<RentSlotPresenter>();
            });
        }

        public override void Cleanup()
        {
            View.CloseButtonClicked -= OnCloseButtonClicked;
            View.CoinButtonClicked -= OnCoinButtonClicked;
            View.VideoButtonClicked -= OnVideoButtonClicked;
            base.Cleanup();
        }
    }
}