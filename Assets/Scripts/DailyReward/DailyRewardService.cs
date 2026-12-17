using System;
using General;
using SavedData;

namespace DailyReward
{
    public class DailyRewardService : IDailyRewardService
    {
        private const int DailyRewardCardCount = 4;

        public const int DailyRewardResetIntervalSeconds = 43200;
        public const int OneHourRewardIntervalSeconds = 3600;

        private readonly ISavedDataService _savedDataService;
        private readonly DailyRewardModel _model;

        public int CompletedCardCount => _model.CompletedDailyRewardCardCount;
        public bool HasCollectibleCard => CompletedCardCount < DailyRewardCardCount;
        public bool IsRefreshTimerActive => _model.DailyRewardCycleStartUnixSeconds > 0;
        public long RefreshRemainingSeconds => Math.Max(
            0,
            DailyRewardResetIntervalSeconds - (GetCurrentUnixSeconds() - _model.DailyRewardCycleStartUnixSeconds));
        public bool IsOneHourRewardAvailable => GetCurrentUnixSeconds() - _model.LastOneHourRewardCollectionUnixSeconds >= OneHourRewardIntervalSeconds;
        public long OneHourRewardRemainingSeconds => Math.Max(0, OneHourRewardIntervalSeconds - (GetCurrentUnixSeconds() - _model.LastOneHourRewardCollectionUnixSeconds));

        public DailyRewardService()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _model = _savedDataService.LoadData<DailyRewardModel>();
            Refresh();
        }

        public void Refresh()
        {
            if (_model.CompletedDailyRewardCardCount == 0)
            {
                if (_model.DailyRewardCycleStartUnixSeconds == 0)
                    return;

                _model.DailyRewardCycleStartUnixSeconds = 0;
                _savedDataService.SaveData(_model);
                return;
            }

            if (RefreshRemainingSeconds > 0)
                return;

            _model.DailyRewardCycleStartUnixSeconds = 0;
            _model.CompletedDailyRewardCardCount = 0;
            _savedDataService.SaveData(_model);
        }

        public void CompleteCard(int cardIndex)
        {
            Refresh();

            if (cardIndex != _model.CompletedDailyRewardCardCount)
                throw new InvalidOperationException($"Daily reward card {cardIndex} cannot be completed before card {_model.CompletedDailyRewardCardCount}.");

            if (cardIndex == 0)
                _model.DailyRewardCycleStartUnixSeconds = GetCurrentUnixSeconds();

            _model.CompletedDailyRewardCardCount++;
            _savedDataService.SaveData(_model);
        }

        public void CollectOneHourReward()
        {
            if (!IsOneHourRewardAvailable)
                throw new InvalidOperationException("One-hour reward is not available yet.");

            _model.LastOneHourRewardCollectionUnixSeconds = GetCurrentUnixSeconds();
            _savedDataService.SaveData(_model);
        }

        private static long GetCurrentUnixSeconds()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
