using General;
using General.EventDispatcher;
using Lives;
using OutOfLives;
using Tournament;
using UI.General;

namespace OutOfMoves
{
    public class LosePresenter: BasePresenter<LoseView>
    {
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;
        private ILivesService _livesService;
        private ITournamentService _tournamentService;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _livesService = ServiceLocator.GetService<ILivesService>();
            _tournamentService = ServiceLocator.GetService<ITournamentService>();
            View.CloseButtonClicked += OnCloseButtonClicked;
            View.ContinueButtonClicked += OnContinueButtonClicked;
            View.EndGameOfferPurchased += OnEndGameOfferPurchased;
        }

        public override void ViewShown()
        {
            View.RefreshOffer();
        }

        private void OnEndGameOfferPurchased()
        {
            _eventDispatcherService.Dispatch(new ShuffleBoardSignal(true));
        }

        public override void Cleanup()
        {
            View.CloseButtonClicked -= OnCloseButtonClicked;
            View.ContinueButtonClicked -= OnContinueButtonClicked;
            View.EndGameOfferPurchased -= OnEndGameOfferPurchased;
            base.Cleanup();
        }

        private void OnCloseButtonClicked()
        {
            _uiService.HidePopup<LosePresenter>();

            _tournamentService.Refresh();
            if (_tournamentService.IsActive)
            {
                _uiService.ShowPopup<TournamentPresenter, TournamentViewData>(
                    _tournamentService.FailTournament());
                return;
            }

            if (_livesService.CurrentLives == 0)
                _uiService.ShowPopup<OutOfLivesPresenter>();
            else
                _uiService.ShowPopup<RestartPresenter>();
        }

        private void OnContinueButtonClicked()
        {
            _eventDispatcherService.Dispatch(new ShuffleBoardSignal());
        }
    }
}