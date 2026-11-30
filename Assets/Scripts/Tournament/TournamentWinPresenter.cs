using Collectible;
using GameConfig;
using General;
using General.EventDispatcher;
using SavedData;
using UI.General;
using UI.Shop;

namespace Tournament
{
    public class TournamentWinPresenter : BasePresenter<TournamentWinView>
    {
        private ISavedDataService _savedDataService;
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;
        private int _coinPrize;
        private bool _isClaiming;

        protected override void OnInitialize()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.OkClicked += OnOkClicked;
        }

        public override void ViewShown()
        {
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            _coinPrize = remoteConfigModel.tournamentWinCoinPrize;
            _isClaiming = false;
            View.SetCoinCount(collectibleModel.TotalGolds);
            View.SetPrizeCount(_coinPrize);
            View.SetButtonInteractable(true);
        }

        public override void Cleanup()
        {
            View.OkClicked -= OnOkClicked;
            base.Cleanup();
        }

        private void OnOkClicked()
        {
            if (_isClaiming)
            {
                return;
            }

            _isClaiming = true;
            View.SetButtonInteractable(false);

            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            collectibleModel.TotalGolds += _coinPrize;
            _savedDataService.SaveData(collectibleModel);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            View.PlayCoinAnimation(collectibleModel.TotalGolds, OnCoinFlyCompleted);
        }

        private void OnCoinFlyCompleted()
        {
            _uiService.HidePopup<TournamentWinPresenter>();
            _uiService.HidePopup<TournamentPresenter>();
            _eventDispatcherService.Dispatch(new TournamentProgressContinuedSignal());
        }
    }
}