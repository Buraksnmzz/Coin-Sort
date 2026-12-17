using Collectible;
using GameConfig;
using General;
using General.EventDispatcher;
using Lives;
using SavedData;
using UI.General;
using UI.Shop;

namespace DailyReward
{
    public class DailyRewardPresenter : BasePresenter<DailyRewardView>
    {
        private const int DailyRewardCardCount = 4;
        private const int UnlimitedLivesRewardCardIndex = 1;
        private const int UnlimitedLivesRewardDurationHours = 1;

        private ISavedDataService _savedDataService;
        private IDailyRewardService _dailyRewardService;
        private IAdsService _adsService;
        private IEventDispatcherService _eventDispatcherService;
        private ILivesService _livesService;
        private bool _isRewardedVideoPlaying;
        private bool _isCardCompletionAnimating;

        protected override void OnInitialize()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _dailyRewardService = ServiceLocator.GetService<IDailyRewardService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _livesService = ServiceLocator.GetService<ILivesService>();
            View.DailyRewardCardClicked += OnDailyRewardCardClicked;
            View.OneHourRewardCollectClicked += OnOneHourRewardCollectClicked;
            View.TimerUpdated += RefreshView;
        }

        public override void ViewShown()
        {
            RefreshView();
            View.SetFillBar(_dailyRewardService.CompletedCardCount);
            View.SetCoinCount(_savedDataService.GetModel<CollectibleModel>().TotalGolds);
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
            if (_isRewardedVideoPlaying || _isCardCompletionAnimating ||
                cardIndex != _dailyRewardService.CompletedCardCount)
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

            CompleteDailyRewardCard(cardIndex);
        }

        private void CompleteDailyRewardCard(int cardIndex)
        {
            _dailyRewardService.CompleteCard(cardIndex);
            GrantDailyReward(cardIndex);
            _isCardCompletionAnimating = true;
            View.AnimateFillBar(_dailyRewardService.CompletedCardCount, OnCardCompletionAnimationCompleted);
        }

        private void GrantDailyReward(int cardIndex)
        {
            if (cardIndex == UnlimitedLivesRewardCardIndex)
            {
                _livesService.AddUnlimitedLives(UnlimitedLivesRewardDurationHours);
                return;
            }

            var finalCoinCount = AddCoins(GetDailyRewardAmount(_savedDataService.GetModel<RemoteConfigModel>(), cardIndex));
            View.PlayDailyRewardCoinFly(cardIndex, finalCoinCount);
        }

        private void OnCardCompletionAnimationCompleted()
        {
            _isCardCompletionAnimating = false;
            RefreshView();
        }

        private void OnOneHourRewardCollectClicked()
        {
            if (!_dailyRewardService.IsOneHourRewardAvailable)
                return;

            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            _dailyRewardService.CollectOneHourReward();
            var finalCoinCount = AddCoins(remoteConfigModel.oneHourRewardCoins);
            View.PlayOneHourRewardCoinFly(finalCoinCount);
            RefreshView();
        }

        private int AddCoins(int amount)
        {
            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            collectibleModel.TotalGolds += amount;
            _savedDataService.SaveData(collectibleModel);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            return collectibleModel.TotalGolds;
        }

        private void RefreshView()
        {
            _dailyRewardService.Refresh();
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            if (!_isCardCompletionAnimating)
            {
                for (var cardIndex = 0; cardIndex < DailyRewardCardCount; cardIndex++)
                {
                    var state = GetCardState(cardIndex);
                    View.SetDailyRewardCard(cardIndex, GetDailyRewardText(remoteConfigModel, cardIndex), state);
                }
            }

            View.SetOneHourReward(
                remoteConfigModel.oneHourRewardCoins,
                _dailyRewardService.IsOneHourRewardAvailable,
                _dailyRewardService.OneHourRewardRemainingSeconds);
            View.SetRefreshRemainingTime(
                _dailyRewardService.IsRefreshTimerActive,
                _dailyRewardService.RefreshRemainingSeconds);
        }

        private DailyRewardCardState GetCardState(int cardIndex)
        {
            if (cardIndex < _dailyRewardService.CompletedCardCount)
                return DailyRewardCardState.Claimed;

            if (cardIndex > _dailyRewardService.CompletedCardCount)
                return DailyRewardCardState.NotReady;

            return DailyRewardCardState.FreeWithVideo;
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

        private static string GetDailyRewardText(RemoteConfigModel remoteConfigModel, int cardIndex)
        {
            return cardIndex == UnlimitedLivesRewardCardIndex
                ? $"{UnlimitedLivesRewardDurationHours}h"
                : $"x{GetDailyRewardAmount(remoteConfigModel, cardIndex)}";
        }
    }
}