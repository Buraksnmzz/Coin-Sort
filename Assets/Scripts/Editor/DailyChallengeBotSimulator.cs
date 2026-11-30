using System;
using System.Collections.Generic;
using DailyChallenge;
using Gameplay;

namespace Editor
{
    internal sealed class DailyChallengeBotSimulator
    {
        private const int MaximumSlotCount = 15;
        private const int MaximumMoveCount = MaximumSlotCount * (MaximumSlotCount - 1);
        private const int TierMask = 0xFF;
        private const int CoinTypeShift = 8;
        private const int CoinTypeMask = 0xF;
        private const int ObstacleGroupShift = 12;

        private readonly int _slotCount;
        private readonly int _coinTypeCount;
        private readonly int[] _initialCoins;
        private readonly byte[] _initialCoinCounts;
        private readonly int[] _coins;
        private readonly byte[] _coinCounts;
        private readonly DailyChallengeMove[] _legalMoves = new DailyChallengeMove[MaximumMoveCount];
        private readonly double[] _moveWeights = new double[MaximumMoveCount];
        private readonly int[] _revealedPositions =
            new int[MaximumSlotCount * DailyChallengePuzzleRules.SlotCapacity];
        private readonly int[] _revealedCoins =
            new int[MaximumSlotCount * DailyChallengePuzzleRules.SlotCapacity];
        private readonly HashSet<ulong> _visitedStates = new HashSet<ulong>(256);
        private ulong _stateHash;
        private int _revealedCoinCount;

        public DailyChallengeBotSimulator(
            DailyChallengeSimulationState initialState,
            int coinTypeCount)
        {
            _slotCount = initialState.Slots.Count;
            _coinTypeCount = coinTypeCount;
            _initialCoins = new int[_slotCount * DailyChallengePuzzleRules.SlotCapacity];
            _initialCoinCounts = new byte[_slotCount];
            _coins = new int[_initialCoins.Length];
            _coinCounts = new byte[_slotCount];

            for (var slotIndex = 0; slotIndex < _slotCount; slotIndex++)
            {
                var slot = initialState.Slots[slotIndex];
                _initialCoinCounts[slotIndex] = (byte)slot.Count;
                var slotOffset = GetSlotOffset(slotIndex);
                for (var coinIndex = 0; coinIndex < slot.Count; coinIndex++)
                {
                    _initialCoins[slotOffset + coinIndex] = PackCoin(slot[coinIndex]);
                }
            }

            Reset();
            RevealExposedHiddenGroups();
            Array.Copy(_coins, _initialCoins, _coins.Length);
            Array.Copy(_coinCounts, _initialCoinCounts, _coinCounts.Length);
        }

        public int Run(int seed, int maximumMoveCount, out bool successful)
        {
            Reset();
            var random = new System.Random(seed);
            _visitedStates.Clear();
            _visitedStates.Add(_stateHash);

            for (var moveCount = 0; moveCount < maximumMoveCount; moveCount++)
            {
                var legalMoveCount = CollectLegalMoves();
                if (legalMoveCount == 0)
                {
                    successful = false;
                    return moveCount;
                }

                var selectedMove = SelectMove(legalMoveCount, random);
                var solved = ApplyMove(selectedMove);
                if (solved)
                {
                    successful = true;
                    return moveCount + 1;
                }

                _visitedStates.Add(_stateHash);
            }

            successful = false;
            return maximumMoveCount;
        }

        private void Reset()
        {
            Array.Copy(_initialCoins, _coins, _initialCoins.Length);
            Array.Copy(_initialCoinCounts, _coinCounts, _initialCoinCounts.Length);
            _stateHash = CalculateStateHash();
        }

        private int CollectLegalMoves()
        {
            var moveCount = 0;
            for (var sourceIndex = 0; sourceIndex < _slotCount; sourceIndex++)
            {
                var sourceCoinCount = _coinCounts[sourceIndex];
                if (sourceCoinCount == 0 || IsCompletedSlot(sourceIndex))
                {
                    continue;
                }

                var sourceTopCoin = GetCoin(sourceIndex, sourceCoinCount - 1);
                if (GetCoinType(sourceTopCoin) != CoinType.Standard)
                {
                    continue;
                }

                var sourceTier = GetTier(sourceTopCoin);
                for (var targetIndex = 0; targetIndex < _slotCount; targetIndex++)
                {
                    var targetCoinCount = _coinCounts[targetIndex];
                    if (sourceIndex == targetIndex ||
                        targetCoinCount >= DailyChallengePuzzleRules.SlotCapacity ||
                        IsCompletedSlot(targetIndex))
                    {
                        continue;
                    }

                    if (targetCoinCount == 0 ||
                        GetTier(GetCoin(targetIndex, targetCoinCount - 1)) == sourceTier)
                    {
                        _legalMoves[moveCount] = new DailyChallengeMove(sourceIndex, targetIndex);
                        moveCount++;
                    }
                }
            }

            return moveCount;
        }

        private DailyChallengeMove SelectMove(int legalMoveCount, System.Random random)
        {
            var totalWeight = 0d;
            for (var moveIndex = 0; moveIndex < legalMoveCount; moveIndex++)
            {
                var move = _legalMoves[moveIndex];
                var sourceCoinCount = _coinCounts[move.SourceSlotIndex];
                var targetCoinCount = _coinCounts[move.TargetSlotIndex];
                var sourceTopRunCount = GetTopRunCount(move.SourceSlotIndex);
                var undoState = CaptureUndoState(move);
                var solved = ApplyMove(move);
                var weight = 1d;

                if (solved)
                {
                    weight = 1000000d;
                }
                else
                {
                    if (targetCoinCount > 0)
                    {
                        weight *= 8d;
                    }

                    if (sourceCoinCount == sourceTopRunCount)
                    {
                        weight *= 3d;
                    }

                    if (targetCoinCount == 0 && sourceCoinCount == sourceTopRunCount)
                    {
                        weight *= 0.1d;
                    }

                    if (_visitedStates.Contains(_stateHash))
                    {
                        weight *= 0.02d;
                    }
                }

                UndoMove(undoState);
                _moveWeights[moveIndex] = weight;
                totalWeight += weight;
            }

            var selection = random.NextDouble() * totalWeight;
            for (var moveIndex = 0; moveIndex < legalMoveCount; moveIndex++)
            {
                selection -= _moveWeights[moveIndex];
                if (selection <= 0d)
                {
                    return _legalMoves[moveIndex];
                }
            }

            return _legalMoves[legalMoveCount - 1];
        }

        private MoveUndoState CaptureUndoState(DailyChallengeMove move)
        {
            return new MoveUndoState(
                move.SourceSlotIndex,
                move.TargetSlotIndex,
                _coinCounts[move.SourceSlotIndex],
                _coinCounts[move.TargetSlotIndex],
                _stateHash);
        }

        private bool ApplyMove(DailyChallengeMove move)
        {
            var sourceCoinCount = _coinCounts[move.SourceSlotIndex];
            var targetCoinCount = _coinCounts[move.TargetSlotIndex];
            var topRunCount = GetTopRunCount(move.SourceSlotIndex);
            var transferCount = Math.Min(
                topRunCount,
                DailyChallengePuzzleRules.SlotCapacity - targetCoinCount);
            var sourceOffset = GetSlotOffset(move.SourceSlotIndex);
            var targetOffset = GetSlotOffset(move.TargetSlotIndex);
            var transferStartIndex = sourceCoinCount - transferCount;

            for (var index = 0; index < transferCount; index++)
            {
                var sourcePosition = sourceOffset + transferStartIndex + index;
                var targetPosition = targetOffset + targetCoinCount + index;
                SetCoin(targetPosition, _coins[sourcePosition]);
                SetCoin(sourcePosition, 0);
            }

            _coinCounts[move.SourceSlotIndex] = (byte)(sourceCoinCount - transferCount);
            _coinCounts[move.TargetSlotIndex] = (byte)(targetCoinCount + transferCount);
            RevealExposedHiddenGroups();
            return IsSolved();
        }

        private void UndoMove(MoveUndoState undoState)
        {
            for (var index = _revealedCoinCount - 1; index >= 0; index--)
            {
                _coins[_revealedPositions[index]] = _revealedCoins[index];
            }

            var sourceOffset = GetSlotOffset(undoState.SourceSlotIndex);
            var targetOffset = GetSlotOffset(undoState.TargetSlotIndex);
            var transferCount = _coinCounts[undoState.TargetSlotIndex] -
                                undoState.TargetCoinCount;
            for (var index = 0; index < transferCount; index++)
            {
                var sourcePosition = sourceOffset + undoState.SourceCoinCount - transferCount + index;
                var targetPosition = targetOffset + undoState.TargetCoinCount + index;
                _coins[sourcePosition] = _coins[targetPosition];
                _coins[targetPosition] = 0;
            }

            _coinCounts[undoState.SourceSlotIndex] = undoState.SourceCoinCount;
            _coinCounts[undoState.TargetSlotIndex] = undoState.TargetCoinCount;
            _stateHash = undoState.StateHash;
            _revealedCoinCount = 0;
        }

        private void RevealExposedHiddenGroups()
        {
            _revealedCoinCount = 0;
            var exposedGroupMask = 0;
            for (var slotIndex = 0; slotIndex < _slotCount; slotIndex++)
            {
                var coinCount = _coinCounts[slotIndex];
                if (coinCount == 0)
                {
                    continue;
                }

                var topCoin = GetCoin(slotIndex, coinCount - 1);
                if (GetCoinType(topCoin) == CoinType.Hidden)
                {
                    exposedGroupMask |= 1 << GetObstacleGroupId(topCoin);
                }
            }

            if (exposedGroupMask == 0)
            {
                return;
            }

            for (var slotIndex = 0; slotIndex < _slotCount; slotIndex++)
            {
                var slotOffset = GetSlotOffset(slotIndex);
                for (var coinIndex = 0; coinIndex < _coinCounts[slotIndex]; coinIndex++)
                {
                    var position = slotOffset + coinIndex;
                    var coin = _coins[position];
                    if (GetCoinType(coin) != CoinType.Hidden ||
                        (exposedGroupMask & 1 << GetObstacleGroupId(coin)) == 0)
                    {
                        continue;
                    }

                    _revealedPositions[_revealedCoinCount] = position;
                    _revealedCoins[_revealedCoinCount] = coin;
                    _revealedCoinCount++;
                    SetCoin(position, GetTier(coin));
                }
            }
        }

        private bool IsSolved()
        {
            var solvedTierMask = 0;
            for (var slotIndex = 0; slotIndex < _slotCount; slotIndex++)
            {
                if (_coinCounts[slotIndex] == 0)
                {
                    continue;
                }

                if (!IsCompletedSlot(slotIndex))
                {
                    return false;
                }

                var tier = GetTier(GetCoin(slotIndex, 0));
                var tierMask = 1 << tier;
                if (tier < 1 ||
                    tier > _coinTypeCount ||
                    (solvedTierMask & tierMask) != 0)
                {
                    return false;
                }

                solvedTierMask |= tierMask;
            }

            var expectedTierMask = (1 << (_coinTypeCount + 1)) - 2;
            return solvedTierMask == expectedTierMask;
        }

        private bool IsCompletedSlot(int slotIndex)
        {
            if (_coinCounts[slotIndex] != DailyChallengePuzzleRules.SlotCapacity)
            {
                return false;
            }

            var tier = GetTier(GetCoin(slotIndex, 0));
            for (var coinIndex = 0;
                 coinIndex < DailyChallengePuzzleRules.SlotCapacity;
                 coinIndex++)
            {
                var coin = GetCoin(slotIndex, coinIndex);
                if (GetCoinType(coin) != CoinType.Standard || GetTier(coin) != tier)
                {
                    return false;
                }
            }

            return true;
        }

        private int GetTopRunCount(int slotIndex)
        {
            var coinCount = _coinCounts[slotIndex];
            var topTier = GetTier(GetCoin(slotIndex, coinCount - 1));
            var runCount = 0;
            for (var coinIndex = coinCount - 1; coinIndex >= 0; coinIndex--)
            {
                var coin = GetCoin(slotIndex, coinIndex);
                if (GetCoinType(coin) != CoinType.Standard || GetTier(coin) != topTier)
                {
                    break;
                }

                runCount++;
            }

            return runCount;
        }

        private int GetCoin(int slotIndex, int coinIndex)
        {
            return _coins[GetSlotOffset(slotIndex) + coinIndex];
        }

        private void SetCoin(int position, int coin)
        {
            var previousCoin = _coins[position];
            if (previousCoin != 0)
            {
                _stateHash ^= GetCoinHash(position, previousCoin);
            }

            _coins[position] = coin;
            if (coin != 0)
            {
                _stateHash ^= GetCoinHash(position, coin);
            }
        }

        private ulong CalculateStateHash()
        {
            var hash = 0UL;
            for (var position = 0; position < _coins.Length; position++)
            {
                if (_coins[position] != 0)
                {
                    hash ^= GetCoinHash(position, _coins[position]);
                }
            }

            return hash;
        }

        private static ulong GetCoinHash(int position, int coin)
        {
            var value = (ulong)(position + 1) * 0x9E3779B185EBCA87UL ^ (uint)coin;
            value ^= value >> 30;
            value *= 0xBF58476D1CE4E5B9UL;
            value ^= value >> 27;
            value *= 0x94D049BB133111EBUL;
            return value ^ value >> 31;
        }

        private static int GetSlotOffset(int slotIndex)
        {
            return slotIndex * DailyChallengePuzzleRules.SlotCapacity;
        }

        private static int PackCoin(CoinState coin)
        {
            return coin.Tier |
                   (int)coin.Type << CoinTypeShift |
                   coin.ObstacleGroupId << ObstacleGroupShift;
        }

        private static int GetTier(int coin)
        {
            return coin & TierMask;
        }

        private static CoinType GetCoinType(int coin)
        {
            return (CoinType)(coin >> CoinTypeShift & CoinTypeMask);
        }

        private static int GetObstacleGroupId(int coin)
        {
            return coin >> ObstacleGroupShift;
        }

        private readonly struct MoveUndoState
        {
            public int SourceSlotIndex { get; }
            public int TargetSlotIndex { get; }
            public byte SourceCoinCount { get; }
            public byte TargetCoinCount { get; }
            public ulong StateHash { get; }

            public MoveUndoState(
                int sourceSlotIndex,
                int targetSlotIndex,
                byte sourceCoinCount,
                byte targetCoinCount,
                ulong stateHash)
            {
                SourceSlotIndex = sourceSlotIndex;
                TargetSlotIndex = targetSlotIndex;
                SourceCoinCount = sourceCoinCount;
                TargetCoinCount = targetCoinCount;
                StateHash = stateHash;
            }
        }
    }
}
