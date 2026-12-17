using General;
using SavedData;

namespace Booster
{
    public class BoosterService : IBoosterService
    {
        private readonly ISavedDataService _savedDataService;
        private readonly BoosterModel _boosterModel;

        public BoosterService()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _boosterModel = _savedDataService.GetModel<BoosterModel>();
        }

        public int GetAmount(BoosterType boosterType)
        {
            return boosterType switch
            {
                BoosterType.Shuffle => _boosterModel.ShuffleAmount,
                BoosterType.Hammer => _boosterModel.HammerAmount,
                BoosterType.Hand => _boosterModel.HandAmount,
                BoosterType.Swap => _boosterModel.SwapAmount,
                _ => 0
            };
        }

        public void AddAmount(BoosterType boosterType, int amount)
        {
            switch (boosterType)
            {
                case BoosterType.Shuffle:
                    _boosterModel.ShuffleAmount += amount;
                    break;
                case BoosterType.Hammer:
                    _boosterModel.HammerAmount += amount;
                    break;
                case BoosterType.Hand:
                    _boosterModel.HandAmount += amount;
                    break;
                case BoosterType.Swap:
                    _boosterModel.SwapAmount += amount;
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(boosterType), boosterType, null);
            }

            _savedDataService.SaveData(_boosterModel);
        }

        public bool TryUse(BoosterType boosterType)
        {
            var amount = GetAmount(boosterType);

            if (amount <= 0)
            {
                return false;
            }

            switch (boosterType)
            {
                case BoosterType.Shuffle:
                    _boosterModel.ShuffleAmount--;
                    break;
                case BoosterType.Hammer:
                    _boosterModel.HammerAmount--;
                    break;
                case BoosterType.Hand:
                    _boosterModel.HandAmount--;
                    break;
                case BoosterType.Swap:
                    _boosterModel.SwapAmount--;
                    break;
            }

            _savedDataService.SaveData(_boosterModel);
            return true;
        }

        public bool IsUnlockRewardClaimed(BoosterType boosterType)
        {
            return boosterType switch
            {
                BoosterType.Shuffle => _boosterModel.ShuffleUnlockRewardClaimed,
                BoosterType.Hammer => _boosterModel.HammerUnlockRewardClaimed,
                BoosterType.Hand => _boosterModel.HandUnlockRewardClaimed,
                _ => false
            };
        }

        public bool TryClaimUnlockReward(BoosterType boosterType, int rewardAmount)
        {
            if (IsUnlockRewardClaimed(boosterType))
            {
                return false;
            }

            switch (boosterType)
            {
                case BoosterType.Shuffle:
                    _boosterModel.ShuffleAmount += rewardAmount;
                    _boosterModel.ShuffleUnlockRewardClaimed = true;
                    break;
                case BoosterType.Hammer:
                    _boosterModel.HammerAmount += rewardAmount;
                    _boosterModel.HammerUnlockRewardClaimed = true;
                    break;
                case BoosterType.Hand:
                    _boosterModel.HandAmount += rewardAmount;
                    _boosterModel.HandUnlockRewardClaimed = true;
                    break;
            }

            _savedDataService.SaveData(_boosterModel);
            return true;
        }
    }
}
