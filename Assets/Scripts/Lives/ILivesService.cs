using General;

namespace Lives
{
    public interface ILivesService : IService
    {
        int CurrentLives { get; }
        bool HasUnlimitedLives { get; }
        long NextLifeRegenerationRemainingSeconds { get; }
        void Refresh();
        void ConsumeLife();
        void AddLives(int amount);
        void AddUnlimitedLives(int durationHours);
    }
}
