using General;
using UI.General;

namespace Tournament
{
    public class TournamentStartPresenter : BasePresenter<TournamentStartView>
    {
        private ITournamentService _tournamentService;
        private IUIService _uiService;

        protected override void OnInitialize()
        {
            _tournamentService = ServiceLocator.GetService<ITournamentService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            View.StartButtonClicked += OnStartButtonClicked;
        }

        public override void Cleanup()
        {
            View.StartButtonClicked -= OnStartButtonClicked;
            base.Cleanup();
        }

        private void OnStartButtonClicked()
        {
            _tournamentService.StartTournament();
            _uiService.HidePopup<TournamentStartPresenter>();
            _uiService.ShowPopup<TournamentPresenter, TournamentViewData>(
                _tournamentService.CreateOverviewData());
        }
    }
}