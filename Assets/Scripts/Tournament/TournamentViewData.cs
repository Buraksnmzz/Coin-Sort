namespace Tournament
{
    public enum TournamentViewMode
    {
        Overview,
        Progress,
        Win,
        Fail
    }

    public enum TournamentContinuation
    {
        None,
        CompleteLevel,
        ShowRestart
    }

    public readonly struct TournamentViewData
    {
        public TournamentViewData(
            TournamentViewMode mode,
            TournamentContinuation continuation,
            int previousStep,
            int currentStep,
            int currentPlayerCount)
        {
            Mode = mode;
            Continuation = continuation;
            PreviousStep = previousStep;
            CurrentStep = currentStep;
            CurrentPlayerCount = currentPlayerCount;
        }

        public TournamentViewMode Mode { get; }
        public TournamentContinuation Continuation { get; }
        public int PreviousStep { get; }
        public int CurrentStep { get; }
        public int CurrentPlayerCount { get; }
        public bool ShouldAnimateStep => Mode != TournamentViewMode.Overview;
    }
}
