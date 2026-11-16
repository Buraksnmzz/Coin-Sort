using System;
using General;
using SavedData;

namespace Lives
{
    public class LivesService : ILivesService
    {
        public const int MaximumLives = 5;
        public const int LifeRegenerationIntervalSeconds = 1800;

        private readonly ISavedDataService _savedDataService;
        private readonly LivesModel _model;

        public int CurrentLives
        {
            get
            {
                Refresh();
                return _model.CurrentLives;
            }
        }

        public long NextLifeRegenerationRemainingSeconds
        {
            get
            {
                Refresh();

                if (_model.CurrentLives == MaximumLives)
                    return 0;

                return Math.Max(0, _model.NextLifeRegenerationUnixSeconds - GetCurrentUnixSeconds());
            }
        }

        public LivesService()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _model = _savedDataService.LoadData<LivesModel>();
            Refresh();
        }

        public void Refresh()
        {
            if (_model.CurrentLives == MaximumLives)
                return;

            var currentUnixSeconds = GetCurrentUnixSeconds();

            if (_model.NextLifeRegenerationUnixSeconds > currentUnixSeconds)
                return;

            var regeneratedLifeCount = (int)((currentUnixSeconds - _model.NextLifeRegenerationUnixSeconds) / LifeRegenerationIntervalSeconds) + 1;
            _model.CurrentLives = Math.Min(MaximumLives, _model.CurrentLives + regeneratedLifeCount);
            _model.NextLifeRegenerationUnixSeconds += regeneratedLifeCount * LifeRegenerationIntervalSeconds;

            if (_model.CurrentLives == MaximumLives)
                _model.NextLifeRegenerationUnixSeconds = 0;

            _savedDataService.SaveData(_model);
        }

        public void ConsumeLife()
        {
            Refresh();

            if (_model.CurrentLives == 0)
                return;

            _model.CurrentLives--;

            if (_model.CurrentLives == MaximumLives - 1)
                _model.NextLifeRegenerationUnixSeconds = GetCurrentUnixSeconds() + LifeRegenerationIntervalSeconds;

            _savedDataService.SaveData(_model);
        }

        public void AddLives(int amount)
        {
            Refresh();
            _model.CurrentLives = Math.Min(MaximumLives, _model.CurrentLives + amount);

            if (_model.CurrentLives == MaximumLives)
                _model.NextLifeRegenerationUnixSeconds = 0;

            _savedDataService.SaveData(_model);
        }

        private static long GetCurrentUnixSeconds()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
