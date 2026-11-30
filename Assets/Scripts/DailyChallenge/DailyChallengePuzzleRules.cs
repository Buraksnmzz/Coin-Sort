using System;
using System.Collections.Generic;
using Gameplay;

namespace DailyChallenge
{
    public readonly struct DailyChallengeMove
    {
        public int SourceSlotIndex { get; }
        public int TargetSlotIndex { get; }
        public bool UsesHandBooster { get; }

        public DailyChallengeMove(int sourceSlotIndex, int targetSlotIndex, bool usesHandBooster = false)
        {
            SourceSlotIndex = sourceSlotIndex;
            TargetSlotIndex = targetSlotIndex;
            UsesHandBooster = usesHandBooster;
        }
    }

    public sealed class DailyChallengeSimulationState
    {
        public List<List<CoinState>> Slots { get; }

        public DailyChallengeSimulationState(List<List<CoinState>> slots)
        {
            Slots = slots;
        }

        public DailyChallengeSimulationState Clone()
        {
            var slots = new List<List<CoinState>>(Slots.Count);
            foreach (var slot in Slots)
            {
                slots.Add(new List<CoinState>(slot));
            }

            return new DailyChallengeSimulationState(slots);
        }
    }

    public static class DailyChallengePuzzleRules
    {
        public const int SlotCapacity = 10;

        public static DailyChallengeSimulationState CreateSimulationState(IReadOnlyList<DailyChallengeSlotData> slots)
        {
            var stateSlots = new List<List<CoinState>>(slots.Count);
            foreach (var slot in slots)
            {
                var coins = new List<CoinState>(slot.CoinList.Count);
                foreach (var coin in slot.CoinList)
                {
                    coins.Add(new CoinState(
                        coin.Tier,
                        coin.HiddenState ? CoinType.Hidden : CoinType.Standard,
                        coin.IsHiddenGroupCenter,
                        coin.ObstacleGroupId));
                }

                stateSlots.Add(coins);
            }

            var state = new DailyChallengeSimulationState(stateSlots);
            RevealExposedHiddenGroups(state);
            return state;
        }

        public static List<DailyChallengeMove> GetLegalMoves(
            DailyChallengeSimulationState state,
            bool includeHandBoosterMoves = false)
        {
            var moves = new List<DailyChallengeMove>();

            for (var sourceIndex = 0; sourceIndex < state.Slots.Count; sourceIndex++)
            {
                var source = state.Slots[sourceIndex];
                if (source.Count == 0 ||
                    IsCompletedSlot(source) ||
                    source[source.Count - 1].Type != CoinType.Standard)
                {
                    continue;
                }

                var sourceTier = source[source.Count - 1].Tier;
                for (var targetIndex = 0; targetIndex < state.Slots.Count; targetIndex++)
                {
                    if (sourceIndex == targetIndex ||
                        IsCompletedSlot(state.Slots[targetIndex]) ||
                        state.Slots[targetIndex].Count >= SlotCapacity)
                    {
                        continue;
                    }

                    var target = state.Slots[targetIndex];
                    if (target.Count == 0 || target[target.Count - 1].Tier == sourceTier)
                    {
                        moves.Add(new DailyChallengeMove(sourceIndex, targetIndex));
                    }
                    else if (includeHandBoosterMoves)
                    {
                        moves.Add(new DailyChallengeMove(sourceIndex, targetIndex, true));
                    }
                }
            }

            return moves;
        }

        public static bool ApplyMove(
            DailyChallengeSimulationState state,
            DailyChallengeMove move,
            int coinTypeCount)
        {
            var source = state.Slots[move.SourceSlotIndex];
            var target = state.Slots[move.TargetSlotIndex];
            var sourceTier = source[source.Count - 1].Tier;

            if (!move.UsesHandBooster &&
                target.Count > 0 &&
                target[target.Count - 1].Tier != sourceTier)
            {
                throw new InvalidOperationException("The Daily Challenge move is not legal.");
            }

            var topRunCount = GetTopRunCount(source);
            var transferCount = Math.Min(topRunCount, SlotCapacity - target.Count);
            var transferStartIndex = source.Count - transferCount;
            for (var index = 0; index < transferCount; index++)
            {
                target.Add(source[transferStartIndex + index]);
            }

            source.RemoveRange(transferStartIndex, transferCount);

            RevealExposedHiddenGroups(state);
            if (IsSolved(state, coinTypeCount))
            {
                return true;
            }

            return false;
        }

        public static bool IsSolved(DailyChallengeSimulationState state, int coinTypeCount)
        {
            if (coinTypeCount <= 0)
            {
                return false;
            }

            var solvedTierMask = 0;

            foreach (var slot in state.Slots)
            {
                if (slot.Count == 0)
                {
                    continue;
                }

                if (slot.Count != SlotCapacity)
                {
                    return false;
                }

                var tier = slot[0].Tier;
                var tierMask = 1 << tier;
                if (tier < 1 ||
                    tier > coinTypeCount ||
                    (solvedTierMask & tierMask) != 0)
                {
                    return false;
                }

                foreach (var coin in slot)
                {
                    if (coin.Tier != tier || coin.Type != CoinType.Standard)
                    {
                        return false;
                    }
                }

                solvedTierMask |= tierMask;
            }

            var expectedTierMask = (1 << (coinTypeCount + 1)) - 2;
            return solvedTierMask == expectedTierMask;
        }

        public static bool IsSolved(BoardState boardState, int coinTypeCount)
        {
            var slots = new List<List<CoinState>>(boardState.Slots.Count);
            foreach (var slot in boardState.Slots)
            {
                slots.Add(new List<CoinState>(slot.Coins));
            }

            return IsSolved(new DailyChallengeSimulationState(slots), coinTypeCount);
        }

        public static string CreateStateKey(DailyChallengeSimulationState state)
        {
            var slotKeys = new string[state.Slots.Count];
            for (var slotIndex = 0; slotIndex < state.Slots.Count; slotIndex++)
            {
                var slot = state.Slots[slotIndex];
                var coinKeys = new string[slot.Count];
                for (var coinIndex = 0; coinIndex < slot.Count; coinIndex++)
                {
                    var coin = slot[coinIndex];
                    coinKeys[coinIndex] = $"{coin.Tier}:{(int)coin.Type}:{coin.ObstacleGroupId}";
                }

                slotKeys[slotIndex] = string.Join(",", coinKeys);
            }

            return string.Join("|", slotKeys);
        }

        private static int GetTopRunCount(IReadOnlyList<CoinState> slot)
        {
            var topTier = slot[slot.Count - 1].Tier;
            var count = 0;
            for (var index = slot.Count - 1; index >= 0; index--)
            {
                var coin = slot[index];
                if (coin.Type != CoinType.Standard || coin.Tier != topTier)
                {
                    break;
                }

                count++;
            }

            return count;
        }

        public static bool IsCompletedSlot(IReadOnlyList<CoinState> slot)
        {
            if (slot.Count != SlotCapacity)
            {
                return false;
            }

            var tier = slot[0].Tier;
            foreach (var coin in slot)
            {
                if (coin.Type != CoinType.Standard || coin.Tier != tier)
                {
                    return false;
                }
            }

            return true;
        }

        private static void RevealExposedHiddenGroups(DailyChallengeSimulationState state)
        {
            var groupsToReveal = 0;
            foreach (var slot in state.Slots)
            {
                if (slot.Count > 0 && slot[slot.Count - 1].Type == CoinType.Hidden)
                {
                    groupsToReveal |= 1 << slot[slot.Count - 1].ObstacleGroupId;
                }
            }

            if (groupsToReveal == 0)
            {
                return;
            }

            foreach (var slot in state.Slots)
            {
                for (var coinIndex = 0; coinIndex < slot.Count; coinIndex++)
                {
                    var coin = slot[coinIndex];
                    if (coin.Type == CoinType.Hidden &&
                        (groupsToReveal & 1 << coin.ObstacleGroupId) != 0)
                    {
                        slot[coinIndex] = new CoinState(coin.Tier, CoinType.Standard);
                    }
                }
            }
        }
    }
}
