using System;
using System.Collections.Generic;
using Gameplay;

namespace DailyChallenge
{
    public enum DailyChallengeBoardSize
    {
        Small,
        Big,
        Huge
    }

    public enum DailyChallengeDifficulty
    {
        Normal,
        Hard
    }

    public enum DailyChallengeFailCondition
    {
        MoveLimit,
        Timer
    }

    [Serializable]
    public class DailyChallengePuzzleData
    {
        public int DayIndex { get; set; }
        public int Month { get; set; }
        public int Day { get; set; }
        public DailyChallengeBoardSize BoardSize { get; set; }
        public DailyChallengeDifficulty Difficulty { get; set; }
        public int GridWidth { get; set; }
        public int GridHeight { get; set; }
        public int SlotCount { get; set; }
        public int CoinTypeCount { get; set; }
        public int MaximumSameTierRun { get; set; }
        public List<DailyChallengeSlotData> BoardData { get; set; }
        public int HiddenCoinCount { get; set; }
        public int ReverseMoveCount { get; set; }
        public DailyChallengeFailCondition FailCondition { get; set; }
        public int ShortestSolutionLength { get; set; }
        public float WinRate { get; set; }
        public int TargetWinRatePercent { get; set; }
        public float Score { get; set; }
        public int MoveLimit { get; set; }
        public int Timer { get; set; }

        public BoardState CreateBoardState()
        {
            var slots = new List<SlotState>(BoardData.Count);

            foreach (var slotData in BoardData)
            {
                var coins = new List<CoinState>(slotData.CoinList.Count);
                for (var coinIndex = 0; coinIndex < slotData.CoinList.Count; coinIndex++)
                {
                    var coinData = slotData.CoinList[coinIndex];
                    var isHiddenGroupEnd = coinData.HiddenState &&
                                           (coinIndex == slotData.CoinList.Count - 1 ||
                                            !slotData.CoinList[coinIndex + 1].HiddenState ||
                                            slotData.CoinList[coinIndex + 1].ObstacleGroupId != coinData.ObstacleGroupId);
                    coins.Add(new CoinState(
                        coinData.Tier,
                        coinData.HiddenState ? CoinType.Hidden : CoinType.Standard,
                        isHiddenGroupEnd,
                        coinData.ObstacleGroupId));
                }

                slots.Add(new SlotState(0, 0, SlotType.Unlocked, coins));
            }

            return new BoardState(DayIndex, slots);
        }
    }

    [Serializable]
    public class DailyChallengeSlotData
    {
        public int SlotIndex { get; set; }
        public List<DailyChallengeCoinData> CoinList { get; set; }
        public int CoinCount { get; set; }
        public bool IsEmpty { get; set; }
    }

    [Serializable]
    public class DailyChallengeCoinData
    {
        public int Tier { get; set; }
        public int CoinCount { get; set; }
        public bool HiddenState { get; set; }
        public bool ObstacleState { get; set; }
        public int StackPosition { get; set; }
        public bool IsHiddenGroupCenter { get; set; }
        public int ObstacleGroupId { get; set; }
    }
}
