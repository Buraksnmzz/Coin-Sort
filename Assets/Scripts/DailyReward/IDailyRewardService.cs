using General;

namespace DailyReward
{
    public interface IDailyRewardService : IService
    {
        int CompletedCardCount { get; }
        bool IsOneHourRewardAvailable { get; }
        long OneHourRewardRemainingSeconds { get; }
        void Refresh();
        void CompleteCard(int cardIndex);
        void CollectOneHourReward();
    }
}
