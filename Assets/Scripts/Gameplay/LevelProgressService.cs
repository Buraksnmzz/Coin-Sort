using General;
using SavedData;
using System.Collections.Generic;
using DailyChallenge;
using UnityEngine;

namespace Gameplay
{
    public class LevelProgressService : ILevelProgressService
    {
        private const float LevelCompletionThreshold = 95f;
        private const int FirstBoardChangeLevel = 28;
        private const int BoardChangeLevelInterval = 24;
        private const int LevelLoopStart = 77;
        private const int LevelLoopEnd = 221;
        private const int LevelLoopLength = 144;
        private const int FirstLevelSmallTierProgressDivisor = 50;
        private const int SubsequentLevelSmallTierProgressDivisor = 200;
        private const int ThreePhaseStartingTier = 7;
        private const int NewTierRequiredPhase = 2;

        private readonly ISavedDataService _savedDataService;
        private readonly LevelProgressModel _model;

        public int CurrentLevel => _model.CurrentLevel;
        public int CurrentBoardLevel => GetBoardLevel(_model.CurrentLevel);
        public float Progress => _model.ProgressPercentage / 100f;
        
        private readonly IDailyChallengeService _dailyChallengeService;

        public LevelProgressService()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _dailyChallengeService = ServiceLocator.GetService<IDailyChallengeService>();
            _model = _savedDataService.GetModel<LevelProgressModel>();
        }

        public int GetBoardIndex()
        {
            return CurrentBoardLevel < FirstBoardChangeLevel
                ? 1
                : 2 + (CurrentBoardLevel - FirstBoardChangeLevel) / BoardChangeLevelInterval;
        }

        public void SetDebugBoard(int boardIndex)
        {
            _model.CurrentLevel = GetFirstLevelForBoard(boardIndex);
            _model.ProgressPercentage = 0f;
            _model.HighestCreatedTier = 0;
            _model.PhaseIndex = 0;
            _model.BoardSnapshot = null;
            _model.LevelStartBoardSnapshot = null;
        }

        public bool InitializeBoard(int boardIndex, int highestTier)
        {
            if (_model.CurrentBoardIndex == boardIndex)
            {
                return false;
            }

            _model.CurrentBoardIndex = boardIndex;
            _model.HighestCreatedTier = highestTier;
            _model.PhaseIndex = 0;
            _model.BoardSnapshot = null;
            _model.LevelStartBoardSnapshot = null;
            return true;
        }

        public BoardState RestoreBoardState(BoardState generatedBoardState)
        {
            return RestoreSnapshot(_model.BoardSnapshot, generatedBoardState);
        }

        public BoardState RestoreLevelStartBoardState(BoardState generatedBoardState)
        {
            if (_model.LevelStartSnapshotLevel != _model.CurrentLevel ||
                _model.LevelStartBoardSnapshot == null ||
                _model.LevelStartBoardSnapshot.BoardIndex != generatedBoardState.BoardIndex)
            {
                var initialState = _model.BoardSnapshot == null ? RestoreBoardState(generatedBoardState) : generatedBoardState;
                SaveLevelStartBoardState(initialState);
                return initialState;
            }

            return RestoreSnapshot(_model.LevelStartBoardSnapshot, generatedBoardState);
        }

        public void SaveLevelStartBoardState(BoardState boardState)
        {
            _model.LevelStartSnapshotLevel = _model.CurrentLevel;
            _model.LevelStartBoardSnapshot = CreateSnapshot(boardState);
            Save();
        }

        private static BoardState RestoreSnapshot(BoardSnapshot snapshot, BoardState generatedBoardState)
        {
            if (snapshot == null || snapshot.BoardIndex != generatedBoardState.BoardIndex)
                return generatedBoardState;

            if (snapshot.Slots.Count != generatedBoardState.Slots.Count)
            {
                throw new System.InvalidOperationException("Saved board slot count does not match the generated board.");
            }

            var slots = new List<SlotState>(generatedBoardState.Slots.Count);

            for (var slotIndex = 0; slotIndex < generatedBoardState.Slots.Count; slotIndex++)
            {
                var generatedSlotState = generatedBoardState.Slots[slotIndex];
                var savedSlot = snapshot.Slots[slotIndex];
                var coins = new List<CoinState>(savedSlot.Coins.Count);

                foreach (var savedCoin in savedSlot.Coins)
                {
                    coins.Add(new CoinState(savedCoin.Tier, savedCoin.Type, savedCoin.IsHiddenGroupCenter, savedCoin.ObstacleGroupId, savedCoin.IcedCountdown));
                }

                var type = savedSlot.HasSavedState ? savedSlot.Type : generatedSlotState.Type;
                if (type == SlotType.Rentable && coins.Count > 0)
                {
                    type = SlotType.Rented;
                }

                slots.Add(new SlotState(
                    savedSlot.HasSavedState ? savedSlot.UnlockCoinCost : generatedSlotState.UnlockCoinCost,
                    generatedSlotState.AutomaticUnlockLevel,
                    type,
                    coins,
                    savedSlot.RentalRemainingSeconds));
            }

            return new BoardState(generatedBoardState.BoardIndex, slots);
        }

        public void SaveBoardState(BoardState boardState)
        {
            _model.BoardSnapshot = CreateSnapshot(boardState);
        }

        public void UpdateRentalRemainingSeconds(int slotIndex, float remainingSeconds)
        {
            _model.BoardSnapshot.Slots[slotIndex].RentalRemainingSeconds = remainingSeconds;
        }

        private static BoardSnapshot CreateSnapshot(BoardState boardState)
        {
            var snapshot = new BoardSnapshot
            {
                BoardIndex = boardState.BoardIndex
            };

            foreach (var slotState in boardState.Slots)
            {
                var slotSnapshot = new SlotSnapshot
                {
                    HasSavedState = true,
                    Type = slotState.Type,
                    RentalRemainingSeconds = slotState.RentalRemainingSeconds,
                    UnlockCoinCost = slotState.UnlockCoinCost
                };

                foreach (var coinState in slotState.Coins)
                {
                    slotSnapshot.Coins.Add(new CoinSnapshot
                    {
                        Tier = coinState.Tier,
                        Type = coinState.Type,
                        IsHiddenGroupCenter = coinState.IsHiddenGroupCenter,
                        ObstacleGroupId = coinState.ObstacleGroupId,
                        IcedCountdown = coinState.IcedCountdown
                    });
                }

                snapshot.Slots.Add(slotSnapshot);
            }
            return snapshot;
        }

        public void ResetLevelProgress()
        {
            _model.ProgressPercentage = 0f;
        }

        public bool RegisterCoinCreated(int tier)
        {
            if (tier < 4)
            {
                _model.ProgressPercentage += (100f - _model.ProgressPercentage) / GetSmallTierProgressDivisor();

                return TryCompleteProgressPhase();
            }

            if (_model.CurrentLevel == 1 && tier == 4 && tier > _model.HighestCreatedTier)
            {
                _model.HighestCreatedTier = tier;
                _model.PhaseIndex = 0;
                _model.ProgressPercentage += 100f / GetPhaseCount(tier, _model.PhaseIndex);
                return false;
            }

            if (tier > _model.HighestCreatedTier)
            {
                _model.HighestCreatedTier = tier;
                _model.PhaseIndex = 0;
                CompleteLevel(false);
                return true;
            }

            if (tier == _model.HighestCreatedTier)
            {
                _model.ProgressPercentage += 100f / GetPhaseCount(tier, _model.PhaseIndex);
            }
            else
            {
                _model.ProgressPercentage += (100f - _model.ProgressPercentage) / GetSmallTierProgressDivisor();
            }

            return TryCompleteProgressPhase();
        }

        public void RegisterHighestTierCoinsDestroyed(int tier, int count)
        {
            if (tier != _model.HighestCreatedTier)
            {
                return;
            }

            var progressPerCoin = 100f / GetPhaseCount(tier, _model.PhaseIndex);
            _model.ProgressPercentage = Mathf.Max(0f, _model.ProgressPercentage - progressPerCoin * count);
        }

        public void Flush()
        {
            Save();
        }

        private bool TryCompleteProgressPhase()
        {
            if (_model.HighestCreatedTier >= ThreePhaseStartingTier && _model.PhaseIndex >= NewTierRequiredPhase)
            {
                _model.ProgressPercentage = Mathf.Min(_model.ProgressPercentage, LevelCompletionThreshold);
                return false;
            }

            if (_model.ProgressPercentage < LevelCompletionThreshold)
            {
                return false;
            }

            CompleteLevel(true);
            return true;
        }

        private void CompleteLevel(bool advancePhase)
        {
            YoogoLabManager.LevelEnd(_model.CurrentLevel);
            TrackLevelEnd();
            _model.CurrentLevel++;
            _model.ProgressPercentage = 0f;

            if (advancePhase)
            {
                _model.PhaseIndex++;
            }
        }
        
        public void TrackLevelStart()
        {
            TrackLevelEvent(StringConstants.FirebaseEventLevelStart);
        }
        
        public void TrackLevelEnd()
        {
            TrackLevelEvent(StringConstants.FirebaseEventLevelEnd);
        }

        private void TrackLevelEvent(string eventName)
        {
            var levelIndex = _dailyChallengeService.HasActiveDailyChallengeGame
                ? _dailyChallengeService.GetPlayedLevelId()
                : _model.CurrentLevel;

            var mode = _dailyChallengeService.HasActiveDailyChallengeGame
                ? StringConstants.FirebaseModeDaily
                : StringConstants.FirebaseModeNormal;

            YoogoLabManager.LogFirebaseEvent(
                eventName,
                StringConstants.FirebaseParamLevelId, GetLevelId(levelIndex),
                StringConstants.FirebaseParamMode, mode);
            Debug.Log(eventName + " " + GetLevelId(levelIndex) + " " + mode);
        }
        
        private static string GetLevelId(int levelIndex)
        {
            return $"{StringConstants.FirebaseLevelIdPrefix}{levelIndex:D5}";
        }

        private static int GetPhaseCount(int tier, int phaseIndex)
        {
            if (tier <= 5)
            {
                return 15;
            }

            if (tier == 6)
            {
                return phaseIndex % 2 == 0 ? 7 : 6;
            }

            if (phaseIndex % 3 == 0)
                return 4;
            
            if(phaseIndex % 3 == 1)
                return 2;
            
            return 6;
            //return phaseIndex % 3 == 2 ? 5 : 4;
        }

        private int GetSmallTierProgressDivisor()
        {
            return _model.CurrentLevel == 1
                ? FirstLevelSmallTierProgressDivisor
                : SubsequentLevelSmallTierProgressDivisor;
        }

        private static int GetBoardLevel(int level)
        {
            return level < LevelLoopEnd
                ? level
                : LevelLoopStart + (level - LevelLoopStart) % LevelLoopLength;
        }

        private static int GetFirstLevelForBoard(int boardIndex)
        {
            return boardIndex == 1
                ? 1
                : FirstBoardChangeLevel + (boardIndex - 2) * BoardChangeLevelInterval;
        }

        private void Save()
        {
            _savedDataService.SaveData(_model);
        }
    }
}
