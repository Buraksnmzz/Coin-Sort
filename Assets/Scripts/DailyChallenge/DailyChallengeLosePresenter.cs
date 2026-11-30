using Gameplay;
using General;
using UI.General;

namespace DailyChallenge
{
    public class DailyChallengeLosePresenter : BasePresenter<DailyChallengeLoseView>
    {
        private IDailyChallengeService _dailyChallengeService;
        private IUIService _uiService;

        protected override void OnInitialize()
        {
            base.OnInitialize();
            _dailyChallengeService = ServiceLocator.GetService<IDailyChallengeService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            View.CloseClicked += OnCloseClicked;
        }

        public override void Cleanup()
        {
            View.CloseClicked -= OnCloseClicked;
            base.Cleanup();
        }

        private void OnCloseClicked()
        {
            _dailyChallengeService.ClearActiveDailyChallengeGame();
            _uiService.HidePopup<DailyChallengeLosePresenter>();
            _uiService.HidePopup<GameplayPresenter>(false);
            _uiService.ShowPopup<DailyChallengePresenter>();
        }
    }
}