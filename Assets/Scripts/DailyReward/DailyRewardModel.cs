using System;
using SavedData;

namespace DailyReward
{
    [Serializable]
    public class DailyRewardModel : IModel
    {
        public long DailyRewardCycleStartUnixSeconds;
        public int CompletedDailyRewardCardCount;
        public long LastOneHourRewardCollectionUnixSeconds;
    }
}
