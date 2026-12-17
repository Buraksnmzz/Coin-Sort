using GameConfig;
using Gameplay;
using General;
using General.EventDispatcher;
using SavedData;
using UI.General;

namespace DailyChallenge
{
    public class DailyChallengeLosePresenter :
        BasePresenterWithData<DailyChallengeLoseView, DailyChallengeFailCondition>
    {
        private IDailyChallengeService _dailyChallengeService;
        private IUIService _uiService;
        private IAdsService _adsService;
        private ISavedDataService _savedDataService;
        private IEventDispatcherService _eventDispatcherService;
        private int _continueAmount;

        protected override void OnInitialize()
        {
            base.OnInitialize();
            _dailyChallengeService = ServiceLocator.GetService<IDailyChallengeService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.CloseClicked += OnCloseClicked;
            View.ContinueClicked += OnContinueClicked;
        }

        protected override void OnDataSet()
        {
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            _continueAmount = Data == DailyChallengeFailCondition.MoveLimit
                ? remoteConfigModel.dailyChallengeContinueMoveAmount
                : remoteConfigModel.dailyChallengeContinueTimeSeconds;
            View.SetContinueOffer(_continueAmount, Data);
            View.SetContinueButtonInteractable(true);
        }

        public override void Cleanup()
        {
            View.CloseClicked -= OnCloseClicked;
            View.ContinueClicked -= OnContinueClicked;
            base.Cleanup();
        }

        private void OnContinueClicked()
        {
            if (!_adsService.IsRewardedAvailable())
                return;

            View.SetContinueButtonInteractable(false);
            _adsService.GetReward(OnRewardedCompleted);
        }

        private void OnRewardedCompleted(bool success)
        {
            if (!success)
            {
                View.SetContinueButtonInteractable(true);
                return;
            }

            _eventDispatcherService.Dispatch(new DailyChallengeContinuedSignal(Data, _continueAmount));
            _uiService.HidePopup<DailyChallengeLosePresenter>();
        }

        private void OnCloseClicked()
        {
            _dailyChallengeService.ClearActiveDailyChallengeGame();
            _uiService.HidePopup<DailyChallengeLosePresenter>();
            _uiService.HidePopup<GameplayPresenter>(false);
            _uiService.ShowPopup<DailyChallengePresenter>();
        }
    }

    public class DailyChallengeContinuedSignal : ISignal
    {
        public DailyChallengeFailCondition FailCondition { get; }
        public int Amount { get; }

        public DailyChallengeContinuedSignal(DailyChallengeFailCondition failCondition, int amount)
        {
            FailCondition = failCondition;
            Amount = amount;
        }
    }
}