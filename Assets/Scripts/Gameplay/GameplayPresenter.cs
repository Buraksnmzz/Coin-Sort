using System.Collections.Generic;
using Booster;
using Collectible;
using DailyReward;
using GameConfig;
using General;
using General.EventDispatcher;
using Lives;
using OutOfMoves;
using SavedData;
using Shop;
using UI.General;
using UI.Shop;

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
        private IBoosterService _boosterService;
        private IAdsService _adsService;
        private int _currentBoardIndex;
        private BoardState _levelStartSnapshot;
        private Slot _rentSlot;
        private RentSlotPresenter _rentSlotPresenter;
        private bool _showInitialOutOfMoves;

        protected override void OnInitialize()
        {
            _boardGenerationService = ServiceLocator.GetService<IBoardGenerationService>();
            _levelProgressService = ServiceLocator.GetService<ILevelProgressService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _dynamicDifficultyService = ServiceLocator.GetService<IDynamicDifficultyService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _livesService = ServiceLocator.GetService<ILivesService>();
            _boosterService = ServiceLocator.GetService<IBoosterService>();
            _adsService = ServiceLocator.GetService<IAdsService>();
            _currentBoardIndex = _levelProgressService.GetBoardIndex();

            View.NextBoardButtonClicked += OnNextBoardButtonClicked;
            View.PreviousBoardButtonClicked += OnPreviousBoardButtonClicked;
            View.AutoPlayButtonClicked += OnAutoPlayButtonClicked;
            View.StopAutoPlayButtonClicked += OnStopAutoPlayButtonClicked;
            View.DailyRewardButtonClicked += OnDailyRewardButtonClicked;
            View.LivesButtonClicked += OnLivesButtonClicked;
            View.GoldButtonClicked += OnGoldButtonClicked;
            View.LivesRefreshRequested += RefreshLives;
            View.InitialOutOfMovesDelayElapsed += OnInitialOutOfMovesDelayElapsed;
            View.CoinsCreated += OnCoinsCreated;
            View.HighestTierCoinsDestroyed += OnHighestTierCoinsDestroyed;
            View.BoardStateChanged += OnBoardStateChanged;
            View.BoosterButtonClicked += OnBoosterButtonClicked;
            View.LockedSlotClicked += OnLockedSlotClicked;
            View.RewardedCoinClicked += OnRewardedCoinClicked;
            _eventDispatcherService.AddListener<RestartLevelSignal>(OnRestartLevel);
            _eventDispatcherService.AddListener<ShuffleBoardSignal>(OnShuffleBoard);
            _eventDispatcherService.AddListener<CoinChangedSignal>(OnCoinChanged);
            _eventDispatcherService.AddListener<BoosterAmountChangedSignal>(OnBoosterAmountChanged);

            ShowBoard();
            _levelStartSnapshot = _levelProgressService.RestoreLevelStartBoardState(
                _boardGenerationService.CreateBoard(_currentBoardIndex, _levelProgressService.CurrentBoardLevel));
            RefreshLives();
            RefreshGold();

            if (!View.CanContinuePlaying())
            {
                _showInitialOutOfMoves = true;
            }
        }

        public override void ViewShown()
        {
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
            View.LivesButtonClicked -= OnLivesButtonClicked;
            View.GoldButtonClicked -= OnGoldButtonClicked;
            View.LivesRefreshRequested -= RefreshLives;
            View.InitialOutOfMovesDelayElapsed -= OnInitialOutOfMovesDelayElapsed;
            View.CoinsCreated -= OnCoinsCreated;
            View.HighestTierCoinsDestroyed -= OnHighestTierCoinsDestroyed;
            View.BoardStateChanged -= OnBoardStateChanged;
            View.BoosterButtonClicked -= OnBoosterButtonClicked;
            View.LockedSlotClicked -= OnLockedSlotClicked;
            View.RewardedCoinClicked -= OnRewardedCoinClicked;
            _eventDispatcherService.RemoveListener<RestartLevelSignal>(OnRestartLevel);
            _eventDispatcherService.RemoveListener<ShuffleBoardSignal>(OnShuffleBoard);
            _eventDispatcherService.RemoveListener<CoinChangedSignal>(OnCoinChanged);
            _eventDispatcherService.RemoveListener<BoosterAmountChangedSignal>(OnBoosterAmountChanged);
            base.Cleanup();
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
            if (!View.CanContinuePlaying())
                _uiService.ShowPopup<OutOfMovesPresenter>();
        }

        private void OnStopAutoPlayButtonClicked()
        {
            View.StopAutoPlay();
        }

        private void ShowBoard()
        {
            var generatedBoardState = _boardGenerationService.CreateBoard(_currentBoardIndex, _levelProgressService.CurrentBoardLevel);
            var boardState = _levelProgressService.RestoreBoardState(generatedBoardState);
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
            TryShowBoosterUnlockPopup();
            _dynamicDifficultyService.UpdateEasyPhase(boardState);
            _dynamicDifficultyService.BeginAttempt();
        }

        private void OnBoardStateChanged(BoardState boardState)
        {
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
            if (!_boosterService.TryUse(boosterType))
            {
                _uiService.ShowPopup<GetBoosterPresenter, BoosterType>(boosterType);
                return;
            }

            switch (boosterType)
            {
                case BoosterType.Shuffle:
                    View.ShuffleBoard();
                    break;
                case BoosterType.Hammer:
                    View.ActivateHammerBooster();
                    break;
                case BoosterType.Hand:
                    View.ActivateHandBooster();
                    break;
            }

            RefreshBoosterStates();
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
                _boosterService.GetAmount(BoosterType.Hand));
        }

        private void OnBoosterAmountChanged(BoosterAmountChangedSignal signal)
        {
            RefreshBoosterStates();
        }

        private void OnCoinsCreated(IReadOnlyList<int> tiers)
        {
            var levelCompleted = false;

            foreach (var tier in tiers)
            {
                levelCompleted |= _levelProgressService.RegisterCoinCreated(tier);
            }

            _dynamicDifficultyService.RegisterProgress(_levelProgressService.Progress);
            UpdateLevel(levelCompleted);

            if (!View.CanContinuePlaying())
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

        private void UpdateLevel(bool levelCompleted)
        {
            // if (levelCompleted)
            // {
            //     View.StopAutoPlay();
            // }

            var nextBoardIndex = _levelProgressService.GetBoardIndex();

            if (nextBoardIndex != _currentBoardIndex)
            {
                if (levelCompleted)
                {
                    _dynamicDifficultyService.RegisterWin(_currentBoardIndex);
                }

                _currentBoardIndex = nextBoardIndex;
                ShowBoard();

                if (levelCompleted)
                {
                    CaptureLevelStartSnapshot();
                    _levelProgressService.Flush();
                }

                return;
            }

            View.SetLevel(_levelProgressService.CurrentLevel, _levelProgressService.Progress);
            RefreshBoosterStates();

            if (levelCompleted)
            {
                _dynamicDifficultyService.RegisterWin(_currentBoardIndex);
                UpdateDealType();
                View.UnlockSlotsForLevel(_levelProgressService.CurrentBoardLevel);
                _dynamicDifficultyService.UpdateEasyPhase(View.GetCurrentBoardState());
                CaptureLevelStartSnapshot();
                _dynamicDifficultyService.BeginAttempt();
                TryShowBoosterUnlockPopup();
                _levelProgressService.Flush();
            }
        }

        private void OnRestartLevel(RestartLevelSignal signal)
        {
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
            View.SetLives(_livesService.CurrentLives, _livesService.NextLifeRegenerationRemainingSeconds);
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
            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            var shuffleCost = _savedDataService.GetModel<RemoteConfigModel>().shuffleCost;

            if (collectibleModel.TotalGolds <= shuffleCost)
            {
                return;
            }

            collectibleModel.TotalGolds -= shuffleCost;
            _savedDataService.SaveData(collectibleModel);
            _eventDispatcherService.Dispatch(new CoinChangedSignal());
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
                    coins));
            }

            return new BoardState(boardState.BoardIndex, slots);
        }
    }
}