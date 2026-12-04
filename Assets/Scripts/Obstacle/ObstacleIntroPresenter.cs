using Gameplay;
using General;
using SavedData;
using UI.General;

namespace Obstacle
{
    public class ObstacleIntroPresenter : BasePresenterWithData<ObstacleIntroView, CoinType>
    {
        private ISavedDataService _savedDataService;
        private IUIService _uiService;

        protected override void OnInitialize()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            View.ContinueButtonClicked += OnContinueButtonClicked;
        }

        protected override void OnDataSet()
        {
            View.SetObstacle(Data);
        }

        public override void Cleanup()
        {
            View.ContinueButtonClicked -= OnContinueButtonClicked;
            base.Cleanup();
        }

        private void OnContinueButtonClicked()
        {
            var levelProgressModel = _savedDataService.GetModel<LevelProgressModel>();
            levelProgressModel.IntroducedObstacleTypes.Add(Data);
            _savedDataService.SaveData(levelProgressModel);
            _uiService.HidePopup<ObstacleIntroPresenter>();
        }
    }
}