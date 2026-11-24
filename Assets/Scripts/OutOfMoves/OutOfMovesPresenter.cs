using General;
using General.EventDispatcher;
using Lives;
using OutOfLives;
using UI.General;

namespace OutOfMoves
{
    public class OutOfMovesPresenter: BasePresenter<OutOfMovesView>
    {
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;
        private ILivesService _livesService;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _livesService = ServiceLocator.GetService<ILivesService>();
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
            _uiService.HidePopup<OutOfMovesPresenter>();
            if (_livesService.CurrentLives == 0)
                _uiService.ShowPopup<OutOfLivesPresenter>();
            else
                _uiService.ShowPopup<LosePresenter>();
        }

        private void OnContinueButtonClicked()
        {
            _eventDispatcherService.Dispatch(new ShuffleBoardSignal());
        }
    }
}