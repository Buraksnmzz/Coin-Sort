using General;
using General.EventDispatcher;
using OutOfMoves;
using UI.General;

namespace Tournament
{
    public class TournamentPresenter : BasePresenterWithData<TournamentView, TournamentViewData>
    {
        private ITournamentService _tournamentService;
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;
        private bool _isWinViewShown;

        protected override void OnInitialize()
        {
            _tournamentService = ServiceLocator.GetService<ITournamentService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.ContinueClicked += OnContinueClicked;
            View.RefreshRequested += RefreshRemainingTime;
            View.StepAnimationCompleted += OnStepAnimationCompleted;
        }

        protected override void OnDataSet()
        {
            _isWinViewShown = false;
            View.SetData(Data);
        }

        public override void ViewShown()
        {
            RefreshRemainingTime();
            View.PlayStepAnimation(Data);
        }

        public override void Cleanup()
        {
            View.ContinueClicked -= OnContinueClicked;
            View.RefreshRequested -= RefreshRemainingTime;
            View.StepAnimationCompleted -= OnStepAnimationCompleted;
            base.Cleanup();
        }

        private void RefreshRemainingTime()
        {
            _tournamentService.Refresh();
            View.SetRemainingTime(_tournamentService.ActiveRemainingTime);
        }

        private void OnContinueClicked()
        {
            if (Data.Mode == TournamentViewMode.Win)
            {
                return;
            }

            _uiService.HidePopup<TournamentPresenter>();

            switch (Data.Continuation)
            {
                case TournamentContinuation.CompleteLevel:
                    _eventDispatcherService.Dispatch(new TournamentProgressContinuedSignal());
                    break;
                case TournamentContinuation.ShowRestart:
                    _uiService.ShowPopup<RestartPresenter>();
                    break;
            }
        }

        private void OnStepAnimationCompleted()
        {
            if (Data.Mode != TournamentViewMode.Win || _isWinViewShown)
            {
                return;
            }

            _isWinViewShown = true;
            _uiService.ShowPopup<TournamentWinPresenter>();
        }
    }

    public sealed class TournamentProgressContinuedSignal : ISignal
    {
    }
}