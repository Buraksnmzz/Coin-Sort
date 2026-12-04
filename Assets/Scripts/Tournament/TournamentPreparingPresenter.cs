using General;
using UI.General;

namespace Tournament
{
    public class TournamentPreparingPresenter : BasePresenter<TournamentPreparingView>
    {
        private ITournamentService _tournamentService;
        private IUIService _uiService;

        protected override void OnInitialize()
        {
            _tournamentService = ServiceLocator.GetService<ITournamentService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            View.ContinueClicked += OnContinueClicked;
        }

        public override void Cleanup()
        {
            View.ContinueClicked -= OnContinueClicked;
            base.Cleanup();
        }

        private void OnContinueClicked()
        {
            _uiService.HidePopup<TournamentPreparingPresenter>();
            _uiService.ShowPopup<TournamentPresenter, TournamentViewData>(
                _tournamentService.CreateOverviewData());
        }
    }
}