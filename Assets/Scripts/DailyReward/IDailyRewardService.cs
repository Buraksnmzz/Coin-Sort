using General;

namespace DailyReward
{
    public interface IDailyRewardService : IService
    {
        int CompletedCardCount { get; }
        bool HasCollectibleCard { get; }
        bool IsRefreshTimerActive { get; }
        long RefreshRemainingSeconds { get; }
        bool IsOneHourRewardAvailable { get; }
        long OneHourRewardRemainingSeconds { get; }
        void Refresh();
        void CompleteCard(int cardIndex);
        void CollectOneHourReward();
    }
}
