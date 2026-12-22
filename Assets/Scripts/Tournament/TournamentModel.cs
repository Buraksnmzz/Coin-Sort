using System;
using SavedData;

namespace Tournament
{
    [Serializable]
    public class TournamentModel : IModel
    {
        public bool IsActive;
        public int CurrentStep;
        public int CurrentPlayerCount = TournamentService.StartingPlayerCount;
        public long EndUtcTicks;
        public long NextAvailableUtcTicks;
        public bool InfoShown;
        public int WinningPlayerCount;
        public int OpponentOrderSeed;
    }
}
