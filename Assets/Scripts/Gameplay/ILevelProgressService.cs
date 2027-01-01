using General;

namespace Gameplay
{
    public interface ILevelProgressService : IService
    {
        int CurrentLevel { get; }
        int CurrentBoardLevel { get; }
        float Progress { get; }
        int GetBoardIndex();
        void SetDebugBoard(int boardIndex);
        bool InitializeBoard(int boardIndex, int highestTier);
        BoardState RestoreBoardState(BoardState generatedBoardState);
        BoardState RestoreLevelStartBoardState(BoardState generatedBoardState);
        void SaveLevelStartBoardState(BoardState boardState);
        void SaveBoardState(BoardState boardState);
        void UpdateRentalRemainingSeconds(int slotIndex, float remainingSeconds);
        void ResetLevelProgress();
        void TrackLevelStart();
        void TrackLevelEnd();
        bool RegisterCoinCreated(int tier);
        void RegisterHighestTierCoinsDestroyed(int tier, int count);
        void Flush();
    }
}
