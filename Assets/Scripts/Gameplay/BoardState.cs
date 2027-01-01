using System.Collections.Generic;

namespace Gameplay
{
    public class BoardState
    {
        public int BoardIndex { get; }
        public IReadOnlyList<SlotState> Slots { get; }

        public BoardState(int boardIndex, IReadOnlyList<SlotState> slots)
        {
            BoardIndex = boardIndex;
            Slots = slots;
        }
    }

    public class SlotState
    {
        public SlotType Type { get; }
        public IReadOnlyList<CoinState> Coins { get; }
        public int UnlockCoinCost { get; }
        public int AutomaticUnlockLevel { get; }
        public float RentalRemainingSeconds { get; }

        public SlotState(int unlockCoinCost, int automaticUnlockLevel, SlotType type, IReadOnlyList<CoinState> coins,
            float rentalRemainingSeconds = 0f)
        {
            UnlockCoinCost = unlockCoinCost;
            AutomaticUnlockLevel = automaticUnlockLevel;
            Type = type;
            Coins = coins;
            RentalRemainingSeconds = rentalRemainingSeconds;
        }
    }

    public class CoinState
    {
        public int Tier { get; }
        public CoinType Type { get; }
        public bool IsHiddenGroupCenter { get; }
        public int ObstacleGroupId { get; }
        public int IcedCountdown { get; }

        public CoinState(int tier, CoinType type, bool isHiddenGroupCenter = false, int obstacleGroupId = 0, int icedCountdown = 0)
        {
            Tier = tier;
            Type = type;
            IsHiddenGroupCenter = isHiddenGroupCenter;
            ObstacleGroupId = obstacleGroupId;
            IcedCountdown = icedCountdown;
        }
    }
}
