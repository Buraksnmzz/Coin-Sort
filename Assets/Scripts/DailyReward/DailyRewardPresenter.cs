using Collectible;
using GameConfig;
using General;
using General.EventDispatcher;
using SavedData;
using UI.General;
using UI.Shop;

namespace DailyReward
{
    public class DailyRewardPresenter: BasePresenter<DailyRewardView>
    {
        private const int DailyRewardCardCount = 4;

        private ISavedDataService _savedDataService;
        private IDailyRewardService _dailyRewardService;
        private IAdsService _adsService;
        private IEventDispatcherService _eventDispatcherService;
        private bool _isRewardedVideoPlaying;

        protected override void OnInitialize()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _dailyRewardService = ServiceLocator.GetService<IDailyRewardService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.DailyRewardCardClicked += OnDailyRewardCardClicked;
            View.OneHourRewardCollectClicked += OnOneHourRewardCollectClicked;
            View.TimerUpdated += RefreshView;
        }

        public override void ViewShown()
        {
            RefreshView();
        }

        public override void Cleanup()
        {
            View.DailyRewardCardClicked -= OnDailyRewardCardClicked;
            View.OneHourRewardCollectClicked -= OnOneHourRewardCollectClicked;
            View.TimerUpdated -= RefreshView;
            base.Cleanup();
        }

        private void OnDailyRewardCardClicked(int cardIndex)
        {
            if (_isRewardedVideoPlaying || cardIndex != _dailyRewardService.CompletedCardCount)
                return;

            _isRewardedVideoPlaying = true;
            RefreshView();
            _adsService.GetReward(success => OnDailyRewardVideoCompleted(cardIndex, success));
        }

        private void OnDailyRewardVideoCompleted(int cardIndex, bool success)
        {
            _isRewardedVideoPlaying = false;
            if (!success)
            {
                RefreshView();
                return;
            }

            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            var rewardCoins = GetDailyRewardAmount(remoteConfigModel, cardIndex);
            _dailyRewardService.CompleteCard(cardIndex);
            AddCoins(rewardCoins);
            RefreshView();
        }

        private void OnOneHourRewardCollectClicked()
        {
            if (!_dailyRewardService.IsOneHourRewardAvailable)
                return;

            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            _dailyRewardService.CollectOneHourReward();
            AddCoins(remoteConfigModel.oneHourRewardCoins);
            RefreshView();
        }

        private void AddCoins(int amount)
        {
            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            collectibleModel.TotalGolds += amount;
            _savedDataService.SaveData(collectibleModel);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
        }

        private void RefreshView()
        {
            _dailyRewardService.Refresh();
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            for (var cardIndex = 0; cardIndex < DailyRewardCardCount; cardIndex++)
            {
                var state = GetCardState(cardIndex);
                View.SetDailyRewardCard(cardIndex, GetDailyRewardAmount(remoteConfigModel, cardIndex), state);
            }

            View.SetOneHourReward(
                remoteConfigModel.oneHourRewardCoins,
                _dailyRewardService.IsOneHourRewardAvailable,
                _dailyRewardService.OneHourRewardRemainingSeconds);
        }

        private DailyRewardCardState GetCardState(int cardIndex)
        {
            if (cardIndex < _dailyRewardService.CompletedCardCount)
                return DailyRewardCardState.Completed;

            return cardIndex == _dailyRewardService.CompletedCardCount
                ? DailyRewardCardState.Current
                : DailyRewardCardState.Locked;
        }

        private static int GetDailyRewardAmount(RemoteConfigModel remoteConfigModel, int cardIndex)
        {
            return cardIndex switch
            {
                0 => remoteConfigModel.dailyRewardAmount1,
                1 => remoteConfigModel.dailyRewardAmount2,
                2 => remoteConfigModel.dailyRewardAmount3,
                3 => remoteConfigModel.dailyRewardAmount4,
                _ => throw new System.ArgumentOutOfRangeException(nameof(cardIndex), cardIndex, null)
            };
        }
    }
}