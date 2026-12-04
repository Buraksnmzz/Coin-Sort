using General;
using UI.General;

namespace Tournament
{
    public class TournamentInfoPresenter : BasePresenter<TournamentInfoView>
    {
        private IUIService _uiService;

        protected override void OnInitialize()
        {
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
            _uiService.HidePopup<TournamentInfoPresenter>();
        }
    }
}