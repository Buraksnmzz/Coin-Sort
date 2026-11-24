using System;
using SavedData;

namespace Lives
{
    [Serializable]
    public class LivesModel : IModel
    {
        public int CurrentLives = LivesService.MaximumLives;
        public long NextLifeRegenerationUnixSeconds;
        public long UnlimitedLivesUntilUnixSeconds;
    }
}
