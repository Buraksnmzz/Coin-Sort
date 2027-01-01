using System;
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
        private ITournamentService _tournamentService;
        private int _coinPrize;
        private bool _isClaiming;

        protected override void OnInitialize()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _tournamentService = ServiceLocator.GetService<ITournamentService>();
            View.OkClicked += OnOkClicked;
        }

        public override void ViewShown()
        {
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            var winningPlayerCount = _tournamentService.WinningPlayerCount;
            _coinPrize = RoundUpToNearestTen(
                remoteConfigModel.tournamentWinCoinPrize / (double)winningPlayerCount);
            _isClaiming = false;
            View.SetPrizeAmounts(_coinPrize, remoteConfigModel.tournamentWinCoinPrize);
            View.SetSharingWinnerCount(winningPlayerCount);
            View.SetButtonInteractable(true);
        }

        private static int RoundUpToNearestTen(double value)
        {
            return (int)(Math.Ceiling(value / 10) * 10);
        }

        public override void Cleanup()
        {
            View.OkClicked -= OnOkClicked;
            base.Cleanup();
        }

        private void OnOkClicked()
        {
            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            collectibleModel.TotalGolds += _coinPrize;
            _savedDataService.SaveData(collectibleModel);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            _uiService.HidePopup<TournamentWinPresenter>();
            _uiService.HidePopup<TournamentPresenter>();
            _eventDispatcherService.Dispatch(new TournamentProgressContinuedSignal());
        }

        private void OnCoinFlyCompleted()
        {
            _uiService.HidePopup<TournamentWinPresenter>();
            _uiService.HidePopup<TournamentPresenter>();
            
        }
    }
}