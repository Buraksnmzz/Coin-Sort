using SavedData;

namespace Booster
{
    public class BoosterModel : IModel
    {
        public int ShuffleAmount;
        public int HammerAmount;
        public int HandAmount;
        public bool ShuffleUnlockRewardClaimed;
        public bool HammerUnlockRewardClaimed;
        public bool HandUnlockRewardClaimed;
    }
}
