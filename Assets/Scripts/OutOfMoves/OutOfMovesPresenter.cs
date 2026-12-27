using Collectible;
using GameConfig;
using General;
using General.EventDispatcher;
using Lives;
using OutOfLives;
using SavedData;
using Shop;
using Sound;
using UI.General;
using UI.Shop;

namespace OutOfMoves
{
    public class OutOfMovesPresenter: BasePresenter<OutOfMovesView>
    {
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;
        private ILivesService _livesService;
        private ISavedDataService _savedDataService;
        private IAdsService _adsService;
        private ISoundService _soundService;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _livesService = ServiceLocator.GetService<ILivesService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _soundService = ServiceLocator.GetService<ISoundService>();
            View.CloseButtonClicked += OnCloseButtonClicked;
            View.ContinueWithCoinButtonClicked += OnContinueWithCoinButtonClicked;
            View.ContinueWithVideoButtonClicked += OnContinueWithVideoButtonClicked;
            View.EndGameOfferPurchased += OnEndGameOfferPurchased;
        }

        public override void ViewShown()
        {
            _soundService.PlaySound(ClipName.LevelFail);
            View.RefreshOffer();
            View.SetCoinAmount(_savedDataService.GetModel<CollectibleModel>().TotalGolds);
        }

        private void OnEndGameOfferPurchased()
        {
            _eventDispatcherService.Dispatch(new ShuffleBoardSignal(true));
        }

        public override void Cleanup()
        {
            View.CloseButtonClicked -= OnCloseButtonClicked;
            View.ContinueWithCoinButtonClicked -= OnContinueWithCoinButtonClicked;
            View.ContinueWithVideoButtonClicked -= OnContinueWithVideoButtonClicked;
            View.EndGameOfferPurchased -= OnEndGameOfferPurchased;
            base.Cleanup();
        }

        private void OnCloseButtonClicked()
        {
            _uiService.HidePopup<OutOfMovesPresenter>();
            if (_livesService.CurrentLives == 0)
                _uiService.ShowPopup<OutOfLivesPresenter>();
            else
                _uiService.ShowPopup<LosePresenter>();
        }

        private void OnContinueWithCoinButtonClicked()
        {
            var coins = _savedDataService.GetModel<CollectibleModel>();
            var cost = _savedDataService.GetModel<RemoteConfigModel>().shuffleBoosterCoinCost;
            if (coins.TotalGolds < cost)
            {
                _uiService.ShowPopup<ShopPresenter>();
                return;
            }

            coins.TotalGolds -= cost;
            _savedDataService.SaveData(coins);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            _eventDispatcherService.Dispatch(new ShuffleBoardSignal(true));
        }

        private void OnContinueWithVideoButtonClicked()
        {
            _adsService.GetReward(success =>
            {
                if (success)
                    _eventDispatcherService.Dispatch(new ShuffleBoardSignal(true));
            });
        }
    }
}