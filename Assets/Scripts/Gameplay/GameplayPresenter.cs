using System;
using System.Collections.Generic;
using Booster;
using Collectible;
using DailyChallenge;
using DailyReward;
using GameConfig;
using General;
using General.EventDispatcher;
using IAP;
using Lives;
using LevelComplete;
using Obstacle;
using OutOfMoves;
using RateUs;
using SavedData;
using Shop;
using Sound;
using UI.General;
using UI.RateUs;
using UI.Settings;
using UI.Shop;
using Tournament;
using UnityEngine;

namespace Gameplay
{
    public class GameplayPresenter : BasePresenter<GameplayView>
    {
        private const int EasyDealLastLevel = 21;

        private IBoardGenerationService _boardGenerationService;
        private ILevelProgressService _levelProgressService;
        private IEventDispatcherService _eventDispatcherService;
        private ISavedDataService _savedDataService;
        private IDynamicDifficultyService _dynamicDifficultyService;
        private IUIService _uiService;
        private ILivesService _livesService;
        private IDailyRewardService _dailyRewardService;
        private IBoosterService _boosterService;
        private IAdsService _adsService;
        private IIAPService _iapService;
        private ISoundService _soundService;
        private int _currentBoardIndex;
        private BoardState _levelStartSnapshot;
        private Slot _rentSlot;
        private BoosterType? _pendingTargetedBoosterType;
        private RentSlotPresenter _rentSlotPresenter;
        private bool _showInitialOutOfMoves;
        private bool _openingCoinAnimationStarted;
        private bool _openingCoinAnimationCompleted;
        private OfferDisplayService _offerDisplayService;
        private bool _offersCheckedThisSession;
        private ProgressiveOfferService _progressiveOfferService;
        private long _lastProgressiveOfferRefreshSecond = -1;
        private bool _isLevelCompletionPending;
        private ITournamentService _tournamentService;
        private IDailyChallengeService _dailyChallengeService;
        private DailyChallengePuzzleData _dailyChallengePuzzle;
        private int _dailyChallengeMoveCount;
        private bool _hasClickedDailyChallengeSlot;
        private int _dailyChallengeMoveLimit;
        private float _dailyChallengeRemainingSeconds;
        private bool _isDailyChallenge;
        private bool _isDailyChallengeFinished;
        private DateTime? _dailyChallengeDate;
        private bool _showTournamentStartAfterStarterOffer;
        private bool _tournamentStartCheckedThisSession;
        private long _lastTournamentRefreshSecond = -1;
        private long _lastDailyRewardRefreshSecond = -1;
        private long _lastWelcomeOfferRefreshSecond = -1;
        private bool _isTutorialActive;

        protected override void OnInitialize()
        {
            _boardGenerationService = ServiceLocator.GetService<IBoardGenerationService>();
            _levelProgressService = ServiceLocator.GetService<ILevelProgressService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _dynamicDifficultyService = ServiceLocator.GetService<IDynamicDifficultyService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _livesService = ServiceLocator.GetService<ILivesService>();
            _dailyRewardService = ServiceLocator.GetService<IDailyRewardService>();
            _boosterService = ServiceLocator.GetService<IBoosterService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _iapService = ServiceLocator.GetService<IIAPService>();
            _soundService = ServiceLocator.GetService<ISoundService>();
            _tournamentService = ServiceLocator.GetService<ITournamentService>();
            _dailyChallengeService = ServiceLocator.GetService<IDailyChallengeService>();
            _offerDisplayService = new OfferDisplayService();
            _progressiveOfferService = new ProgressiveOfferService();
            _currentBoardIndex = _levelProgressService.GetBoardIndex();
            var levelProgressModel = _savedDataService.GetModel<LevelProgressModel>();
            _isTutorialActive = _levelProgressService.CurrentLevel == 1 && !levelProgressModel.TutorialCompleted;

            View.NextBoardButtonClicked += OnNextBoardButtonClicked;
            View.SettingsButtonClicked += OnSettingsButtonClicked;
            View.PreviousBoardButtonClicked += OnPreviousBoardButtonClicked;
            View.AutoPlayButtonClicked += OnAutoPlayButtonClicked;
            View.StopAutoPlayButtonClicked += OnStopAutoPlayButtonClicked;
            View.DailyRewardButtonClicked += OnDailyRewardButtonClicked;
            View.WelcomeOfferButtonClicked += OnWelcomeOfferButtonClicked;
            View.LivesButtonClicked += OnLivesButtonClicked;
            View.GoldButtonClicked += OnGoldButtonClicked;
            View.LivesRefreshRequested += RefreshLives;
            View.DailyRewardRefreshRequested += RefreshDailyRewardNotification;
            View.WelcomeOfferRefreshRequested += RefreshWelcomeOffer;
            View.ProgressiveOfferRefreshRequested += RefreshProgressiveOffer;
            View.ProgressiveOfferClicked += OnProgressiveOfferClicked;
            View.InitialOutOfMovesDelayElapsed += OnInitialOutOfMovesDelayElapsed;
            View.OpeningCoinAnimationCompleted += OnOpeningCoinAnimationCompleted;
            View.CoinsCreated += OnCoinsCreated;
            View.HighestTierCoinsDestroyed += OnHighestTierCoinsDestroyed;
            View.BoardStateChanged += OnBoardStateChanged;
            View.RentalTimeChanged += _levelProgressService.UpdateRentalRemainingSeconds;
            View.BoosterButtonClicked += OnBoosterButtonClicked;
            View.BoosterApplied += OnBoosterApplied;
            View.LockedSlotClicked += OnLockedSlotClicked;
            View.RewardedCoinClicked += OnRewardedCoinClicked;
            View.DailyChallengeButtonClicked += OnDailyChallengeButtonClicked;
            View.DailyChallengeBackButtonClicked += RestartDailyChallenge;
            View.DailyChallengeHomeButtonClicked += OnDailyChallengeHomeButtonClicked;
            View.LevelProgressFillCompleted += OnLevelProgressFillCompleted;
            View.TournamentButtonClicked += OnTournamentButtonClicked;
            View.TournamentRefreshRequested += RefreshTournament;
            View.DailyChallengeTicked += OnDailyChallengeTicked;
            View.DailyChallengeSlotClicked += OnDailyChallengeSlotClicked;
            View.DailyChallengeMoveCompleted += OnDailyChallengeMoveCompleted;
            View.TutorialCompleted += OnTutorialCompleted;
            View.ShopButtonClicked += OnShopButtonClicked;
            _eventDispatcherService.AddListener<RestartLevelSignal>(OnRestartLevel);
            _eventDispatcherService.AddListener<ShuffleBoardSignal>(OnShuffleBoard);
            _eventDispatcherService.AddListener<CoinChangedSignal>(OnCoinChanged);
            _eventDispatcherService.AddListener<BoosterAmountChangedSignal>(OnBoosterAmountChanged);
            _eventDispatcherService.AddListener<BoosterSelectionCancelledSignal>(OnBoosterSelectionCancelled);
            _eventDispatcherService.AddListener<BoosterUnlockClosedSignal>(OnBoosterUnlockClosed);
            _eventDispatcherService.AddListener<LevelCompleteContinuedSignal>(OnLevelCompleteContinued);
            _eventDispatcherService.AddListener<StarterOfferClosedSignal>(OnStarterOfferClosed);
            _eventDispatcherService.AddListener<ShopClosedSignal>(OnShopClosed);
            _eventDispatcherService.AddListener<TournamentProgressContinuedSignal>(OnTournamentProgressContinued);
            _eventDispatcherService.AddListener<DailyChallengeContinuedSignal>(OnDailyChallengeContinued);

            ShowBoard();
            if (!_dailyChallengeService.HasActiveDailyChallengeGame)
            {
                _levelProgressService.TrackLevelStart();
            }

            _levelStartSnapshot = _levelProgressService.RestoreLevelStartBoardState(CreateCurrentBoard());
            RefreshLives();
            RefreshDailyRewardNotification();
            RefreshWelcomeOffer();
            RefreshGold();
            RefreshProgressiveOffer();
            RefreshTournament();

            if (!View.CanContinuePlaying())
            {
                _showInitialOutOfMoves = true;
            }
        }

        private void OnSettingsButtonClicked()
        {
            _uiService.ShowPopup<SettingsPresenter>();
        }

        private void OnShopButtonClicked()
        {
            _uiService.ShowPopup<ShopPresenter>();
        }

        private void OnWelcomeOfferButtonClicked()
        {
            _uiService.ShowPopup<WelcomeOfferPresenter>();
        }

        private void OnDailyChallengeButtonClicked()
        {
            _uiService.ShowPopup<DailyChallengePresenter>();
        }

        private void OnDailyChallengeHomeButtonClicked()
        {
            View.StopAutoPlay();
            _dailyChallengeService.ClearActiveDailyChallengeGame();
            _uiService.HidePopup<GameplayPresenter>(false);
            _uiService.ShowPopup<GameplayPresenter>(false, false);
        }

        private void RestartDailyChallenge()
        {
            if (!_isDailyChallenge || _isDailyChallengeFinished)
            {
                return;
            }

            StartDailyChallenge();
        }

        public override void ViewShown()
        {
            if (!_openingCoinAnimationStarted)
            {
                _openingCoinAnimationStarted = true;
                View.PlayOpeningCoinAnimation();
            }
            else if (_openingCoinAnimationCompleted)
            {
                ContinueGameplayOpening();
            }

            if (!_dailyChallengeService.HasActiveDailyChallengeGame)
            {
                View.DisableDcAnimations();
                return;
            }

            var puzzle = _dailyChallengeService.GetPlayedPuzzle();
            View.SetDcDifficultyAnimation(puzzle.Difficulty, puzzle.FailCondition == DailyChallengeFailCondition.Timer, puzzle.Timer);
        }

        private void OnOpeningCoinAnimationCompleted()
        {
            _openingCoinAnimationCompleted = true;
            TryShowBoardPopups();
            ContinueGameplayOpening();
        }

        private void ContinueGameplayOpening()
        {
            _lastDailyRewardRefreshSecond = -1;
            RefreshDailyRewardNotification();
            _lastWelcomeOfferRefreshSecond = -1;
            RefreshWelcomeOffer();

            if (_dailyChallengeService.HasActiveDailyChallengeGame)
            {
                var playedDate = _dailyChallengeService.GetPlayedDate();
                if (!_isDailyChallenge ||
                    _isDailyChallengeFinished ||
                    _dailyChallengeDate != playedDate)
                {
                    _levelProgressService.TrackLevelStart();
                    StartDailyChallenge();
                }

                return;
            }

            if (_isTutorialActive)
            {
                View.StartTutorial();
                return;
            }

            if (_isDailyChallenge)
            {
                _isDailyChallenge = false;
                _dailyChallengeDate = null;
                View.SetNormalGameplayMode();
                ShowBoard();
                CaptureLevelStartSnapshot();
            }

            if (!_offersCheckedThisSession)
            {
                _offersCheckedThisSession = true;
                var offerResult = _offerDisplayService.ShowForLevel(_levelProgressService.CurrentLevel, true);
                if (offerResult == OfferDisplayResult.Starter)
                {
                    _showTournamentStartAfterStarterOffer = true;
                }
                else
                {
                    TryShowTournamentStartForSession();
                }
            }
            if (!_showInitialOutOfMoves)
                return;

            _showInitialOutOfMoves = false;
            View.ShowInitialOutOfMovesAfterDelay();
        }

        private void OnDailyRewardButtonClicked()
        {
            _uiService.ShowPopup<DailyRewardPresenter>();
        }

        private void OnLivesButtonClicked()
        {
            _uiService.ShowPopup<ShopPresenter>();
        }

        private void OnGoldButtonClicked()
        {
            _uiService.ShowPopup<ShopPresenter>();
        }

        public override void Cleanup()
        {
            if (_rentSlotPresenter != null)
            {
                _rentSlotPresenter.RentRequested -= OnRentRequested;
            }
            View.NextBoardButtonClicked -= OnNextBoardButtonClicked;
            View.PreviousBoardButtonClicked -= OnPreviousBoardButtonClicked;
            View.AutoPlayButtonClicked -= OnAutoPlayButtonClicked;
            View.StopAutoPlayButtonClicked -= OnStopAutoPlayButtonClicked;
            View.WelcomeOfferButtonClicked -= OnWelcomeOfferButtonClicked;
            View.LivesButtonClicked -= OnLivesButtonClicked;
            View.GoldButtonClicked -= OnGoldButtonClicked;
            View.LivesRefreshRequested -= RefreshLives;
            View.DailyRewardRefreshRequested -= RefreshDailyRewardNotification;
            View.WelcomeOfferRefreshRequested -= RefreshWelcomeOffer;
            View.ProgressiveOfferRefreshRequested -= RefreshProgressiveOffer;
            View.ProgressiveOfferClicked -= OnProgressiveOfferClicked;
            View.InitialOutOfMovesDelayElapsed -= OnInitialOutOfMovesDelayElapsed;
            View.OpeningCoinAnimationCompleted -= OnOpeningCoinAnimationCompleted;
            View.CoinsCreated -= OnCoinsCreated;
            View.HighestTierCoinsDestroyed -= OnHighestTierCoinsDestroyed;
            View.BoardStateChanged -= OnBoardStateChanged;
            View.RentalTimeChanged -= _levelProgressService.UpdateRentalRemainingSeconds;
            View.BoosterButtonClicked -= OnBoosterButtonClicked;
            View.BoosterApplied -= OnBoosterApplied;
            View.LockedSlotClicked -= OnLockedSlotClicked;
            View.RewardedCoinClicked -= OnRewardedCoinClicked;
            View.DailyChallengeButtonClicked -= OnDailyChallengeButtonClicked;
            View.DailyChallengeBackButtonClicked -= RestartDailyChallenge;
            View.DailyChallengeHomeButtonClicked -= OnDailyChallengeHomeButtonClicked;
            View.LevelProgressFillCompleted -= OnLevelProgressFillCompleted;
            View.TournamentButtonClicked -= OnTournamentButtonClicked;
            View.TournamentRefreshRequested -= RefreshTournament;
            View.DailyChallengeTicked -= OnDailyChallengeTicked;
            View.DailyChallengeSlotClicked -= OnDailyChallengeSlotClicked;
            View.DailyChallengeMoveCompleted -= OnDailyChallengeMoveCompleted;
            View.TutorialCompleted -= OnTutorialCompleted;
            _eventDispatcherService.RemoveListener<RestartLevelSignal>(OnRestartLevel);
            _eventDispatcherService.RemoveListener<ShuffleBoardSignal>(OnShuffleBoard);
            _eventDispatcherService.RemoveListener<CoinChangedSignal>(OnCoinChanged);
            _eventDispatcherService.RemoveListener<BoosterAmountChangedSignal>(OnBoosterAmountChanged);
            _eventDispatcherService.RemoveListener<BoosterSelectionCancelledSignal>(OnBoosterSelectionCancelled);
            _eventDispatcherService.RemoveListener<BoosterUnlockClosedSignal>(OnBoosterUnlockClosed);
            _eventDispatcherService.RemoveListener<LevelCompleteContinuedSignal>(OnLevelCompleteContinued);
            _eventDispatcherService.RemoveListener<StarterOfferClosedSignal>(OnStarterOfferClosed);
            _eventDispatcherService.RemoveListener<ShopClosedSignal>(OnShopClosed);
            _eventDispatcherService.RemoveListener<TournamentProgressContinuedSignal>(OnTournamentProgressContinued);
            _eventDispatcherService.RemoveListener<DailyChallengeContinuedSignal>(OnDailyChallengeContinued);
            base.Cleanup();
        }

        private void OnShopClosed(ShopClosedSignal _)
        {
            View.RefreshLayout();
        }

        private void OnNextBoardButtonClicked()
        {
            _currentBoardIndex++;
            _levelProgressService.SetDebugBoard(_currentBoardIndex);
            ShowBoard();
            CaptureLevelStartSnapshot();
        }

        private void OnPreviousBoardButtonClicked()
        {
            if (_currentBoardIndex == 1)
            {
                return;
            }

            _currentBoardIndex--;
            _levelProgressService.SetDebugBoard(_currentBoardIndex);
            ShowBoard();
            CaptureLevelStartSnapshot();
        }

        private void OnAutoPlayButtonClicked()
        {
            View.StartAutoPlay();
        }

        private void OnInitialOutOfMovesDelayElapsed()
        {
            if (_isDailyChallenge)
                return;

            if (!View.CanContinuePlaying())
                _uiService.ShowPopup<OutOfMovesPresenter>();
        }

        private void OnStopAutoPlayButtonClicked()
        {
            View.StopAutoPlay();
        }

        private BoardState CreateCurrentBoard()
        {
            return _boardGenerationService.CreateBoard(_currentBoardIndex, _levelProgressService.CurrentBoardLevel,
                _levelProgressService.CurrentLevel);
        }

        private void ShowBoard()
        {
            View.SetNormalGameplayMode();
            var generatedBoardState = CreateCurrentBoard();
            var boardState = _isTutorialActive
                ? generatedBoardState
                : _levelProgressService.RestoreBoardState(generatedBoardState);
            View.SetBoard(boardState);
            View.SetRewardedCoinLevel(_levelProgressService.CurrentLevel);
            var isNewBoard = _levelProgressService.InitializeBoard(_currentBoardIndex, View.GetHighestBoardTier());

            if (isNewBoard)
            {
                _levelProgressService.SaveBoardState(View.GetCurrentBoardState());
            }

            UpdateDealType();
            View.SetLevel(_levelProgressService.CurrentLevel, _levelProgressService.Progress);
            RefreshBoosterStates();
            if (_openingCoinAnimationCompleted)
            {
                TryShowBoardPopups();
            }
            _dynamicDifficultyService.UpdateEasyPhase(boardState);
            _dynamicDifficultyService.BeginAttempt();
        }

        private void TryShowBoardPopups()
        {
            TryShowBoosterUnlockPopup();
            TryShowObstacleIntroPopup();
            TryShowRateUsPopup();
        }

        private void OnTutorialCompleted()
        {
            _isTutorialActive = false;
            var levelProgressModel = _savedDataService.GetModel<LevelProgressModel>();
            levelProgressModel.TutorialCompleted = true;
            _savedDataService.SaveData(levelProgressModel);
        }

        private void OnBoardStateChanged(BoardState boardState)
        {
            if (_isDailyChallenge)
                return;

            _levelProgressService.SaveBoardState(boardState);
        }

        private void OnRewardedCoinClicked()
        {
            _adsService.GetReward(success =>
            {
                if (!success)
                {
                    View.CancelRewardedCoinClaim();
                    return;
                }

                _dynamicDifficultyService.RegisterRewardedCoinClaimed();
                View.ClaimRewardedCoin();
            });
        }

        private void OnLockedSlotClicked(SlotState slotState, Slot slot)
        {
            if (slotState.Type == SlotType.Rentable)
            {
                _rentSlot = slot;
                _rentSlotPresenter = _uiService.ShowPopup<RentSlotPresenter>();
                _rentSlotPresenter.RentRequested -= OnRentRequested;
                _rentSlotPresenter.RentRequested += OnRentRequested;
                return;
            }

            var coins = _savedDataService.GetModel<CollectibleModel>();
            if (coins.TotalGolds < slotState.UnlockCoinCost)
            {
                _uiService.ShowPopup<ShopPresenter>();
                return;
            }

            coins.TotalGolds -= slotState.UnlockCoinCost;
            _savedDataService.SaveData(coins);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
            View.UnlockSlot(slot);
            _levelProgressService.Flush();
        }

        private void OnRentRequested()
        {
            View.RentSlot(_rentSlot);
        }

        private void OnBoosterButtonClicked(BoosterType boosterType)
        {
            if ((_isDailyChallenge && boosterType != BoosterType.Hand && boosterType != BoosterType.Swap) ||
                (!_isDailyChallenge && boosterType == BoosterType.Swap))
                return;

            if (_boosterService.GetAmount(boosterType) <= 0)
            {
                _uiService.ShowPopup<GetBoosterPresenter, BoosterType>(boosterType);
                return;
            }

            switch (boosterType)
            {
                case BoosterType.Shuffle:
                    _boosterService.TryUse(boosterType);
                    View.ShuffleBoard();
                    break;
                case BoosterType.Hammer:
                    _pendingTargetedBoosterType = boosterType;
                    View.ActivateHammerBooster();
                    _uiService.ShowPopup<BoosterSelectPresenter, BoosterType>(boosterType);
                    break;
                case BoosterType.Hand:
                    _pendingTargetedBoosterType = boosterType;
                    View.ActivateHandBooster();
                    _uiService.ShowPopup<BoosterSelectPresenter, BoosterType>(boosterType);
                    break;
                case BoosterType.Swap:
                    _boosterService.TryUse(boosterType);
                    View.ActivateSwapBooster();
                    break;
            }

            RefreshBoosterStates();
        }

        private void OnBoosterApplied(BoosterType boosterType)
        {
            if (_pendingTargetedBoosterType != boosterType)
            {
                throw new InvalidOperationException($"Unexpected booster application: {boosterType}");
            }

            if (!_boosterService.TryUse(boosterType))
            {
                throw new InvalidOperationException($"Booster amount was unavailable when applying {boosterType}");
            }

            _pendingTargetedBoosterType = null;
            _uiService.HidePopup<BoosterSelectPresenter>();
            RefreshBoosterStates();
        }

        private void OnBoosterSelectionCancelled(BoosterSelectionCancelledSignal signal)
        {
            if (_pendingTargetedBoosterType != signal.BoosterType)
            {
                throw new InvalidOperationException($"Unexpected booster cancellation: {signal.BoosterType}");
            }

            _pendingTargetedBoosterType = null;
            View.CancelActiveBooster();
        }

        private void RefreshBoosterStates()
        {
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            var currentLevel = _levelProgressService.CurrentLevel;
            View.SetBoosterStates(
                currentLevel,
                remoteConfigModel.shuffleBoosterUnlockLevel,
                _boosterService.GetAmount(BoosterType.Shuffle),
                remoteConfigModel.hammerBoosterUnlockLevel,
                _boosterService.GetAmount(BoosterType.Hammer),
                remoteConfigModel.handBoosterUnlockLevel,
                _boosterService.GetAmount(BoosterType.Hand),
                _boosterService.GetAmount(BoosterType.Swap));
            View.SetDailyChallengeAvailability(currentLevel, remoteConfigModel.dailyChallengeUnlockLevel);
        }

        private void OnBoosterAmountChanged(BoosterAmountChangedSignal signal)
        {
            RefreshBoosterStates();
        }

        private void OnBoosterUnlockClosed(BoosterUnlockClosedSignal signal)
        {
            View.PlayBoosterUnlockAnimation(signal.BoosterType);
        }

        private void OnCoinsCreated(IReadOnlyList<int> tiers)
        {
            if (_isDailyChallenge)
                return;

            var levelCompleted = false;

            foreach (var tier in tiers)
            {
                levelCompleted |= _levelProgressService.RegisterCoinCreated(tier);
            }

            _dynamicDifficultyService.RegisterProgress(_levelProgressService.Progress);

            if (levelCompleted)
            {
                View.StopAutoPlay();
                _isLevelCompletionPending = true;
                View.CompleteLevelProgress();
            }
            else
            {
                UpdateLevel();
            }

            if (!levelCompleted && !View.CanContinuePlaying())
            {
                ServiceLocator.GetService<IUIService>().ShowPopup<OutOfMovesPresenter>();
            }
        }

        private void OnHighestTierCoinsDestroyed(int tier, int count)
        {
            _levelProgressService.RegisterHighestTierCoinsDestroyed(tier, count);
            _dynamicDifficultyService.RegisterProgress(_levelProgressService.Progress);
            View.SetLevel(_levelProgressService.CurrentLevel, _levelProgressService.Progress);
            View.SetRewardedCoinLevel(_levelProgressService.CurrentLevel);
            RefreshBoosterStates();
            _levelProgressService.Flush();
        }

        private void OnLevelProgressFillCompleted()
        {
            if (!_isLevelCompletionPending)
            {
                return;
            }

            View.PlayConfetti();
            View.SetLevelNumber(_levelProgressService.CurrentLevel);
            _soundService.PlaySound(ClipName.LevelSuccess);
            _uiService.ShowPopup<LevelCompletePresenter>();
        }

        private void OnLevelCompleteContinued(LevelCompleteContinuedSignal signal)
        {
            if (!_isLevelCompletionPending)
            {
                return;
            }

            _isLevelCompletionPending = false;

            _tournamentService.Refresh();
            if (_tournamentService.IsActive)
            {
                _uiService.ShowPopup<TournamentPresenter, TournamentViewData>(
                    _tournamentService.AdvanceStep());
                return;
            }

            CompleteLevelTransition();
        }

        private void OnTournamentProgressContinued(TournamentProgressContinuedSignal signal)
        {
            CompleteLevelTransition();
        }

        private void OnStarterOfferClosed(StarterOfferClosedSignal signal)
        {
            if (!_showTournamentStartAfterStarterOffer)
            {
                return;
            }

            _showTournamentStartAfterStarterOffer = false;
            TryShowTournamentStartForSession();
        }

        private void TryShowTournamentStartForSession()
        {
            if (_tournamentStartCheckedThisSession)
            {
                return;
            }

            _tournamentStartCheckedThisSession = true;
            _tournamentService.Refresh();
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();

            if (_levelProgressService.CurrentLevel >= remoteConfigModel.tournamentUnlockLevel &&
                _tournamentService.IsAvailable)
            {
                _uiService.ShowPopup<TournamentStartPresenter>();
            }
        }

        private void OnTournamentButtonClicked()
        {
            _tournamentService.Refresh();

            if (_tournamentService.IsActive)
            {
                _uiService.ShowPopup<TournamentPresenter, TournamentViewData>(
                    _tournamentService.CreateOverviewData());
                return;
            }

            if (_tournamentService.IsAvailable)
            {
                _uiService.ShowPopup<TournamentStartPresenter>();
            }
        }

        private void RefreshTournament()
        {
            var currentSecond = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
            if (currentSecond == _lastTournamentRefreshSecond)
            {
                return;
            }

            _lastTournamentRefreshSecond = currentSecond;
            _tournamentService.Refresh();
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            var isUnlocked = _levelProgressService.CurrentLevel >= remoteConfigModel.tournamentUnlockLevel;
            View.SetTournament(
                isUnlocked,
                _tournamentService.IsActive,
                _tournamentService.IsAvailable,
                _tournamentService.ActiveRemainingTime,
                _tournamentService.NextTournamentRemainingTime,
                remoteConfigModel.tournamentUnlockLevel);
        }

        private void RefreshDailyRewardNotification()
        {
            var currentSecond = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
            if (currentSecond == _lastDailyRewardRefreshSecond)
                return;

            _lastDailyRewardRefreshSecond = currentSecond;
            _dailyRewardService.Refresh();
            var hasCollectibleReward =
                _dailyRewardService.IsOneHourRewardAvailable ||
                _dailyRewardService.HasCollectibleCard;
            View.SetCoinNotifyActive(hasCollectibleReward);
        }

        private void RefreshWelcomeOffer()
        {
            var currentSecond = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
            if (currentSecond == _lastWelcomeOfferRefreshSecond)
                return;

            _lastWelcomeOfferRefreshSecond = currentSecond;
            var settings = _savedDataService.GetModel<SettingsModel>();
            var isActive = _iapService.IsInitialized &&
                           !settings.WelcomeOfferPurchased &&
                           !_iapService.IsPurchased(ProductIds.WelcomeOffer);
            View.SetWelcomeOfferActive(isActive);
        }

        private void UpdateLevel()
        {
            View.SetLevel(_levelProgressService.CurrentLevel, _levelProgressService.Progress);
            RefreshBoosterStates();
        }

        private void CompleteLevelTransition()
        {
            _levelProgressService.TrackLevelStart();
            _offerDisplayService.ShowForLevel(_levelProgressService.CurrentLevel, false);
            TryShowProgressiveOffer();
            var nextBoardIndex = _levelProgressService.GetBoardIndex();

            if (nextBoardIndex != _currentBoardIndex)
            {
                _dynamicDifficultyService.RegisterWin(_currentBoardIndex);
                _currentBoardIndex = nextBoardIndex;
                ShowBoard();
                CaptureLevelStartSnapshot();
                _levelProgressService.Flush();
                return;
            }

            View.SetLevel(_levelProgressService.CurrentLevel, _levelProgressService.Progress);
            View.SetRewardedCoinLevel(_levelProgressService.CurrentLevel);
            RefreshBoosterStates();
            _dynamicDifficultyService.RegisterWin(_currentBoardIndex);
            UpdateDealType();
            View.UnlockSlotsForLevel(_levelProgressService.CurrentLevel);
            _dynamicDifficultyService.UpdateEasyPhase(View.GetCurrentBoardState());
            CaptureLevelStartSnapshot();
            _dynamicDifficultyService.BeginAttempt();
            TryShowBoardPopups();
            _levelProgressService.Flush();
        }

        private void TryShowRateUsPopup()
        {
            if (PlayerPrefs.GetInt(StringConstants.HasRatedGame) == 1)
            {
                return;
            }

            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            var rateTriggerLevels = RateTriggerLevels.FromCommaSeparatedString(remoteConfigModel.rateTriggerLevels);

            if (Array.IndexOf(rateTriggerLevels.TriggerLevels, _levelProgressService.CurrentLevel) < 0)
            {
                return;
            }

            _uiService.ShowPopup<RateUsPresenter>();
        }

        private void OnProgressiveOfferClicked()
        {
            if (_progressiveOfferService.TryGetAvailableOffer(out _, out _))
                _uiService.ShowPopup<ProgressiveOfferPresenter>();
        }

        private void RefreshProgressiveOffer()
        {
            var currentSecond = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
            if (currentSecond == _lastProgressiveOfferRefreshSecond)
                return;

            _lastProgressiveOfferRefreshSecond = currentSecond;
            var isAvailable = _progressiveOfferService.TryGetAvailableOffer(out _, out var remaining);
            View.SetProgressiveOffer(remaining, isAvailable);
        }

        private void TryShowProgressiveOffer()
        {
            if (_progressiveOfferService.TryGetAvailableOffer(out var productId, out _) &&
                _progressiveOfferService.ShouldShowAutomatically(productId))
                _uiService.ShowPopup<ProgressiveOfferPresenter>();
        }

        private void OnRestartLevel(RestartLevelSignal signal)
        {
            if (_isDailyChallenge)
            {
                RestartDailyChallenge();
                return;
            }

            _livesService.ConsumeLife();
            RefreshLives();
            _dynamicDifficultyService.RegisterLoss();
            _levelProgressService.ResetLevelProgress();
            View.SetBoard(CloneBoardState(_levelStartSnapshot));
            View.SetRewardedCoinLevel(_levelProgressService.CurrentLevel);
            _levelProgressService.SaveBoardState(View.GetCurrentBoardState());
            View.SetLevel(_levelProgressService.CurrentLevel, _levelProgressService.Progress);
            _dynamicDifficultyService.BeginAttempt();
            _levelProgressService.Flush();
        }

        private void RefreshLives()
        {
            _livesService.Refresh();
            View.SetLives(
                _livesService.CurrentLives,
                _livesService.NextLifeRegenerationRemainingSeconds,
                _livesService.HasUnlimitedLives);
        }

        private void OnCoinChanged(CoinChangedSignal signal)
        {
            RefreshGold();
        }

        private void RefreshGold()
        {
            View.SetGold(_savedDataService.GetModel<CollectibleModel>().TotalGolds);
        }

        private void OnShuffleBoard(ShuffleBoardSignal signal)
        {
            if (!signal.IsFree)
            {
                var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
                var shuffleCost = _savedDataService.GetModel<RemoteConfigModel>().shuffleCost;

                if (collectibleModel.TotalGolds <= shuffleCost)
                    return;

                collectibleModel.TotalGolds -= shuffleCost;
                _savedDataService.SaveData(collectibleModel);
                _eventDispatcherService.Dispatch(new CoinChangedSignal());
            }

            View.ShuffleBoard();
            _levelProgressService.SaveBoardState(View.GetCurrentBoardState());
            _levelProgressService.Flush();
            ServiceLocator.GetService<IUIService>().HidePopup<OutOfMovesPresenter>();
            ServiceLocator.GetService<IUIService>().HidePopup<LosePresenter>();
        }

        private void CaptureLevelStartSnapshot()
        {
            _levelStartSnapshot = CloneBoardState(View.GetCurrentBoardState());
            _levelProgressService.SaveLevelStartBoardState(_levelStartSnapshot);
        }

        private void UpdateDealType()
        {
            View.SetUsesEasyDeal(_levelProgressService.CurrentLevel <= EasyDealLastLevel);
        }

        private void TryShowBoosterUnlockPopup()
        {
            if (!TryGetUnlockableBoosterTypeForCurrentLevel(out var unlockedBoosterType))
            {
                return;
            }

            _uiService.ShowPopup<BoosterUnlockPresenter, BoosterUnlockData>(new BoosterUnlockData(unlockedBoosterType));
        }

        private bool TryGetUnlockableBoosterTypeForCurrentLevel(out BoosterType unlockedBoosterType)
        {
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            var currentLevel = _levelProgressService.CurrentLevel;

            if (currentLevel == remoteConfigModel.shuffleBoosterUnlockLevel && !_boosterService.IsUnlockRewardClaimed(BoosterType.Shuffle))
            {
                unlockedBoosterType = BoosterType.Shuffle;
                return true;
            }

            if (currentLevel == remoteConfigModel.hammerBoosterUnlockLevel && !_boosterService.IsUnlockRewardClaimed(BoosterType.Hammer))
            {
                unlockedBoosterType = BoosterType.Hammer;
                return true;
            }

            if (currentLevel == remoteConfigModel.handBoosterUnlockLevel && !_boosterService.IsUnlockRewardClaimed(BoosterType.Hand))
            {
                unlockedBoosterType = BoosterType.Hand;
                return true;
            }

            unlockedBoosterType = BoosterType.Shuffle;
            return false;
        }

        private void TryShowObstacleIntroPopup()
        {
            if (!TryGetIntroducedObstacleTypeForCurrentLevel(out var obstacleType))
            {
                return;
            }

            _uiService.ShowPopup<ObstacleIntroPresenter, CoinType>(obstacleType);
        }

        private bool TryGetIntroducedObstacleTypeForCurrentLevel(out CoinType obstacleType)
        {
            var remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
            var levelProgressModel = _savedDataService.GetModel<LevelProgressModel>();
            var currentLevel = _levelProgressService.CurrentLevel;

            if (currentLevel == remoteConfigModel.rainbowUnlockLevel &&
                !levelProgressModel.IntroducedObstacleTypes.Contains(CoinType.Rainbow))
            {
                obstacleType = CoinType.Rainbow;
                return true;
            }

            if (currentLevel == remoteConfigModel.hiddenUnlockLevel &&
                !levelProgressModel.IntroducedObstacleTypes.Contains(CoinType.Hidden))
            {
                obstacleType = CoinType.Hidden;
                return true;
            }

            if (currentLevel == remoteConfigModel.stickyUnlockLevel &&
                !levelProgressModel.IntroducedObstacleTypes.Contains(CoinType.Sticky))
            {
                obstacleType = CoinType.Sticky;
                return true;
            }

            if (currentLevel == remoteConfigModel.icedUnlockLevel &&
                !levelProgressModel.IntroducedObstacleTypes.Contains(CoinType.Iced))
            {
                obstacleType = CoinType.Iced;
                return true;
            }

            obstacleType = CoinType.Standard;
            return false;
        }

        private static BoardState CloneBoardState(BoardState boardState)
        {
            var slots = new List<SlotState>(boardState.Slots.Count);

            foreach (var slotState in boardState.Slots)
            {
                var coins = new List<CoinState>(slotState.Coins.Count);

                foreach (var coinState in slotState.Coins)
                {
                    coins.Add(new CoinState(coinState.Tier, coinState.Type, coinState.IsHiddenGroupCenter,
                        coinState.ObstacleGroupId, coinState.IcedCountdown));
                }

                slots.Add(new SlotState(
                    slotState.UnlockCoinCost,
                    slotState.AutomaticUnlockLevel,
                    slotState.Type,
                    coins,
                    slotState.RentalRemainingSeconds));
            }

            return new BoardState(boardState.BoardIndex, slots);
        }

        private void StartDailyChallenge()
        {
            _isDailyChallenge = true;
            _isDailyChallengeFinished = false;
            _dailyChallengeDate = _dailyChallengeService.GetPlayedDate();
            _dailyChallengeMoveCount = 0;
            _hasClickedDailyChallengeSlot = false;
            _dailyChallengePuzzle = _dailyChallengeService.GetPlayedPuzzle();
            _dailyChallengeMoveLimit = _dailyChallengePuzzle.MoveLimit;
            _dailyChallengeRemainingSeconds = _dailyChallengePuzzle.Timer;
            View.StopAutoPlay();
            View.SetDailyChallengeBoard(_dailyChallengePuzzle);
            _levelStartSnapshot = CloneBoardState(_dailyChallengePuzzle.CreateBoardState());
            RefreshBoosterStates();
            RefreshDailyChallengeProgress();
        }

        private void OnDailyChallengeMoveCompleted(bool solved)
        {
            if (!_isDailyChallenge || _isDailyChallengeFinished)
                return;

            _dailyChallengeMoveCount++;
            if (solved)
            {
                CompleteDailyChallenge();
                return;
            }

            if (_dailyChallengePuzzle.FailCondition == DailyChallengeFailCondition.MoveLimit &&
                _dailyChallengeMoveCount >= _dailyChallengeMoveLimit)
            {
                FailDailyChallenge();
                return;
            }

            RefreshDailyChallengeProgress();
        }

        private void OnDailyChallengeSlotClicked()
        {
            _hasClickedDailyChallengeSlot = true;
        }

        private void OnDailyChallengeTicked(float deltaTime)
        {
            if (!_isDailyChallenge ||
                _isDailyChallengeFinished ||
                !_hasClickedDailyChallengeSlot ||
                _dailyChallengePuzzle.FailCondition != DailyChallengeFailCondition.Timer)
            {
                return;
            }

            _dailyChallengeRemainingSeconds -= deltaTime;
            if (_dailyChallengeRemainingSeconds <= 0f)
            {
                _dailyChallengeRemainingSeconds = 0f;
                RefreshDailyChallengeProgress();
                FailDailyChallenge();
                return;
            }

            RefreshDailyChallengeProgress();
        }

        private void CompleteDailyChallenge()
        {
            _isDailyChallengeFinished = true;
            View.StopAutoPlay();
            _levelProgressService.TrackLevelEnd();
            _dailyChallengeService.CompletePlayedDay();
            _uiService.ShowPopup<DailyChallengeWinPresenter>();
        }

        private void FailDailyChallenge()
        {
            _isDailyChallengeFinished = true;
            View.StopAutoPlay();
            _dailyChallengeService.IncreasePlayedAttemptCount();
            _uiService.ShowPopup<DailyChallengeLosePresenter, DailyChallengeFailCondition>(
                _dailyChallengePuzzle.FailCondition);
        }

        private void OnDailyChallengeContinued(DailyChallengeContinuedSignal signal)
        {
            if (signal.FailCondition == DailyChallengeFailCondition.MoveLimit)
                _dailyChallengeMoveLimit += signal.Amount;
            else
                _dailyChallengeRemainingSeconds += signal.Amount;

            _isDailyChallengeFinished = false;
            RefreshDailyChallengeProgress();
        }

        private void RefreshDailyChallengeProgress()
        {
            View.SetDailyChallengeProgress(
                _dailyChallengeService.GetPlayedDateText(),
                _dailyChallengePuzzle.FailCondition,
                _dailyChallengeMoveCount,
                _dailyChallengeMoveLimit,
                Math.Max(0, (int)Math.Ceiling(_dailyChallengeRemainingSeconds)));
        }
    }
}