using System;
using Collectible;
using GameConfig;
using General;
using General.EventDispatcher;
using SavedData;
using Shop;
using UI.General;
using UI.Shop;

namespace Booster
{
    public class GetBoosterPresenter : BasePresenterWithData<GetBoosterView, BoosterType>
    {
        private ISavedDataService _savedDataService;
        private IBoosterService _boosterService;
        private IAdsService _adsService;
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;
        private int _coinAmount;
        private int _coinCost;
        private int _videoAmount;

        protected override void OnInitialize()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _boosterService = ServiceLocator.GetService<IBoosterService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.CloseButtonClicked += OnCloseButtonClicked;
            View.CoinButtonClicked += OnCoinButtonClicked;
            View.VideoButtonClicked += OnVideoButtonClicked;
        }

        protected override void OnDataSet()
        {
            var config = _savedDataService.GetModel<RemoteConfigModel>();
            _coinAmount = config.boosterCoinAmount;
            _videoAmount = config.boosterVideoAmount;
            _coinCost = Data switch
            {
                BoosterType.Shuffle => config.shuffleBoosterCoinCost,
                BoosterType.Hammer => config.hammerBoosterCoinCost,
                BoosterType.Hand => config.handBoosterCoinCost,
                BoosterType.Swap => config.swapBoosterCoinCost,
                _ => throw new ArgumentOutOfRangeException(nameof(Data), Data, null)
            };
            View.SetBooster(Data, _coinAmount, _coinCost, _videoAmount);
            View.SetCoinFlyAmount(_savedDataService.GetModel<CollectibleModel>().TotalGolds);
        }

        public override void Cleanup()
        {
            View.CloseButtonClicked -= OnCloseButtonClicked;
            View.CoinButtonClicked -= OnCoinButtonClicked;
            View.VideoButtonClicked -= OnVideoButtonClicked;
            base.Cleanup();
        }

        private void OnCloseButtonClicked()
        {
            _uiService.HidePopup<GetBoosterPresenter>();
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
            GrantBooster(_coinAmount);
        }

        private void OnVideoButtonClicked()
        {
            var boosterType = Data;
            var videoAmount = _videoAmount;
            _adsService.GetReward(success =>
            {
                if (success)
                {
                    GrantBooster(boosterType, videoAmount);
                }
            });
        }

        private void GrantBooster(int amount)
        {
            GrantBooster(Data, amount);
        }

        private void GrantBooster(BoosterType boosterType, int amount)
        {
            _boosterService.AddAmount(boosterType, amount);
            _eventDispatcherService.Dispatch(new BoosterAmountChangedSignal());
            _uiService.HidePopup<GetBoosterPresenter>();
        }
    }
}