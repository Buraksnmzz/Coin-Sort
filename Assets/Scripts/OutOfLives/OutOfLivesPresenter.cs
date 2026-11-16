using Collectible;
using GameConfig;
using General;
using General.EventDispatcher;
using Lives;
using OutOfMoves;
using SavedData;
using Shop;
using UI.General;
using UI.Shop;

namespace OutOfLives
{
    public class OutOfLivesPresenter : BasePresenter<OutOfLivesView>
    {
        private const int CoinLives = LivesService.MaximumLives;
        private const int VideoLives = 1;

        private IUIService _uiService;
        private ILivesService _livesService;
        private ISavedDataService _savedDataService;
        private IAdsService _adsService;
        private IEventDispatcherService _eventDispatcherService;
        private bool _isVisible;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _livesService = ServiceLocator.GetService<ILivesService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.CoinButtonClicked += OnCoinButtonClicked;
            View.VideoButtonClicked += OnVideoButtonClicked;
            View.TimerRefreshRequested += RefreshTimer;
        }

        public override void ViewShown()
        {
            _isVisible = true;
            View.SetRewards(_savedDataService.GetModel<RemoteConfigModel>().livesCoinCost, CoinLives, VideoLives);
            RefreshTimer();
        }

        public override void ViewHidden()
        {
            _isVisible = false;
        }

        public override void Cleanup()
        {
            View.CoinButtonClicked -= OnCoinButtonClicked;
            View.VideoButtonClicked -= OnVideoButtonClicked;
            View.TimerRefreshRequested -= RefreshTimer;
            base.Cleanup();
        }

        private void RefreshTimer()
        {
            if (!_isVisible)
                return;

            if (_livesService.CurrentLives > 0)
            {
                RestartLevel();
                return;
            }

            View.SetRemainingTime(_livesService.NextLifeRegenerationRemainingSeconds);
        }

        private void OnCoinButtonClicked()
        {
            var coins = _savedDataService.GetModel<CollectibleModel>();
            var cost = _savedDataService.GetModel<RemoteConfigModel>().livesCoinCost;
            if (coins.TotalGolds < cost)
            {
                _uiService.ShowPopup<ShopPresenter>();
                return;
            }

            coins.TotalGolds -= cost;
            _savedDataService.SaveData(coins);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            GrantLives(CoinLives);
        }

        private void OnVideoButtonClicked()
        {
            _adsService.GetReward(success =>
            {
                if (success)
                    GrantLives(VideoLives);
            });
        }

        private void GrantLives(int amount)
        {
            _livesService.AddLives(amount);
            RestartLevel();
        }

        private void RestartLevel()
        {
            _uiService.HidePopup<OutOfLivesPresenter>();
            _eventDispatcherService.Dispatch(new RestartLevelSignal());
        }
    }
}