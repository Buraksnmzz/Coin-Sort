using System;
using General;

namespace Tournament
{
    public interface ITournamentService : IService
    {
        bool IsActive { get; }
        bool IsAvailable { get; }
        int CurrentStep { get; }
        int CurrentPlayerCount { get; }
        int WinningPlayerCount { get; }
        TimeSpan ActiveRemainingTime { get; }
        TimeSpan NextTournamentRemainingTime { get; }
        void Refresh();
        void StartTournament();
        TournamentViewData AdvanceStep();
        TournamentViewData FailTournament();
        TournamentViewData CreateOverviewData();
    }
}
