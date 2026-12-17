using SavedData;

namespace DailyChallenge
{
    public enum DailyChallengeDayState
    {
        Past,
        Today,
        Future
    }

    public class DailyChallengeDayModel : IModel
    {
        public int Day;
        public bool Completed;
        public bool Active;
        public bool Selected;
        public DailyChallengeDayState State;
    }
}