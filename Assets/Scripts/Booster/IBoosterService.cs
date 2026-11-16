using General;

namespace Booster
{
    public interface IBoosterService : IService
    {
        int GetAmount(BoosterType boosterType);
        void AddAmount(BoosterType boosterType, int amount);
        bool TryUse(BoosterType boosterType);
        bool IsUnlockRewardClaimed(BoosterType boosterType);
        bool TryClaimUnlockReward(BoosterType boosterType, int rewardAmount);
    }
}
