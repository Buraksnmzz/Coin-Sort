using GameConfig;
using General;
using SavedData;
using UI.General;

namespace Tournament
{
    public class TournamentPreparingPresenter : BasePresenter<TournamentPreparingView>
    {
        private ITournamentService _tournamentService;
        private ISavedDataService _savedDataService;
        private IUIService _uiService;

        protected override void OnInitialize()
        {
            _tournamentService = ServiceLocator.GetService<ITournamentService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            View.ContinueClicked += OnContinueClicked;
        }

        public override void ViewShown()
        {
            View.SetTotalPrize(_savedDataService.GetModel<RemoteConfigModel>().tournamentWinCoinPrize);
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