using System;
using General;
using SavedData;

namespace DailyReward
{
    public class DailyRewardService : IDailyRewardService
    {
        public const int DailyRewardResetIntervalSeconds = 43200;
        public const int OneHourRewardIntervalSeconds = 3600;

        private readonly ISavedDataService _savedDataService;
        private readonly DailyRewardModel _model;

        public int CompletedCardCount => _model.CompletedDailyRewardCardCount;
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
            var currentCycleStartUnixSeconds = GetCurrentCycleStartUnixSeconds();
            if (_model.DailyRewardCycleStartUnixSeconds == currentCycleStartUnixSeconds)
                return;

            _model.DailyRewardCycleStartUnixSeconds = currentCycleStartUnixSeconds;
            _model.CompletedDailyRewardCardCount = 0;
            _savedDataService.SaveData(_model);
        }

        public void CompleteCard(int cardIndex)
        {
            Refresh();

            if (cardIndex != _model.CompletedDailyRewardCardCount)
                throw new InvalidOperationException($"Daily reward card {cardIndex} cannot be completed before card {_model.CompletedDailyRewardCardCount}.");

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

        private static long GetCurrentCycleStartUnixSeconds()
        {
            var now = DateTime.Now;
            var cycleStart = new DateTime(now.Year, now.Month, now.Day, now.Hour < 12 ? 0 : 12, 0, 0, DateTimeKind.Local);
            return new DateTimeOffset(cycleStart).ToUnixTimeSeconds();
        }

        private static long GetCurrentUnixSeconds()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
