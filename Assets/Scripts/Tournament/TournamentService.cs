using System;
using General;
using SavedData;

namespace Tournament
{
    public class TournamentService : ITournamentService
    {
        public const int StartingPlayerCount = 100;
        public const int FinalStep = 5;

        private const int MinimumEliminatedPlayerCount = 15;
        private const int MaximumEliminatedPlayerCount = 30;
        private const int MinimumWinningPlayerCount = 1;
        private const int MaximumWinningPlayerCount = 10;
        private const int MinimumOpponentOrderSeed = 1;
        private static readonly TimeSpan TournamentDuration = TimeSpan.FromHours(24);
        private static readonly TimeSpan TournamentCooldown = TimeSpan.FromMinutes(30);

        private readonly ISavedDataService _savedDataService;
        private readonly TournamentModel _model;
        private readonly Random _random = new Random();

        public TournamentService()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _model = _savedDataService.GetModel<TournamentModel>();
            Refresh();
        }

        public bool IsActive => _model.IsActive;
        public bool IsAvailable => !_model.IsActive && DateTime.UtcNow.Ticks >= _model.NextAvailableUtcTicks;
        public int CurrentStep => _model.CurrentStep;
        public int CurrentPlayerCount => _model.CurrentPlayerCount;
        public int WinningPlayerCount => _model.WinningPlayerCount;
        public TimeSpan ActiveRemainingTime => GetRemainingTime(_model.EndUtcTicks);
        public TimeSpan NextTournamentRemainingTime => GetRemainingTime(_model.NextAvailableUtcTicks);

        public void Refresh()
        {
            if (!_model.IsActive || DateTime.UtcNow.Ticks < _model.EndUtcTicks)
            {
                return;
            }

            FinishTournament(new DateTime(_model.EndUtcTicks, DateTimeKind.Utc));
        }

        public void StartTournament()
        {
            if (!IsAvailable)
            {
                throw new InvalidOperationException("Tournament cannot be started before it is available.");
            }

            var now = DateTime.UtcNow;
            _model.IsActive = true;
            _model.CurrentStep = 0;
            _model.CurrentPlayerCount = StartingPlayerCount;
            _model.EndUtcTicks = now.Add(TournamentDuration).Ticks;
            _model.NextAvailableUtcTicks = 0;
            _model.WinningPlayerCount = 0;
            _model.OpponentOrderSeed = _random.Next(MinimumOpponentOrderSeed, int.MaxValue);
            _savedDataService.SaveData(_model);
        }

        public TournamentViewData AdvanceStep()
        {
            Refresh();
            EnsureActive();

            var previousStep = _model.CurrentStep;
            var currentStep = previousStep + 1;
            var isWin = currentStep == FinalStep;
            var playerCount = isWin
                ? _random.Next(MinimumWinningPlayerCount, MaximumWinningPlayerCount + 1)
                : Math.Max(2, _model.CurrentPlayerCount -
                              _random.Next(MinimumEliminatedPlayerCount, MaximumEliminatedPlayerCount + 1));

            _model.CurrentStep = currentStep;
            _model.CurrentPlayerCount = playerCount;
            _model.WinningPlayerCount = isWin ? playerCount : 0;

            if (isWin)
            {
                FinishTournament(DateTime.UtcNow);
            }
            else
            {
                _savedDataService.SaveData(_model);
            }

            return new TournamentViewData(
                isWin ? TournamentViewMode.Win : TournamentViewMode.Progress,
                TournamentContinuation.CompleteLevel,
                previousStep,
                currentStep,
                playerCount,
                _model.OpponentOrderSeed);
        }

        public TournamentViewData FailTournament()
        {
            Refresh();
            EnsureActive();

            var previousStep = _model.CurrentStep;
            var currentStep = Math.Min(previousStep + 1, FinalStep);
            var playerCount = Math.Max(1, _model.CurrentPlayerCount -
                                          _random.Next(MinimumEliminatedPlayerCount,
                                              MaximumEliminatedPlayerCount + 1));

            FinishTournament(DateTime.UtcNow);

            return new TournamentViewData(
                TournamentViewMode.Fail,
                TournamentContinuation.ShowRestart,
                previousStep,
                currentStep,
                playerCount,
                _model.OpponentOrderSeed);
        }

        public TournamentViewData CreateOverviewData()
        {
            Refresh();
            return new TournamentViewData(
                TournamentViewMode.Overview,
                TournamentContinuation.None,
                _model.CurrentStep,
                _model.CurrentStep,
                _model.CurrentPlayerCount,
                _model.OpponentOrderSeed);
        }

        private void FinishTournament(DateTime cooldownStartUtc)
        {
            _model.IsActive = false;
            _model.CurrentStep = 0;
            _model.CurrentPlayerCount = StartingPlayerCount;
            _model.EndUtcTicks = 0;
            _model.NextAvailableUtcTicks = cooldownStartUtc.Add(TournamentCooldown).Ticks;
            _savedDataService.SaveData(_model);
        }

        private void EnsureActive()
        {
            if (!_model.IsActive)
            {
                throw new InvalidOperationException("Tournament is not active.");
            }
        }

        private static TimeSpan GetRemainingTime(long targetUtcTicks)
        {
            if (targetUtcTicks == 0)
            {
                return TimeSpan.Zero;
            }

            var remaining = new DateTime(targetUtcTicks, DateTimeKind.Utc) - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }
}
