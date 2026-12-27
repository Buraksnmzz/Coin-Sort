using Collectible;
using GameConfig;
using General;
using General.EventDispatcher;
using Gameplay;
using SavedData;
using Sound;
using UI.General;
using UI.Shop;

namespace LevelComplete
{
    public class LevelCompletePresenter: BasePresenter<LevelCompleteView>
    {
        private const int FirstLevel = 1;

        private ISavedDataService _savedDataService;
        private IUIService _uiService;
        private IAdsService _adsService;
        private ILevelProgressService _levelProgressService;
        private IEventDispatcherService _eventDispatcherService;
        private ISoundService _soundService;
        private int _rewardCoins;
        private bool _isClaiming;

        protected override void OnInitialize()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _levelProgressService = ServiceLocator.GetService<ILevelProgressService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _soundService = ServiceLocator.GetService<ISoundService>();
            View.ClaimButtonClicked += OnClaimButtonClicked;
            View.ClaimX2ButtonClicked += OnClaimX2ButtonClicked;
        }

        public override void ViewShown()
        {
            _soundService.PlaySound(ClipName.LevelComplete);
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            _rewardCoins = remoteConfigModel.winRewardCoins;
            _isClaiming = false;
            View.SetRewardAmounts(_rewardCoins);
            GetObstacleProgress(
                _levelProgressService.CurrentLevel,
                remoteConfigModel,
                out var currentProgress,
                out var targetProgress,
                out var targetObstacleType);
            View.SetObstacleProgress(currentProgress, targetProgress);
            View.SetTargetObstacle(targetObstacleType);
            View.SetButtonsInteractable(true);
        }

        public override void Cleanup()
        {
            View.ClaimButtonClicked -= OnClaimButtonClicked;
            View.ClaimX2ButtonClicked -= OnClaimX2ButtonClicked;
            base.Cleanup();
        }

        private void OnClaimButtonClicked()
        {
            ClaimReward(_rewardCoins);
        }

        private void OnClaimX2ButtonClicked()
        {
            if (_isClaiming || !_adsService.IsRewardedAvailable())
            {
                return;
            }

            _isClaiming = true;
            View.SetButtonsInteractable(false);
            _adsService.GetReward(OnRewardedVideoCompleted);
        }

        private void OnRewardedVideoCompleted(bool success)
        {
            if (!success)
            {
                _isClaiming = false;
                View.SetButtonsInteractable(true);
                return;
            }

            AddRewardAndContinue(_rewardCoins * 2);
        }

        private void ClaimReward(int amount)
        {
            if (_isClaiming)
            {
                return;
            }

            _isClaiming = true;
            View.SetButtonsInteractable(false);
            AddRewardAndContinue(amount);
        }

        private void AddRewardAndContinue(int amount)
        {
            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            collectibleModel.TotalGolds += amount;
            _savedDataService.SaveData(collectibleModel);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            _uiService.HidePopup<LevelCompletePresenter>();
            _eventDispatcherService.Dispatch(new LevelCompleteContinuedSignal());
        }

        private static void GetObstacleProgress(
            int currentLevel,
            RemoteConfigModel remoteConfigModel,
            out float currentProgress,
            out float targetProgress,
            out CoinType targetObstacleType)
        {
            var completedLevel = currentLevel - 1;
            if (completedLevel < remoteConfigModel.rainbowUnlockLevel)
            {
                SetObstacleProgress(
                    completedLevel,
                    currentLevel,
                    FirstLevel,
                    remoteConfigModel.rainbowUnlockLevel,
                    CoinType.Rainbow,
                    out currentProgress,
                    out targetProgress,
                    out targetObstacleType);
                return;
            }

            if (completedLevel < remoteConfigModel.hiddenUnlockLevel)
            {
                SetObstacleProgress(
                    completedLevel,
                    currentLevel,
                    remoteConfigModel.rainbowUnlockLevel,
                    remoteConfigModel.hiddenUnlockLevel,
                    CoinType.Hidden,
                    out currentProgress,
                    out targetProgress,
                    out targetObstacleType);
                return;
            }

            if (completedLevel < remoteConfigModel.stickyUnlockLevel)
            {
                SetObstacleProgress(
                    completedLevel,
                    currentLevel,
                    remoteConfigModel.hiddenUnlockLevel,
                    remoteConfigModel.stickyUnlockLevel,
                    CoinType.Sticky,
                    out currentProgress,
                    out targetProgress,
                    out targetObstacleType);
                return;
            }

            if (completedLevel < remoteConfigModel.icedUnlockLevel)
            {
                SetObstacleProgress(
                    completedLevel,
                    currentLevel,
                    remoteConfigModel.stickyUnlockLevel,
                    remoteConfigModel.icedUnlockLevel,
                    CoinType.Iced,
                    out currentProgress,
                    out targetProgress,
                    out targetObstacleType);
                return;
            }

            currentProgress = 1f;
            targetProgress = 1f;
            targetObstacleType = CoinType.Iced;
        }

        private static void SetObstacleProgress(
            int completedLevel,
            int currentLevel,
            int previousUnlockLevel,
            int targetUnlockLevel,
            CoinType obstacleType,
            out float currentProgress,
            out float targetProgress,
            out CoinType targetObstacleType)
        {
            var levelRange = targetUnlockLevel - previousUnlockLevel;
            currentProgress = (float)(completedLevel - previousUnlockLevel) / levelRange;
            targetProgress = (float)(currentLevel - previousUnlockLevel) / levelRange;
            targetObstacleType = obstacleType;
        }
    }

    public sealed class LevelCompleteContinuedSignal : ISignal
    {
    }
}