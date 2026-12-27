using System;
using System.Collections.Generic;
using Collectible;
using GameConfig;
using Gameplay;
using General;
using General.EventDispatcher;
using IAP;
using SavedData;
using Shop;
using Sound;
using UI.General;
using UI.Shop;

namespace DailyChallenge
{
    public class DailyChallengePresenter : BasePresenter<DailyChallengeView>
    {
        private IDailyChallengeService _dailyChallengeService;
        private IUIService _uiService;
        private IAdsService _adsService;
        private IIAPService _iapService;
        private ISavedDataService _savedDataService;
        private IEventDispatcherService _eventDispatcherService;
        private ISoundService _soundService;
        private readonly Queue<int> _pendingMilestoneRewards = new Queue<int>();
        private bool _areAllDaysUnlocked;

        protected override void OnInitialize()
        {
            base.OnInitialize();
            _dailyChallengeService = ServiceLocator.GetService<IDailyChallengeService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _iapService = ServiceLocator.GetService<IIAPService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _soundService = ServiceLocator.GetService<ISoundService>();
            View.PreviousMonthClicked += OnPreviousMonthClicked;
            View.NextMonthClicked += OnNextMonthClicked;
            View.PlayClicked += OnPlayClicked;
            View.DayClicked += OnDayClicked;
            View.DebugCompleteDayClicked += OnDebugCompleteDayClicked;
            View.DebugResetAllDaysClicked += OnDebugResetAllDaysClicked;
            View.DebugCompleteAllDaysClicked += OnDebugCompleteAllDaysClicked;
            View.BackButtonClicked += OnBackButtonClicked;
            View.CompletedDayPulseCompleted += OnCompletedDayPulseCompleted;
            View.UnlockAllDaysClicked += OnUnlockAllDaysClicked;
        }

        private void OnBackButtonClicked()
        {
            _dailyChallengeService.SelectLatestPlayableUncompletedDayFromCurrentDate();
            _uiService.HidePopup<DailyChallengePresenter>();
            _uiService.ShowPopup<GameplayPresenter>();
        }

        public override void ViewShown()
        {
            base.ViewShown();
            _areAllDaysUnlocked = _iapService.IsPurchased(ProductIds.DailyChallengeUnlockAllDays);
            _dailyChallengeService.SetAllDaysUnlocked(_areAllDaysUnlocked);
            _dailyChallengeService.SelectLatestPlayableUncompletedDayFromCurrentDate();
            RefreshView();
        }

        public override void Cleanup()
        {
            if (View != null)
            {
                View.PreviousMonthClicked -= OnPreviousMonthClicked;
                View.NextMonthClicked -= OnNextMonthClicked;
                View.PlayClicked -= OnPlayClicked;
                View.DayClicked -= OnDayClicked;
                View.DebugCompleteDayClicked -= OnDebugCompleteDayClicked;
                View.DebugResetAllDaysClicked -= OnDebugResetAllDaysClicked;
                View.DebugCompleteAllDaysClicked -= OnDebugCompleteAllDaysClicked;
                View.BackButtonClicked -= OnBackButtonClicked;
                View.CompletedDayPulseCompleted -= OnCompletedDayPulseCompleted;
                View.UnlockAllDaysClicked -= OnUnlockAllDaysClicked;
            }

            base.Cleanup();
        }

        private void OnPreviousMonthClicked()
        {
            _dailyChallengeService.NavigateToPreviousMonth();
            RefreshView();
        }

        private void OnNextMonthClicked()
        {
            _dailyChallengeService.NavigateToNextMonth();
            RefreshView();
        }

        private void OnDayClicked(int day)
        {
            _dailyChallengeService.SelectDay(day);
            RefreshView();
        }

        private void OnPlayClicked()
        {
            var selectedDay = _dailyChallengeService.GetSelectedDay();
            if (selectedDay == null || !selectedDay.Active)
                return;

            if (_dailyChallengeService.IsSelectedDayRewardedVideoRequired())
            {
                if (!_adsService.IsRewardedAvailable())
                    return;

                _adsService.GetReward(OnRewardedVideoCompleted);
                return;
            }

            StartSelectedDayGame();
        }

        private void OnRewardedVideoCompleted(bool success)
        {
            if (success)
                StartSelectedDayGame();
        }

        private void StartSelectedDayGame()
        {
            _dailyChallengeService.StartSelectedDayGame();
            _uiService.HidePopup<DailyChallengePresenter>();
            _uiService.ShowPopup<GameplayPresenter>();
        }

        private void OnUnlockAllDaysClicked()
        {
            View.SetUnlockAllDaysButton(true, false);
            _iapService.Purchase(ProductIds.DailyChallengeUnlockAllDays, OnUnlockAllDaysPurchaseCompleted);
        }

        private void OnUnlockAllDaysPurchaseCompleted(bool success)
        {
            if (!success)
            {
                View.SetUnlockAllDaysButton(true, true);
                return;
            }

            _areAllDaysUnlocked = true;
            _dailyChallengeService.SetAllDaysUnlocked(true);
            RefreshView();
            _uiService.ShowPopup<ShopRewardPresenter, ShopRewardData>(new ShopRewardData
            {
                rewardType = RewardType.DailyChallenge,
                isOffer = true
            });
        }

        private void OnDebugCompleteDayClicked()
        {
            _dailyChallengeService.CompleteSelectedDay();
            _dailyChallengeService.SelectLatestPlayableUncompletedDay();
            RefreshView();
        }

        private void OnDebugResetAllDaysClicked()
        {
            _dailyChallengeService.ResetAllDays();
            _dailyChallengeService.SelectLatestPlayableUncompletedDay();
            RefreshView();
        }

        private void OnDebugCompleteAllDaysClicked()
        {
            _dailyChallengeService.CompleteAllActiveDays();
            _dailyChallengeService.SelectLatestPlayableUncompletedDay();
            RefreshView();
        }

        private void RefreshView()
        {
            var selectedDay = _dailyChallengeService.GetSelectedDay();

            View.SetMonthText(_dailyChallengeService.GetDisplayedMonthText());
            View.SetTodayText(_dailyChallengeService.GetSelectedDateText());
            View.SetWeekdayHeaderLabels(_dailyChallengeService.GetAbbreviatedWeekdayNames());
            View.SetNavigationButtons(
                _dailyChallengeService.CanNavigateToPreviousMonth(),
                _dailyChallengeService.CanNavigateToNextMonth());
            var targetDays = _dailyChallengeService.GetDisplayedMonthMilestoneTargetDays();
            var claimedMilestones = new bool[targetDays.Count];
            for (var index = 0; index < targetDays.Count; index++)
            {
                claimedMilestones[index] = _dailyChallengeService.IsDisplayedMonthMilestoneClaimed(targetDays[index]);
            }

            View.SetMilestones(
                _dailyChallengeService.GetCompletedCountInDisplayedMonth(),
                targetDays,
                claimedMilestones);
            View.SetPlayButton(selectedDay != null && selectedDay.Active && !selectedDay.Completed);
            View.SetPlayButtonVideoIcon(
                selectedDay != null
                && selectedDay.Active
                && !selectedDay.Completed
                && _dailyChallengeService.IsSelectedDayRewardedVideoRequired());
            var localizedPrice = _iapService.GetLocalizedPrice(ProductIds.DailyChallengeUnlockAllDays);
            var isPurchaseAvailable = !string.IsNullOrEmpty(localizedPrice);
            View.SetUnlockAllDaysPrice(isPurchaseAvailable ? localizedPrice : "--");
            View.SetUnlockAllDaysButton(!_areAllDaysUnlocked, isPurchaseAvailable);
            View.SetDays(_dailyChallengeService.GetCalendarGrid());
        }

        public void PlayCompletedDayRewardFlow()
        {
            var playedDate = _dailyChallengeService.GetPlayedDate();
            if (!playedDate.HasValue)
                return;

            _dailyChallengeService.SetDisplayedMonth(playedDate.Value.Year, playedDate.Value.Month);
            var completedCount = _dailyChallengeService.GetCompletedCountInDisplayedMonth();
            RefreshView();
            View.SetMilestones(
                completedCount - 1,
                _dailyChallengeService.GetDisplayedMonthMilestoneTargetDays(),
                GetDisplayedMilestoneClaimStates());
            View.PlayCompletedDayPulse(playedDate.Value.Day);
        }

        private void OnCompletedDayPulseCompleted()
        {
            var completedCount = _dailyChallengeService.GetCompletedCountInDisplayedMonth();
            View.AnimateMilestoneProgress(
                completedCount,
                _dailyChallengeService.GetDisplayedMonthMilestoneTargetDays(),
                QueueMilestoneRewards);
        }

        private IReadOnlyList<bool> GetDisplayedMilestoneClaimStates()
        {
            var targetDays = _dailyChallengeService.GetDisplayedMonthMilestoneTargetDays();
            var claimedMilestones = new bool[targetDays.Count];
            for (var index = 0; index < targetDays.Count; index++)
            {
                claimedMilestones[index] = _dailyChallengeService.IsDisplayedMonthMilestoneClaimed(targetDays[index]);
            }

            return claimedMilestones;
        }

        private void QueueMilestoneRewards()
        {
            _pendingMilestoneRewards.Clear();
            var completedCount = _dailyChallengeService.GetCompletedCountInDisplayedMonth();
            foreach (var targetDay in _dailyChallengeService.GetDisplayedMonthMilestoneTargetDays())
            {
                if (targetDay <= completedCount && !_dailyChallengeService.IsDisplayedMonthMilestoneClaimed(targetDay))
                    _pendingMilestoneRewards.Enqueue(targetDay);
            }

            ShowNextMilestoneReward();
        }

        private void ShowNextMilestoneReward()
        {
            if (_pendingMilestoneRewards.Count == 0)
                return;

            var targetDay = _pendingMilestoneRewards.Dequeue();
            View.PlayMilestoneCompletion(
                targetDay,
                _dailyChallengeService.GetDisplayedMonthMilestoneTargetDays(),
                () => ShowMilestoneReward(targetDay));
        }

        private void ShowMilestoneReward(int targetDay)
        {
            var rewardCoins = GetMilestoneRewardCoins(targetDay);
            _dailyChallengeService.ClaimDisplayedMonthMilestone(targetDay);

            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            collectibleModel.TotalGolds += rewardCoins;
            _savedDataService.SaveData(collectibleModel);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            _soundService.PlaySound(ClipName.DailyChallengeReward);

            _uiService.ShowPopup<ShopRewardPresenter, ShopRewardData>(new ShopRewardData
            {
                coinReward = rewardCoins,
                rewardType = RewardType.Coin,
                isOffer = true,
                closed = ShowNextMilestoneReward
            });
        }

        private int GetMilestoneRewardCoins(int targetDay)
        {
            var targetDays = _dailyChallengeService.GetDisplayedMonthMilestoneTargetDays();
            var remoteConfig = _savedDataService.GetModel<RemoteConfigModel>();
            if (targetDay == targetDays[0])
                return remoteConfig.dailyChallengeDay3CoinReward;
            if (targetDay == targetDays[1])
                return remoteConfig.dailyChallengeDay7CoinReward;
            if (targetDay == targetDays[2])
                return remoteConfig.dailyChallengeDay15CoinReward;

            return remoteConfig.dailyChallengeMonthEndCoinReward;
        }
    }
}