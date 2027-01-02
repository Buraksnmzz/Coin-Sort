using System.Collections;
using System.Collections.Generic;
using Booster;
using DG.Tweening;
using GameConfig;
using General;
using SavedData;
using Sound;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay
{
    public class Board : MonoBehaviour
    {
        private const int MergeStackSize = 10;
        private const int HiddenGroupSize = 3;
        private const int MinimumRewardedStackSize = 7;
        private const int RewardedUnlockLevel = 5;
        private const float RewardedCooldownSeconds = 180f;
        private const float RewardedLifetimeSeconds = 20f;
        private const float RewardedSpawnScale = 3f;
        private const float HardDealHardness = 1f;
        private const float AutoMergeDealValue = 0.5f;
        private const int MaximumAutoMergeCandidates = 4;
        private const float ShuffleScaleDuration = 0.2f;
        private const float FanRotationDegrees = 360f;
        private const float OpeningCoinInterval = 0.1f;
        private const float OpeningCoinScaleDuration = 0.2f;
        private const float TransferCoinDelay = 0.025f;
        private const float MergePunchDelay = 0.05f;
        private const float MergeMoveDelay = 0.015f;
        private const float MergeMoveDuration = 0.4f;
        private const float MergePunchDuration = 0.15f;
        private const float MergeScaleDownDuration = 0.1f;
        private const float MergeScaleUpDuration = 0.2f;
        private const float MergedCoinLiftDistance = 24f;
        private const float MergedCoinLiftDuration = 0.18f;
        private const float MergedCoinSquashDuration = 0.14f;
        private const float MergedCoinReturnDuration = 0.2f;
        private const float MergedCoinLandingPunchScale = 0.16f;
        private const float MergedCoinLandingPunchDuration = 0.16f;
        private const float HighestTierRevealScale = 2.5f;
        private const float HighestTierRevealScaleUpDuration = 0.3f;
        private const float HighestTierRevealHoldDuration = 0.6f;
        private const float HighestTierRevealScaleDownDuration = 0.2f;
        private const float HighestTierRevealVerticalOffset = 60f;
        private const float SwapMoveDuration = 0.35f;
        private static readonly Vector3 MergePunchScale = new Vector3(0.2f, 0.2f, 0f);
        private static readonly Vector3 MergedCoinSquashScale = new Vector3(1.14f, 0.88f, 1f);

        private enum AutoPlayDealMode
        {
            Normal,
            Easy,
            Basic,
            Hard,
            AutoMerge
        }

        private enum BoosterMode
        {
            None,
            Hammer,
            Hand,
            Swap
        }

        [SerializeField] private Slot[] slots;
        [SerializeField] private BoardConfig boardConfig;
        [SerializeField] private CoinBase coinPrefab;
        [SerializeField] private CoinSpriteConfig coinSpriteConfig;
        [SerializeField] private Transform selectedCoinParent;
        [SerializeField] private ParticleSystem highestTierRevealParticle;
        [SerializeField] private RectTransform dealCoinSpawnPoint;
        [SerializeField] private RectTransform rewardedCoinSpawnPoint;
        private readonly float _rewardedCoinScaleUpDuration = 0.4f;
        private readonly float _rewardedCoinMoveDuration = 0.6f;
        [SerializeField] private XpFlyAnimator xpFlyAnimator;
        [SerializeField] private int slotCapacity = 10;
        [SerializeField] private AutoPlayDealMode autoPlayDealMode;
        private readonly float _selectionSquashDuration = 0.1f;
        private readonly float _selectionStretchDuration = 0.25f;
        private readonly float _selectionAnimationDuration = 0.4f;
        private readonly float _selectionSettleDuration = 0.1f;
        private readonly float _selectionCoinLiftDelay = 0.02f;
        private readonly Vector2 _selectionSquashScale = new Vector2(1.16f, 0.9f);
        private readonly Vector2 _selectionStretchScale = new Vector2(0.86f, 1.16f);
        private readonly float _selectionLiftOffset = 5f;
        private readonly float _transferAnimationDuration = 0.4f;

        private readonly List<CoinBase> _selectedCoins = new List<CoinBase>();
        private readonly List<DealtCoin> _dealtCoins = new List<DealtCoin>();
        private readonly List<DealtCoin> _returningShuffleCoins = new List<DealtCoin>();
        private readonly List<CoinBase> _rewardedSpawnCoins = new List<CoinBase>();
        private readonly Dictionary<Slot, Sequence> _slotAnimations = new Dictionary<Slot, Sequence>();
        private readonly Dictionary<Slot, Sequence> _returnAnimations = new Dictionary<Slot, Sequence>();
        private readonly Dictionary<Slot, List<CoinBase>> _transferringCoins = new Dictionary<Slot, List<CoinBase>>();
        private readonly Dictionary<Slot, List<CoinState>> _mergingCoinStates = new Dictionary<Slot, List<CoinState>>();
        private readonly List<int> _pendingCreatedTiers = new List<int>();
        private readonly HashSet<int> _completedObstacleUnlockLevels = new HashSet<int>();
        private readonly ObstacleDealPlanner _obstacleDealPlanner = new ObstacleDealPlanner();
        private BoardState _boardState;
        private Slot _selectedSlot;
        private Sequence _selectionAnimation;
        private Sequence _dealAnimation;
        private Sequence _shuffleAnimation;
        private System.Action _resetShuffleFan;
        private Sequence _rewardedSpawnAnimation;
        private Sequence _highestTierRevealAnimation;
        private CoinBase _highestTierRevealCoin;
        private bool _isBoardAnimating;
        private bool _hasPendingCoinOperations;
        private bool _shouldSpawnRewardedPack;
        private bool _usesEasyDeal;
        private Coroutine _autoPlayCoroutine;
        private int _currentMaxTier;
        private int _obstacleDealLevel;
        private int _obstacleDealCount;
        private float _previousTimeScale;
        private bool _usesDynamicDifficultyDeal;
        private HardnessDealConfig _dynamicDifficultyDealConfig;
        private float _dynamicDifficultyValue;
        private BoosterMode _boosterMode;
        private int _rentedSlotIndex = -1;
        private float _rentalRemainingSeconds;
        private bool _skipRentalFrame;
        private Slot _rewardedSlot;
        private int _rewardedPackSize;
        private float _rewardedSpawnTime = float.NegativeInfinity;
        private float _rewardedRemainingSeconds;
        private int _rewardedCoinLevel;
        private bool _rewardedClaimPending;
        private bool _isDailyChallenge;
        private IHapticService _hapticService;
        private ISoundService _soundService;

        public event System.Action<IReadOnlyList<int>> CoinsCreated;
        public event System.Action<BoosterType> BoosterApplied;
        public event System.Action<Slot> HammerTargetSelected;
        public event System.Action<int, int> HighestTierCoinsDestroyed;
        public event System.Action<BoardState> BoardStateChanged;
        public event System.Action<int, float> RentalTimeChanged;
        public event System.Action<DealStrategyType> DealExecuted;
        public event System.Action<SlotState, Slot> LockedSlotClicked;
        public event System.Action RewardedCoinClicked;
        public event System.Action XpFlightStarted;
        public event System.Action FirstXpIconReachedTarget;
        public event System.Action DailyChallengeSlotClicked;
        public event System.Action<bool> DailyChallengeMoveCompleted;
        public event System.Action<bool> CoinStackSelectionChanged;
        public event System.Action<Slot> SlotSelected;
        public event System.Action<Slot, Slot> SlotMoveStarted;
        public event System.Action<Slot, Slot> SlotMoveCompleted;

        public int HighestTier => GetHighestTier();

        private void Awake()
        {
            _hapticService = ServiceLocator.GetService<IHapticService>();
            _soundService = ServiceLocator.GetService<ISoundService>();
            highestTierRevealParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        

        public Sequence CreateOpeningCoinSequence()
        {
            var sequence = DOTween.Sequence().SetLink(gameObject);
            foreach (var slot in slots)
            {
                if (!slot.gameObject.activeSelf)
                {
                    continue;
                }

                for (var index = 0; index < slot.CoinCount; index++)
                {
                    var coin = slot.GetCoin(index).transform;
                    coin.localScale = Vector3.zero;
                    sequence.Insert(index * OpeningCoinInterval,
                        coin.DOScale(Vector3.one, OpeningCoinScaleDuration).SetEase(Ease.OutBack));
                }
            }

            return sequence;
        }

        public void RefreshCoinLayouts()
        {
            foreach (var slot in slots)
            {
                if (slot.gameObject.activeSelf)
                {
                    slot.RefreshCoinLayout();
                }
            }
        }

        private bool IsAnimating => _isBoardAnimating || _selectionAnimation != null || _slotAnimations.Count > 0 ||
                                    _returnAnimations.Count > 0;

        private void Update()
        {
            UpdateRental();
            if (_rewardedSlot == null || _rewardedClaimPending)
            {
                return;
            }

            _rewardedRemainingSeconds -= Time.deltaTime;
            if (_rewardedRemainingSeconds <= 0f)
            {
                RemoveRewardedPack();
                BoardStateChanged?.Invoke(CreateBoardState());
                return;
            }

            _rewardedSlot.GetCoin(_rewardedSlot.CoinCount - 1)
                .SetRewardedTimeRemaining(_rewardedRemainingSeconds / RewardedLifetimeSeconds);
        }

        public void SetRewardedCoinLevel(int level)
        {
            _rewardedCoinLevel = level;
        }

        public void CancelRewardedCoinClaim()
        {
            _rewardedClaimPending = false;
        }

        public void ClaimRewardedCoin()
        {
            var slot = _rewardedSlot;
            var createdTiers = new List<int>(_rewardedPackSize);
            _rewardedClaimPending = false;
            _rewardedSlot = null;
            for (var index = slot.CoinCount - _rewardedPackSize; index < slot.CoinCount; index++)
            {
                var coin = slot.GetCoin(index);
                coin.UnwrapRewarded();
                createdTiers.Add(coin.Tier);
            }
            _rewardedPackSize = 0;

            TryMergeTargetStack(slot, upgradedTiers =>
            {
                createdTiers.AddRange(upgradedTiers);
                CompleteCoinOperation(createdTiers);
            });
        }

        public void StartAutoPlay()
        {
            if (_autoPlayCoroutine != null)
            {
                return;
            }

            if (_selectedSlot != null)
            {
                ReturnSelectedCoins();
            }

            _previousTimeScale = Time.timeScale;
            Time.timeScale = 20f;
            _autoPlayCoroutine = StartCoroutine(AutoPlay());
        }

        public void StopAutoPlay()
        {
            if (_autoPlayCoroutine == null)
            {
                return;
            }

            StopCoroutine(_autoPlayCoroutine);
            _autoPlayCoroutine = null;
            Time.timeScale = _previousTimeScale;
        }

        public void Initialize(BoardState boardState)
        {
            CancelDealAnimation();
            CancelShuffleAnimation();
            CancelRewardedSpawnAnimation();
            CancelSlotAnimations();
            CancelHighestTierRevealAnimation();
            _rentedSlotIndex = -1;
            _rentalRemainingSeconds = 0f;
            _rewardedSlot = null;
            _rewardedPackSize = 0;
            _rewardedClaimPending = false;
            ResetSelection();
            _isBoardAnimating = false;
            _boardState = boardState;
            _currentMaxTier = 0;
            _obstacleDealLevel = 0;
            _obstacleDealCount = 0;

            for (var slotIndex = 0; slotIndex < slots.Length; slotIndex++)
            {
                var slot = slots[slotIndex];
                var isActiveSlot = slotIndex < boardState.Slots.Count;
                slot.gameObject.SetActive(isActiveSlot);
                if (!isActiveSlot)
                {
                    continue;
                }

                var slotState = boardState.Slots[slotIndex];

                slot.Clicked -= OnSlotClicked;
                slot.Clicked += OnSlotClicked;
                slot.Initialize(slotState);
                if (slotState.Type == SlotType.Rented)
                {
                    _rentedSlotIndex = slotIndex;
                    _rentalRemainingSeconds = slotState.RentalRemainingSeconds;
                }

                foreach (var coinState in slotState.Coins)
                {
                    var coin = slot.CreateCoin(coinPrefab);
                    coin.Initialize(coinState, coinSpriteConfig);
                }

                slot.RefreshIcedCountdownVisibility();

                if (slot.CoinCount > 0 && slot.GetCoin(slot.CoinCount - 1).Type == CoinType.Rewarded)
                {
                    _rewardedSlot = slot;
                    for (var index = slot.CoinCount - 1;
                         index >= 0 && slot.GetCoin(index).Type == CoinType.Rewarded;
                         index--)
                    {
                        _rewardedPackSize++;
                    }
                    slot.GetCoin(slot.CoinCount - 1).SetRewardedVisual(true);
                    _rewardedRemainingSeconds = RewardedLifetimeSeconds;
                }
            }

            if (_isDailyChallenge)
            {
                foreach (var slot in slots)
                {
                    if (slot.gameObject.activeSelf)
                    {
                        RevealTopHiddenCoins(slot);
                    }
                }
            }

            UpdateRetiredCoins();
            BoardStateChanged?.Invoke(CreateBoardState());
        }

        public void SetDailyChallengeMode(bool isDailyChallenge)
        {
            _isDailyChallenge = isDailyChallenge;
        }

        private void OnDestroy()
        {
            CancelDealAnimation();
            CancelShuffleAnimation();
            CancelSlotAnimations();
            CancelHighestTierRevealAnimation();
            StopAutoPlay();

            foreach (var slot in slots)
            {
                slot.Clicked -= OnSlotClicked;
            }
        }

        private void OnSlotClicked(Slot slot)
        {
            if (_isDailyChallenge)
            {
                DailyChallengeSlotClicked?.Invoke();
            }

            if (_rewardedClaimPending || _isBoardAnimating || _slotAnimations.ContainsKey(slot))
            {
                return;
            }

            if (!slot.IsUnlocked)
            {
                var ignoreLockedSlotClick = slot.IsCompleted || _selectionAnimation != null;
                if (_selectedSlot != null)
                {
                    ReturnSelectedCoins();
                }

                if (ignoreLockedSlotClick)
                {
                    return;
                }

                var slotIndex = System.Array.IndexOf(slots, slot);
                var slotState = _boardState.Slots[slotIndex];
                if (slotState.Type == SlotType.Unlockable || slotState.Type == SlotType.Rentable)
                {
                    LockedSlotClicked?.Invoke(slotState, slot);
                }
                return;
            }

            CompleteReturnAnimation(slot);

            if (_boosterMode == BoosterMode.Hammer)
            {
                SelectHammerTarget(slot);
                return;
            }

            if (_boosterMode == BoosterMode.Swap)
            {
                ReverseSlotCoins(slot);
                return;
            }

            if (slot == _rewardedSlot && _selectedSlot == null)
            {
                if (!_rewardedClaimPending)
                {
                    _rewardedClaimPending = true;
                    RewardedCoinClicked?.Invoke();
                }
                return;
            }

            if (_selectedSlot == null)
            {
                SelectTopStack(slot);
                if (_selectedSlot == slot)
                {
                    CoinStackSelectionChanged?.Invoke(true);
                    SlotSelected?.Invoke(slot);
                }
                return;
            }

            if (_selectedSlot == slot || (slot != _rewardedSlot &&
                (slot.CoinCount >= slotCapacity ||
                 HasUntransformedRainbowOnTop(slot) ||
                 (!CanTransferTo(slot) && _boosterMode != BoosterMode.Hand))))
            {
                ReturnSelectedCoins();
                return;
            }

            if (_boosterMode == BoosterMode.Hand)
            {
                BoosterApplied?.Invoke(BoosterType.Hand);
            }

            CompleteSelectionAnimation();
            if (slot == _rewardedSlot)
            {
                RemoveRewardedPack();
            }
            SlotMoveStarted?.Invoke(_selectedSlot, slot);
            TransferSelectedCoins(slot);
        }

        public Slot GetSlot(int index)
        {
            return slots[index];
        }

        public void ActivateHammerBooster()
        {
            if (IsAnimating)
            {
                return;
            }

            StopAutoPlay();
            ResetSelection();
            _boosterMode = BoosterMode.Hammer;
        }

        public void ActivateHandBooster()
        {
            if (IsAnimating)
            {
                return;
            }

            StopAutoPlay();
            ResetSelection();
            _boosterMode = BoosterMode.Hand;
        }

        public void ActivateSwapBooster()
        {
            if (IsAnimating)
            {
                return;
            }

            StopAutoPlay();
            ResetSelection();
            _boosterMode = BoosterMode.Swap;
        }

        public void CancelActiveBooster()
        {
            ResetSelection();
            _boosterMode = BoosterMode.None;
        }

        private void ReverseSlotCoins(Slot slot)
        {
            if (slot.CoinCount < 2)
            {
                return;
            }

            var coins = new List<CoinBase>(slot.CoinCount);
            var sourcePositions = new List<Vector3>(slot.CoinCount);

            for (var coinIndex = slot.CoinCount - 1; coinIndex >= 0; coinIndex--)
            {
                var coin = slot.GetCoin(coinIndex);
                coins.Add(coin);
                sourcePositions.Add(coin.transform.position);
            }

            for (var coinIndex = 0; coinIndex < coins.Count; coinIndex++)
                coins[coinIndex].transform.SetSiblingIndex(coinIndex);

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
            var targetPositions = new List<Vector3>(coins.Count);

            foreach (var coin in coins)
                targetPositions.Add(coin.transform.position);

            for (var coinIndex = 0; coinIndex < coins.Count; coinIndex++)
            {
                var coin = coins[coinIndex];
                coin.transform.SetParent(selectedCoinParent, true);
                coin.SetIgnoredByLayout(true);
                coin.transform.position = sourcePositions[coinIndex];
            }

            _isBoardAnimating = true;
            _boosterMode = BoosterMode.None;
            var sequence = DOTween.Sequence();

            for (var coinIndex = 0; coinIndex < coins.Count; coinIndex++)
            {
                sequence.Join(coins[coinIndex].MoveStraightTo(targetPositions[coinIndex], SwapMoveDuration)
                    .SetEase(Ease.InOutCubic));
            }

            sequence.OnComplete(() =>
            {
                for (var coinIndex = 0; coinIndex < coins.Count; coinIndex++)
                {
                    var coin = coins[coinIndex];
                    coin.transform.SetParent(slot.GetNextCoinParent(), true);
                    coin.transform.SetSiblingIndex(coinIndex);
                    coin.SetIgnoredByLayout(false);
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
                RevealTopHiddenCoins(slot);
                slot.RefreshIcedCountdownVisibility();
                UpdateRetiredCoins();
                _isBoardAnimating = false;
                BoardStateChanged?.Invoke(CreateBoardState());
            });
        }

        private IEnumerator AutoPlay()
        {
            while (true)
            {
                while (IsAnimating)
                {
                    yield return null;
                }

                var moves = GetAvailableAutoPlayMoves();

                if (moves.Count == 0)
                {
                    if (_isDailyChallenge)
                    {
                        StopAutoPlay();
                        yield break;
                    }

                    DealForAutoPlay();

                    if (!CanContinuePlaying())
                    {
                        StopAutoPlay();
                        yield break;
                    }

                    yield return new WaitForSecondsRealtime(0.1f);
                    continue;
                }

                var move = moves[Random.Range(0, moves.Count)];
                OnSlotClicked(move.SourceSlot);

                while (IsAnimating)
                {
                    yield return null;
                }

                if (_selectedSlot == move.SourceSlot)
                {
                    OnSlotClicked(move.TargetSlot);
                }

                while (IsAnimating)
                {
                    yield return null;
                }
            }
        }

        private void DealForAutoPlay()
        {
            switch (autoPlayDealMode)
            {
                case AutoPlayDealMode.Normal:
                    Deal();
                    break;
                case AutoPlayDealMode.Easy:
                    DealEasy();
                    break;
                case AutoPlayDealMode.Basic:
                    DealBasic();
                    break;
                case AutoPlayDealMode.Hard:
                    DealHard();
                    break;
                case AutoPlayDealMode.AutoMerge:
                    DealAutoMerge();
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException();
            }
        }

        private void SelectTopStack(Slot slot)
        {
            if (slot.CoinCount == 0)
            {
                return;
            }

            var topCoin = slot.GetCoin(slot.CoinCount - 1);
            if (topCoin.Type == CoinType.Rewarded)
            {
                return;
            }
            if (topCoin.Type == CoinType.Iced)
            {
                return;
            }

            _selectedSlot = slot;

            if (topCoin.Type == CoinType.Sticky)
            {
                AddStickyGroup(slot, topCoin);
                MoveSelectedCoinsToOverlay();
                AnimateSelectedCoins(Vector3.up * _selectionLiftOffset, _selectionAnimationDuration);
                return;
            }

            if (topCoin.Type == CoinType.Rainbow)
            {
                _selectedCoins.Add(topCoin);
                MoveSelectedCoinsToOverlay();
                AnimateSelectedCoins(Vector3.up * _selectionLiftOffset, _selectionAnimationDuration);
                return;
            }

            for (var coinIndex = slot.CoinCount - 1; coinIndex >= 0; coinIndex--)
            {
                var coin = slot.GetCoin(coinIndex);

                if (coin.Type != CoinType.Standard || coin.Tier != topCoin.Tier)
                {
                    break;
                }

                _selectedCoins.Add(coin);
            }

            _selectedCoins.Reverse();
            MoveSelectedCoinsToOverlay();
            AnimateSelectedCoins(Vector3.up * _selectionLiftOffset, _selectionAnimationDuration);
        }

        private bool CanTransferTo(Slot targetSlot)
        {
            if (HasUntransformedRainbowOnTop(targetSlot))
            {
                return false;
            }

            if (_selectedCoins[0].Type == CoinType.Sticky)
            {
                return targetSlot.CoinCount + _selectedCoins.Count <= slotCapacity &&
                       (targetSlot.CoinCount == 0 ||
                        targetSlot.GetCoin(targetSlot.CoinCount - 1).Tier == _selectedCoins[0].Tier);
            }

            return targetSlot.CoinCount < slotCapacity &&
                   (_selectedCoins[0].Type == CoinType.Rainbow ||
                   targetSlot.CoinCount == 0 ||
                   targetSlot.GetCoin(targetSlot.CoinCount - 1).Tier == _selectedCoins[0].Tier);
        }

        private static bool HasUntransformedRainbowOnTop(Slot slot)
        {
            return slot.CoinCount > 0 &&
                   slot.GetCoin(slot.CoinCount - 1).Type == CoinType.Rainbow;
        }

        private List<AutoPlayMove> GetAvailableAutoPlayMoves()
        {
            var moves = new List<AutoPlayMove>();

            foreach (var sourceSlot in slots)
            {
                if (!sourceSlot.IsUnlocked || sourceSlot.CoinCount == 0 || sourceSlot == _rewardedSlot)
                {
                    continue;
                }

                var sourceTopTier = sourceSlot.GetCoin(sourceSlot.CoinCount - 1).Tier;
                if (sourceSlot.GetCoin(sourceSlot.CoinCount - 1).Type == CoinType.Iced)
                {
                    continue;
                }
                var movesEntireStack = GetTopStackCount(sourceSlot) == sourceSlot.CoinCount;

                foreach (var targetSlot in slots)
                {
                    if (sourceSlot == targetSlot || !targetSlot.IsUnlocked ||
                        ((targetSlot.CoinCount >= slotCapacity || HasUntransformedRainbowOnTop(targetSlot)) &&
                         targetSlot != _rewardedSlot))
                    {
                        continue;
                    }

                    if (targetSlot.CoinCount == 0 && movesEntireStack)
                    {
                        continue;
                    }

                    if (sourceSlot.GetCoin(sourceSlot.CoinCount - 1).Type == CoinType.Sticky && targetSlot.CoinCount == 0)
                    {
                        continue;
                    }

                    if (targetSlot == _rewardedSlot ||
                        sourceSlot.GetCoin(sourceSlot.CoinCount - 1).Type == CoinType.Rainbow ||
                        targetSlot.CoinCount == 0 ||
                        targetSlot.GetCoin(targetSlot.CoinCount - 1).Tier == sourceTopTier)
                    {
                        moves.Add(new AutoPlayMove(sourceSlot, targetSlot));
                    }
                }
            }

            return moves;
        }

        private void ReturnSelectedCoins()
        {
            CompleteSelectionAnimation();
            var targetSlot = _selectedSlot;
            var coins = new List<CoinBase>(_selectedCoins);
            var currentPositions = new List<Vector3>(_selectedCoins.Count);

            foreach (var coin in _selectedCoins)
            {
                currentPositions.Add(coin.transform.position);
                coin.transform.SetParent(_selectedSlot.GetNextCoinParent(), true);
                coin.SetIgnoredByLayout(false);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_selectedSlot.GetNextCoinParent());

            var targetPositions = new List<Vector3>(_selectedCoins.Count);

            foreach (var coin in _selectedCoins)
            {
                targetPositions.Add(coin.transform.position);
            }

            for (var coinIndex = 0; coinIndex < _selectedCoins.Count; coinIndex++)
            {
                var coin = _selectedCoins[coinIndex];
                coin.transform.SetParent(selectedCoinParent, true);
                coin.SetIgnoredByLayout(true);
                coin.transform.position = currentPositions[coinIndex];
            }

            var sequence = DOTween.Sequence();
            _slotAnimations.Add(targetSlot, sequence);

            for (var coinIndex = 0; coinIndex < _selectedCoins.Count; coinIndex++)
            {
                sequence.Join(_selectedCoins[coinIndex].MoveStraightTo(targetPositions[coinIndex], _selectionAnimationDuration * 0.6f)
                    .SetEase(Ease.OutCubic));
            }

            _selectedCoins.Clear();
            _selectedSlot = null;
            CoinStackSelectionChanged?.Invoke(false);
            _boosterMode = BoosterMode.None;

            sequence.OnComplete(() =>
            {
                foreach (var coin in coins)
                {
                    coin.transform.SetParent(targetSlot.GetNextCoinParent(), true);
                    coin.SetIgnoredByLayout(false);
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)targetSlot.GetNextCoinParent());
                _slotAnimations.Remove(targetSlot);
                TryMergeTargetStack(targetSlot, upgradedTiers =>
                {
                    if (upgradedTiers.Count == 0)
                    {
                        TryFlushCoinOperations();
                        return;
                    }

                    CompleteCoinOperation(upgradedTiers);
                });
            });
        }

        private void MoveSelectedCoinsToOverlay()
        {
            foreach (var coin in _selectedCoins)
            {
                coin.transform.SetParent(selectedCoinParent, true);
                coin.SetIgnoredByLayout(true);
            }
        }

        private void TransferSelectedCoins(Slot targetSlot)
        {
            var sourceSlot = _selectedSlot;
            var transferCount = Mathf.Min(_selectedCoins.Count, slotCapacity - targetSlot.CoinCount);
            var transferStartIndex = _selectedCoins.Count - transferCount;
            var transferredCoins = _selectedCoins.GetRange(transferStartIndex, transferCount);
            var remainingCoins = _selectedCoins.GetRange(0, transferStartIndex);
            var targetTopTier = targetSlot.CoinCount > 0 ? targetSlot.GetCoin(targetSlot.CoinCount - 1).Tier : 0;
            var sequence = AnimateTransfer(targetSlot, transferredCoins);

            var remainingCoinPositions = new List<Vector3>(remainingCoins.Count);
            var remainingSourcePositions = new List<Vector3>(remainingCoins.Count);

            foreach (var coin in remainingCoins)
            {
                remainingSourcePositions.Add(coin.transform.position);
                coin.transform.SetParent(sourceSlot.GetNextCoinParent(), true);
                coin.SetIgnoredByLayout(false);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)sourceSlot.GetNextCoinParent());

            for (var coinIndex = 0; coinIndex < remainingCoins.Count; coinIndex++)
            {
                var coin = remainingCoins[coinIndex];
                remainingCoinPositions.Add(coin.transform.position);
                coin.transform.SetParent(selectedCoinParent, true);
                coin.SetIgnoredByLayout(true);
                coin.transform.position = remainingSourcePositions[coinIndex];
            }

            _selectedCoins.Clear();
            _selectedSlot = null;
            CoinStackSelectionChanged?.Invoke(false);
            _boosterMode = BoosterMode.None;
            _soundService.PlaySound(ClipName.CoinMove);

            if (remainingCoins.Count > 0)
            {
                var returnSequence = DOTween.Sequence();
                _returnAnimations.Add(sourceSlot, returnSequence);

                for (var coinIndex = 0; coinIndex < remainingCoins.Count; coinIndex++)
                {
                    returnSequence.Join(remainingCoins[coinIndex]
                        .MoveStraightTo(remainingCoinPositions[coinIndex], _transferAnimationDuration));
                }

                returnSequence.OnComplete(() =>
                {
                    foreach (var coin in remainingCoins)
                    {
                        coin.transform.SetParent(sourceSlot.GetNextCoinParent(), true);
                        coin.SetIgnoredByLayout(false);
                    }

                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)sourceSlot.GetNextCoinParent());
                    _returnAnimations.Remove(sourceSlot);
                    TryFlushCoinOperations();
                });
            }

            sequence.OnComplete(() =>
            {
                var createdTiers = new List<int>();

                FinishTransfer(targetSlot, transferredCoins);

                if (targetTopTier > 0)
                {
                    foreach (var coin in transferredCoins)
                    {
                        if (coin.Type == CoinType.Rainbow)
                        {
                            coin.TransformRainbow(targetTopTier, coinSpriteConfig);
                            createdTiers.Add(targetTopTier);
                        }
                    }
                }

                ConvertStickyGroupWhenMergeReady(targetSlot, transferredCoins);
                RevealTopHiddenCoins(targetSlot);
                RevealTopHiddenCoins(sourceSlot);
                if (_isDailyChallenge)
                {
                    if (IsDailyChallengeSlotCompleted(targetSlot))
                    {
                        targetSlot.Complete();
                        _soundService.PlaySound(ClipName.SlotUnlock);
                        UpdateSlotType(
                            System.Array.IndexOf(slots, targetSlot),
                            SlotType.Completed,
                            0);
                    }

                    var solved = IsDailyChallengeSolved();
                    DailyChallengeMoveCompleted?.Invoke(solved);
                    if (solved)
                    {
                        CompleteCoinOperation(createdTiers);
                        return;
                    }

                    CompleteCoinOperation(createdTiers);
                    return;
                }

                TryMergeTargetStack(targetSlot, upgradedTiers =>
                {
                    createdTiers.AddRange(upgradedTiers);
                    CompleteCoinOperation(createdTiers, true);
                    SlotMoveCompleted?.Invoke(sourceSlot, targetSlot);
                });
            });
        }

        private void SelectHammerTarget(Slot slot)
        {
            if (slot.CoinCount == 0)
            {
                return;
            }

            _isBoardAnimating = true;
            _boosterMode = BoosterMode.None;
            BoosterApplied?.Invoke(BoosterType.Hammer);
            HammerTargetSelected?.Invoke(slot);
        }

        public void DestroySlotCoinsWithHammer(Slot slot)
        {
            var highestTier = GetHighestTier();
            var destroyedHighestTierCoinCount = 0;
            var coins = new List<CoinBase>(slot.CoinCount);

            for (var coinIndex = 0; coinIndex < slot.CoinCount; coinIndex++)
            {
                var coin = slot.GetCoin(coinIndex);
                destroyedHighestTierCoinCount += coin.Tier == highestTier ? 1 : 0;
                coins.Add(coin);
            }

            var sequence = DOTween.Sequence();

            foreach (var coin in coins)
            {
                sequence.Join(coin.transform.DOScale(Vector3.zero, ShuffleScaleDuration));
            }

            sequence.OnComplete(() =>
            {
                if (slot == _rewardedSlot)
                {
                    _rewardedSlot = null;
                    _rewardedClaimPending = false;
                }
                foreach (var coin in coins)
                {
                    coin.gameObject.SetActive(false);
                    Destroy(coin.gameObject);
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
                UpdateRetiredCoins();
                BoardStateChanged?.Invoke(CreateBoardState());

                if (destroyedHighestTierCoinCount > 0)
                {
                    HighestTierCoinsDestroyed?.Invoke(highestTier, destroyedHighestTierCoinCount);
                }
            });
        }

        public void CompleteHammerAnimation()
        {
            _isBoardAnimating = false;
        }

        private void TryMergeTargetStack(Slot targetSlot, System.Action<List<int>> onComplete)
        {
            if (GetMergeableTopCount(targetSlot) != MergeStackSize)
            {
                onComplete(new List<int>());
                return;
            }

            var upgradedTier = targetSlot.GetCoin(targetSlot.CoinCount - 1).Tier + 1;
            MergeTargetStack(targetSlot, upgradedTier, upgradedTier > GetHighestTier(), onComplete);
        }

        private void MergeTargetStack(Slot targetSlot, int upgradedTier, bool createsNewHighestTier,
            System.Action<List<int>> onComplete)
        {
            var upgradedCoinCount = createsNewHighestTier ? 1 : 2;
            var coins = new List<CoinBase>(targetSlot.CoinCount);
            var coinStates = new List<CoinState>(targetSlot.CoinCount);
            _soundService.PlaySound(ClipName.MergeStart);
            targetSlot.PlayMergeParticle();

            for (var coinIndex = 0; coinIndex < targetSlot.CoinCount; coinIndex++)
            {
                var coin = targetSlot.GetCoin(coinIndex);
                coin.SetIgnoredByLayout(true);
                coins.Add(coin);
                coinStates.Add(new CoinState(coin.Tier, coin.Type, coin.IsHiddenGroupCenter,
                    coin.ObstacleGroupId, coin.IcedCountdown));
            }

            var mergingCoin = coins[coins.Count - 1];
            var targetPosition = coins[0].transform.localPosition;
            var targetWorldPosition = coins[0].transform.position;
            var liftedWorldPosition = targetSlot.GetNextCoinParent()
                .TransformPoint(targetPosition + Vector3.up * MergedCoinLiftDistance);
            mergingCoin.transform.SetParent(selectedCoinParent, true);
            var mergingCoinSquashScale = Vector3.Scale(
                mergingCoin.transform.localScale,
                MergedCoinSquashScale);
            var sequence = DOTween.Sequence();
            _slotAnimations.Add(targetSlot, sequence);
            _mergingCoinStates.Add(targetSlot, coinStates);
            var moveStartOffset = Mathf.Max(0f, (coins.Count - 1) * (MergePunchDelay - MergeMoveDelay)) +
                                  Mathf.Max(0f, MergePunchDuration - MergeMoveDuration);

            for (var coinIndex = 0; coinIndex < coins.Count; coinIndex++)
            {
                var coin = coins[coinIndex];
                var punchStartTime = coinIndex * MergePunchDelay;
                var moveStartTime = moveStartOffset + coinIndex * MergeMoveDelay;
                var punchScale = Vector3.Scale(coin.transform.localScale, MergePunchScale);
                sequence.Insert(punchStartTime, coin.transform.DOPunchScale(punchScale, MergePunchDuration, 1));
                sequence.InsertCallback(moveStartTime, _hapticService.HapticMin);

                if (coin == mergingCoin)
                {
                    sequence.Insert(moveStartTime, coin.transform.DOMove(targetWorldPosition, MergeMoveDuration)
                        .SetEase(Ease.InBack));
                    sequence.Insert(moveStartTime + MergeMoveDuration,
                        coin.transform.DOMove(liftedWorldPosition, MergedCoinLiftDuration)
                            .SetEase(Ease.OutCubic));
                    sequence.Insert(moveStartTime + MergeMoveDuration + MergedCoinLiftDuration,
                        coin.transform.DOScale(mergingCoinSquashScale, MergedCoinSquashDuration)
                            .SetEase(Ease.OutCubic));
                    continue;
                }

                var shouldPlayMergingSound = (coinIndex + 1) % 2 == 0;
                sequence.Insert(moveStartTime, coin.transform.DOLocalMove(targetPosition, MergeMoveDuration)
                    .SetEase(Ease.InBack));
                sequence.Insert(moveStartTime + MergeMoveDuration,
                    coin.transform.DOScale(Vector3.zero, MergeScaleDownDuration).SetEase(Ease.InSine)
                        .OnComplete(() =>
                        {
                            if (shouldPlayMergingSound)
                            {
                                _soundService.PlaySound(ClipName.MergingProcess);
                            }

                            coin.transform.SetParent(null, false);
                            Destroy(coin.gameObject);
                        }));
            }

            sequence.OnComplete(() =>
            {
                targetSlot.PlayMergedCoinParticle(mergingCoin.transform.position);
                _soundService.PlaySound(ClipName.MergingProcess);
                mergingCoin.gameObject.SetActive(false);
                mergingCoin.transform.SetParent(null, false);
                Destroy(mergingCoin.gameObject);
                CreateMergedCoins(
                    targetSlot,
                    upgradedTier,
                    upgradedCoinCount,
                    liftedWorldPosition,
                    createsNewHighestTier,
                    onComplete);
            });
        }

        private void CreateMergedCoins(Slot targetSlot, int upgradedTier, int upgradedCoinCount,
            Vector3 spawnPosition,
            bool createsNewHighestTier,
            System.Action<List<int>> onComplete)
        {
            var upgradedCoins = new List<CoinBase>(upgradedCoinCount);
            var targetPositions = new List<Vector3>(upgradedCoinCount);
            var originalScales = new List<Vector3>(upgradedCoinCount);
            var siblingIndices = new List<int>(upgradedCoinCount);
            var upgradedTiers = new List<int>(upgradedCoinCount);

            for (var coinIndex = 0; coinIndex < upgradedCoinCount; coinIndex++)
            {
                var coin = targetSlot.CreateCoin(coinPrefab);
                coin.Initialize(new CoinState(upgradedTier, CoinType.Standard), coinSpriteConfig);
                upgradedCoins.Add(coin);
                upgradedTiers.Add(upgradedTier);
            }

            _soundService.PlaySound(ClipName.Merged);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)targetSlot.GetNextCoinParent());

            for (var coinIndex = 0; coinIndex < upgradedCoins.Count; coinIndex++)
            {
                var coin = upgradedCoins[coinIndex];
                targetPositions.Add(coin.transform.position);
                siblingIndices.Add(coin.transform.GetSiblingIndex());
                coin.SetIgnoredByLayout(true);
                coin.transform.SetParent(selectedCoinParent, true);
                originalScales.Add(coin.transform.localScale);
                coin.transform.position = spawnPosition;
                coin.transform.localScale = Vector3.zero;
            }

            if (createsNewHighestTier)
            {
                _hapticService.HapticLow();
                PlayHighestTierReveal(upgradedCoins[0], upgradedTier);
            }
            else
            {
                _hapticService.HapticMin();
            }

            _mergingCoinStates.Remove(targetSlot);
            var sequence = DOTween.Sequence();
            _slotAnimations[targetSlot] = sequence;

            for (var coinIndex = 0; coinIndex < upgradedCoins.Count; coinIndex++)
            {
                AddMergedCoinAnimation(
                    sequence,
                    upgradedCoins[coinIndex],
                    targetPositions[coinIndex],
                    originalScales[coinIndex]);
            }

            sequence.OnComplete(() =>
            {
                for (var coinIndex = 0; coinIndex < upgradedCoins.Count; coinIndex++)
                {
                    var coin = upgradedCoins[coinIndex];
                    coin.transform.SetParent(targetSlot.GetNextCoinParent(), true);
                    coin.transform.SetSiblingIndex(siblingIndices[coinIndex]);
                    coin.SetIgnoredByLayout(false);
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)targetSlot.GetNextCoinParent());
                _slotAnimations.Remove(targetSlot);
                ReduceIcedCountdowns();
                XpFlightStarted?.Invoke();
                xpFlyAnimator.Play(
                    upgradedCoins[0].transform.position,
                    () =>
                    {
                        _soundService.PlaySound(ClipName.StarCollect);
                        FirstXpIconReachedTarget?.Invoke();
                    });
                onComplete(upgradedTiers);
            });
        }

        private static void AddMergedCoinAnimation(
            Sequence sequence,
            CoinBase coin,
            Vector3 targetPosition,
            Vector3 originalScale)
        {
            var coinTransform = coin.transform;
            var landingPunchScale = new Vector3(
                originalScale.x * MergedCoinLandingPunchScale,
                0f,
                0f);

            sequence.Insert(0f,
                coinTransform.DOScale(originalScale, MergeScaleUpDuration).SetEase(Ease.OutBack, 3));

            sequence.Insert(MergeScaleUpDuration,
                coinTransform.DOMove(targetPosition, MergedCoinReturnDuration).SetEase(Ease.InCubic));

            var landingStartTime = MergeScaleUpDuration + MergedCoinReturnDuration;
            sequence.Insert(landingStartTime,
                coinTransform.DOPunchScale(
                    landingPunchScale,
                    MergedCoinLandingPunchDuration,
                    1,
                    0.5f));
        }

        private void PlayHighestTierReveal(CoinBase sourceCoin, int tier)
        {
            CancelHighestTierRevealAnimation();
            var sourceCoinRect = (RectTransform)sourceCoin.transform;
            var revealCoin = Instantiate(sourceCoin, selectedCoinParent);
            revealCoin.Initialize(new CoinState(tier, CoinType.Standard), coinSpriteConfig);
            revealCoin.SetIgnoredByLayout(true);
            var revealCoinRect = (RectTransform)revealCoin.transform;
            revealCoinRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, sourceCoinRect.rect.width);
            revealCoinRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, sourceCoinRect.rect.height);
            var overlayRect = (RectTransform)selectedCoinParent;
            revealCoin.transform.position = overlayRect.TransformPoint(
                overlayRect.rect.center + Vector2.up * HighestTierRevealVerticalOffset);
            revealCoin.transform.SetAsLastSibling();
            revealCoin.transform.localScale = Vector3.zero;
            highestTierRevealParticle.transform.position = revealCoin.transform.position;
            highestTierRevealParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            highestTierRevealParticle.Play(true);
            _highestTierRevealCoin = revealCoin;
            _highestTierRevealAnimation = DOTween.Sequence()
                .Append(revealCoin.transform
                    .DOScale(Vector3.one * HighestTierRevealScale, HighestTierRevealScaleUpDuration)
                    .SetEase(Ease.OutBack))
                .AppendInterval(HighestTierRevealHoldDuration)
                .Append(revealCoin.transform
                    .DOScale(Vector3.zero, HighestTierRevealScaleDownDuration)
                    .SetEase(Ease.InBack))
                .OnComplete(() =>
                {
                    Destroy(revealCoin.gameObject);
                    _highestTierRevealCoin = null;
                    _highestTierRevealAnimation = null;
                });
        }

        private void CancelHighestTierRevealAnimation()
        {
            _highestTierRevealAnimation?.Kill();
            _highestTierRevealAnimation = null;
            highestTierRevealParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            if (_highestTierRevealCoin != null)
            {
                Destroy(_highestTierRevealCoin.gameObject);
                _highestTierRevealCoin = null;
            }
        }

        private void CompleteReturnAnimation(Slot slot)
        {
            if (_returnAnimations.TryGetValue(slot, out var sequence))
            {
                sequence.Complete();
            }
        }

        private void CancelSlotAnimations()
        {
            foreach (var sequence in _slotAnimations.Values)
            {
                sequence.Kill();
            }

            foreach (var sequence in _returnAnimations.Values)
            {
                sequence.Kill();
            }

            foreach (var coins in _transferringCoins.Values)
            {
                foreach (var coin in coins)
                {
                    coin.gameObject.SetActive(false);
                    Destroy(coin.gameObject);
                }
            }

            _slotAnimations.Clear();
            _returnAnimations.Clear();
            _transferringCoins.Clear();
            _mergingCoinStates.Clear();
            _pendingCreatedTiers.Clear();
            _hasPendingCoinOperations = false;
            _shouldSpawnRewardedPack = false;
        }

        private void CompleteCoinOperation(List<int> createdTiers, bool spawnRewardedPack = false)
        {
            _pendingCreatedTiers.AddRange(createdTiers);
            _hasPendingCoinOperations = true;
            _shouldSpawnRewardedPack |= spawnRewardedPack;
            TryFlushCoinOperations();
        }

        private void TryFlushCoinOperations()
        {
            if (!_hasPendingCoinOperations || _isBoardAnimating || _slotAnimations.Count > 0 ||
                _returnAnimations.Count > 0)
            {
                return;
            }

            var createdTiers = new List<int>(_pendingCreatedTiers);
            var spawnRewardedPack = _shouldSpawnRewardedPack;
            _pendingCreatedTiers.Clear();
            _hasPendingCoinOperations = false;
            _shouldSpawnRewardedPack = false;
            UpdateRetiredCoins();
            BoardStateChanged?.Invoke(CreateBoardState());
            CoinsCreated?.Invoke(createdTiers);

            if (spawnRewardedPack)
            {
                TrySpawnRewardedPack();
            }
        }

        public void Deal()
        {
            ExecuteDealStrategy(GetDealStrategy());
        }

        public void DealEasy()
        {
            _usesDynamicDifficultyDeal = false;
            ExecuteDealStrategy(new EasyDealStrategy());
        }

        public void DealBasic()
        {
            _usesDynamicDifficultyDeal = false;
            ExecuteDealStrategy(new BasicDealStrategy());
        }

        public void DealHard()
        {
            _usesDynamicDifficultyDeal = false;
            ExecuteDealStrategy(new HardDealStrategy());
        }

        public void DealAutoMerge()
        {
            _usesDynamicDifficultyDeal = false;
            ExecuteDealStrategy(new AutoMergeDealStrategy());
        }

        public void DealSmart()
        {
            _usesDynamicDifficultyDeal = false;
            ExecuteDealStrategy(CreateSmartDealStrategy(.9f));
        }

        private void ExecuteDealStrategy(IDealStrategy strategy)
        {
            if (IsAnimating || _rewardedClaimPending || _selectedSlot != null)
            {
                return;
            }

            int? normalLevel = _isDailyChallenge ? null : ServiceLocator.GetService<ILevelProgressService>().CurrentLevel;
            var deal = strategy.CreatePlan(new DealContext(slots, slotCapacity, GetHighestTier(), normalLevel));

            if (deal == null)
            {
                return;
            }

            if (!strategy.IncludesObstaclePlan)
            {
                ApplyObstacleDeals(deal, strategy.Type == DealStrategyType.Easy);
            }

            if (_usesDynamicDifficultyDeal)
            {
                Debug.Log(
                    $"[DDA] D={_dynamicDifficultyValue:F3}, deal={_dynamicDifficultyDealConfig.DealType}, value={_dynamicDifficultyDealConfig.Value:F3}");
            }

            if (!string.IsNullOrEmpty(deal.ObstacleLog))
            {
                Debug.Log(deal.ObstacleLog);
            }

            DealExecuted?.Invoke(strategy.Type);
            _obstacleDealCount++;
            ExecuteDeal(deal.Stacks);
        }

        private void ApplyObstacleDeals(DealPlan deal, bool isEasyDeal)
        {
            var remoteConfigModel = ServiceLocator.GetService<ISavedDataService>().GetModel<RemoteConfigModel>();
            var levelProgressService = ServiceLocator.GetService<ILevelProgressService>();
            var currentLevel = levelProgressService.CurrentLevel;
            if (_obstacleDealLevel != currentLevel)
            {
                _obstacleDealLevel = currentLevel;
                _obstacleDealCount = 0;
            }

            _obstacleDealPlanner.Apply(
                deal,
                new DealContext(slots, slotCapacity, deal.MaxTier),
                currentLevel,
                _obstacleDealCount + 1,
                remoteConfigModel,
                ServiceLocator.GetService<ISavedDataService>().GetModel<LevelProgressModel>(),
                out var obstacleLog);
            deal.ObstacleLog = obstacleLog;
        }

        private IDealStrategy GetDealStrategy()
        {
            var remoteConfigModel = ServiceLocator.GetService<ISavedDataService>().GetModel<RemoteConfigModel>();
            var dynamicDifficultyService = ServiceLocator.GetService<IDynamicDifficultyService>();

            if (dynamicDifficultyService.IsActive)
            {
                var dynamicConfig = dynamicDifficultyService.GetDealConfig();
                _usesDynamicDifficultyDeal = true;
                _dynamicDifficultyDealConfig = dynamicConfig;
                _dynamicDifficultyValue = dynamicDifficultyService.CurrentDifficulty;
                return dynamicConfig.DealType == HardnessDealType.AutoMerge
                    ? new AutoMergeDealStrategy(dynamicConfig.Value)
                    : CreateSmartDealStrategy(dynamicConfig.Value);
            }

            _usesDynamicDifficultyDeal = false;

            if (!remoteConfigModel.isHardnessConfigActive)
            {
                return _usesEasyDeal ? new EasyDealStrategy() : new BasicDealStrategy();
            }

            var level = ServiceLocator.GetService<ILevelProgressService>().CurrentLevel;
            var config = HardnessDealConfigResolver.Resolve(remoteConfigModel.hardnessConfig, level);

            switch (config.DealType)
            {
                case HardnessDealType.Hard:
                    return new HardDealStrategy(config.Value);
                case HardnessDealType.AutoMerge:
                    return new AutoMergeDealStrategy(config.Value);
                case HardnessDealType.Magic:
                    return new BasicDealStrategy();
                case HardnessDealType.Smart:
                    return CreateSmartDealStrategy(config.Value);
                default:
                    return _usesEasyDeal ? new EasyDealStrategy() : new BasicDealStrategy();
            }
        }

        private IDealStrategy CreateSmartDealStrategy(float selectionValue)
        {
            return new SmartDealStrategy(selectionValue, deal => ApplyObstacleDeals(deal, false));
        }

        private void Deal(bool usesEasyDeal)
        {
            if (IsAnimating)
            {
                return;
            }

            var maxTier = GetHighestTier();
            var minTier = GetMinTier(maxTier);
            var availableSlots = GetAvailableSlots();

            if (!CanDeal(maxTier, availableSlots))
            {
                return;
            }

            OrderDealSlots(availableSlots, maxTier, usesEasyDeal);

            if (availableSlots.Count > 1)
            {
                var skippedSlotIndex = usesEasyDeal ? 0 : Random.Range(0, availableSlots.Count);
                availableSlots.RemoveAt(skippedSlotIndex);
            }

            var highestDealableTier = maxTier == 4 ? maxTier : maxTier - 1;
            var dealableTierCount = highestDealableTier - minTier + 1;
            var distributionCount = Mathf.Max(dealableTierCount, availableSlots.Count);
            var stacks = CreateDealStacks(
                availableSlots,
                minTier,
                maxTier,
                dealableTierCount,
                distributionCount);

            ExecuteDeal(stacks);
        }

        private DealPlan CreateBasicDeal()
        {
            var maxTier = GetHighestTier();
            var minTier = GetMinTier(maxTier);
            var availableSlots = GetAvailableSlots();

            if (!CanDeal(maxTier, availableSlots))
            {
                return null;
            }

            OrderDealSlots(availableSlots, maxTier, false);
            Slot skippedSlot = null;

            if (availableSlots.Count > 1)
            {
                var skippedSlotIndex = Random.Range(0, availableSlots.Count);
                skippedSlot = availableSlots[skippedSlotIndex];
                availableSlots.RemoveAt(skippedSlotIndex);
            }

            var highestDealableTier = maxTier == 4 ? maxTier : maxTier - 1;
            var dealableTierCount = highestDealableTier - minTier + 1;
            var distributionCount = Mathf.Max(dealableTierCount, availableSlots.Count);
            var stacks = CreateDealStacks(
                availableSlots,
                minTier,
                maxTier,
                dealableTierCount,
                distributionCount);

            return new DealPlan(maxTier, skippedSlot, stacks);
        }

        private List<DealStack> CreateDealStacks(
            List<Slot> availableSlots,
            int minTier,
            int maxTier,
            int dealableTierCount,
            int distributionCount)
        {
            var stacks = new List<DealStack>(distributionCount);

            for (var distributionIndex = 0; distributionIndex < distributionCount; distributionIndex++)
            {
                var tier = minTier + distributionIndex % dealableTierCount;
                var slot = availableSlots[distributionIndex % availableSlots.Count];
                var plannedCoinCount = GetPlannedCoinCount(stacks, slot);
                var availableCoinCapacity = slot.AvailableCoinCapacity(slotCapacity) - plannedCoinCount;
                var coinCount = Mathf.Min(GetDealCount(tier, maxTier), availableCoinCapacity);

                if (coinCount > 0)
                {
                    stacks.Add(new DealStack(tier, coinCount, slot));
                }
            }

            return stacks;
        }

        private void ExecuteDeal(List<DealStack> stacks)
        {
            foreach (var stack in stacks)
            {
                if (stack.TargetSlot == _rewardedSlot)
                {
                    RemoveRewardedPack();
                }
            }

            var initialCoinCounts = new Dictionary<Slot, int>();
            var targetSlots = GetDealTargetSlots(stacks);
            var coinsBySlot = new Dictionary<Slot, List<CoinBase>>();

            foreach (var slot in slots)
            {
                initialCoinCounts.Add(slot, slot.CoinCount);
            }

            foreach (var slot in targetSlots)
            {
                coinsBySlot.Add(slot, new List<CoinBase>());
            }

            foreach (var stack in stacks)
            {
                for (var coinIndex = 0; coinIndex < stack.CoinCount; coinIndex++)
                {
                    var coin = stack.TargetSlot.CreateCoin(coinPrefab);
                    coin.Initialize(
                        new CoinState(stack.Tier, stack.Type,
                            stack.IsHiddenGroup && coinIndex == HiddenGroupSize - 1,
                            stack.ObstacleGroupId,
                            stack.IcedCountdown),
                        coinSpriteConfig);
                    coinsBySlot[stack.TargetSlot].Add(coin);

                    if (stack.Type == CoinType.Hidden)
                    {
                        coin.transform.SetSiblingIndex(initialCoinCounts[stack.TargetSlot] + coinIndex);
                    }
                }
            }

            foreach (var slot in targetSlots)
            {
                slot.RefreshIcedCountdownVisibility();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
                var coins = coinsBySlot[slot];
                coins.Sort((first, second) => first.transform.GetSiblingIndex().CompareTo(second.transform.GetSiblingIndex()));

                for (var coinIndex = 0; coinIndex < coins.Count; coinIndex++)
                {
                    var coin = coins[coinIndex];
                    var startTime = coinIndex * TransferCoinDelay;
                    _dealtCoins.Add(new DealtCoin(coin, slot, coin.transform.GetSiblingIndex(),
                        coin.transform.position, startTime));
                }
            }

            if (_dealtCoins.Count == 0)
            {
                CompleteDealMerges(targetSlots, 0, new List<int>());
                return;
            }

            var spawnPosition = GetDealCoinSpawnPosition();
            _isBoardAnimating = true;
            _dealAnimation = DOTween.Sequence();

            foreach (var dealtCoin in _dealtCoins)
            {
                var coin = dealtCoin.Coin;
                coin.transform.SetParent(selectedCoinParent, true);
                coin.SetIgnoredByLayout(true);
                coin.transform.position = spawnPosition;
                _dealAnimation.Insert(dealtCoin.StartTime,
                    coin.MoveTo(dealtCoin.TargetPosition, _transferAnimationDuration * 1.2f));
            }

            _dealAnimation.OnComplete(() =>
            {
                RestoreCoinsToSlots(_dealtCoins);
                _dealAnimation = null;
                CompleteDealMerges(targetSlots, 0, new List<int>());
            });
        }

        private static void RestoreCoinsToSlots(List<DealtCoin> coins)
        {
            foreach (var entry in coins)
            {
                var coin = entry.Coin;
                coin.transform.SetParent(entry.TargetSlot.GetNextCoinParent(), true);
                coin.transform.SetSiblingIndex(entry.SiblingIndex);
                coin.SetIgnoredByLayout(false);
            }

            coins.Clear();
        }

        private void CancelDealAnimation()
        {
            if (_dealAnimation != null)
            {
                _dealAnimation.Kill();
                _dealAnimation = null;
            }

            foreach (var dealtCoin in _dealtCoins)
            {
                dealtCoin.Coin.gameObject.SetActive(false);
                Destroy(dealtCoin.Coin.gameObject);
            }

            _dealtCoins.Clear();
        }

        private void CompleteDealMerges(List<Slot> targetSlots, int slotIndex, List<int> upgradedTiers)
        {
            if (slotIndex == targetSlots.Count)
            {
                FinishDistribution(upgradedTiers, isDeal: true);
                return;
            }

            var slot = targetSlots[slotIndex];
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
            RevealTopHiddenCoins(slot);
            TryMergeTargetStack(slot, tiers =>
            {
                upgradedTiers.AddRange(tiers);
                CompleteDealMerges(targetSlots, slotIndex + 1, upgradedTiers);
            });
        }

        private void FinishDistribution(List<int> upgradedTiers, bool isDeal)
        {
            UpdateRetiredCoins();
            _isBoardAnimating = false;
            BoardStateChanged?.Invoke(CreateBoardState());
            if (isDeal || upgradedTiers.Count > 0)
            {
                CoinsCreated?.Invoke(upgradedTiers);
            }

            if (isDeal)
            {
                TrySpawnRewardedPack();
            }
        }

        private void TrySpawnRewardedPack()
        {
            if (_isDailyChallenge || _rewardedCoinLevel < RewardedUnlockLevel || _rewardedSlot != null ||
                _rewardedSpawnAnimation != null ||
                Time.time - _rewardedSpawnTime < RewardedCooldownSeconds)
            {
                return;
            }

            var highestTier = 0;
            foreach (var slot in slots)
            {
                if (!slot.IsUnlocked || _boardState.Slots[System.Array.IndexOf(slots, slot)].Type != SlotType.Unlocked)
                {
                    continue;
                }

                foreach (var coin in GetLogicalCoins(slot))
                {
                    if (coin.Type == CoinType.Standard)
                    {
                        highestTier = Mathf.Max(highestTier, coin.Tier);
                    }
                }
            }

            foreach (var slot in slots)
            {
                if (slot == _selectedSlot || !slot.IsUnlocked ||
                    _boardState.Slots[System.Array.IndexOf(slots, slot)].Type != SlotType.Unlocked ||
                    slot.CoinCount < MinimumRewardedStackSize || slot.CoinCount >= slotCapacity)
                {
                    continue;
                }

                var topCount = GetTopStackCount(slot);
                if (topCount != slot.CoinCount ||
                    slot.GetCoin(slot.CoinCount - 1).Tier < highestTier - 1)
                {
                    continue;
                }

                var tier = slot.GetCoin(slot.CoinCount - 1).Tier;
                _rewardedPackSize = slotCapacity - slot.CoinCount;
                var siblingIndices = new List<int>(_rewardedPackSize);
                var targetPositions = new List<Vector3>(_rewardedPackSize);

                for (var index = 0; index < _rewardedPackSize; index++)
                {
                    var coin = slot.CreateCoin(coinPrefab);
                    coin.Initialize(new CoinState(tier, CoinType.Rewarded), coinSpriteConfig);
                    coin.SetRewardedVisual(index == _rewardedPackSize - 1);
                    _rewardedSpawnCoins.Add(coin);
                    siblingIndices.Add(coin.transform.GetSiblingIndex());
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());

                foreach (var coin in _rewardedSpawnCoins)
                {
                    targetPositions.Add(coin.transform.position);
                }

                var spawnPosition = rewardedCoinSpawnPoint.TransformPoint(rewardedCoinSpawnPoint.rect.center);
                _isBoardAnimating = true;
                _rewardedSpawnAnimation = DOTween.Sequence().SetLink(gameObject);

                for (var index = 0; index < _rewardedSpawnCoins.Count; index++)
                {
                    var coin = _rewardedSpawnCoins[index];
                    coin.transform.SetParent(selectedCoinParent, true);
                    coin.SetIgnoredByLayout(true);
                    coin.transform.position = spawnPosition;
                    coin.transform.localScale = Vector3.zero;

                    _rewardedSpawnAnimation.Insert(0f,
                        coin.transform.DOScale(RewardedSpawnScale, _rewardedCoinScaleUpDuration)
                            .SetEase(Ease.OutBack));
                    _rewardedSpawnAnimation.Insert(_rewardedCoinScaleUpDuration,
                        coin.MoveTo(targetPositions[index], _rewardedCoinMoveDuration)
                            .SetEase(Ease.InOutSine));
                    _rewardedSpawnAnimation.Insert(_rewardedCoinScaleUpDuration,
                        coin.transform.DOScale(Vector3.one, _rewardedCoinMoveDuration)
                            .SetEase(Ease.InOutSine));
                }

                _rewardedSpawnAnimation.OnComplete(() =>
                {
                    for (var index = 0; index < _rewardedSpawnCoins.Count; index++)
                    {
                        var coin = _rewardedSpawnCoins[index];
                        coin.transform.SetParent(slot.GetNextCoinParent(), true);
                        coin.transform.SetSiblingIndex(siblingIndices[index]);
                        coin.SetIgnoredByLayout(false);
                    }

                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
                    _rewardedSpawnCoins.Clear();
                    _rewardedSpawnAnimation = null;
                    _rewardedSlot = slot;
                    _rewardedRemainingSeconds = RewardedLifetimeSeconds;
                    _rewardedSpawnTime = Time.time;
                    _isBoardAnimating = false;
                    BoardStateChanged?.Invoke(CreateBoardState());
                });
                return;
            }
        }

        private void CancelRewardedSpawnAnimation()
        {
            if (_rewardedSpawnAnimation == null)
            {
                return;
            }

            _rewardedSpawnAnimation.Kill();
            _rewardedSpawnAnimation = null;

            foreach (var coin in _rewardedSpawnCoins)
            {
                Destroy(coin.gameObject);
            }

            _rewardedSpawnCoins.Clear();
            _rewardedPackSize = 0;
        }

        private void RemoveRewardedPack()
        {
            var slot = _rewardedSlot;
            _rewardedSlot = null;
            _rewardedClaimPending = false;
            for (var index = 0; index < _rewardedPackSize; index++)
            {
                var coin = slot.GetCoin(slot.CoinCount - 1);
                coin.transform.SetParent(null);
                Destroy(coin.gameObject);
            }
            _rewardedPackSize = 0;
        }

        private void RevealTopHiddenCoins(Slot slot)
        {
            if (slot.CoinCount == 0)
            {
                return;
            }

            var topCoin = slot.GetCoin(slot.CoinCount - 1);
            if (topCoin.Type != CoinType.Hidden)
            {
                return;
            }

            var groupId = topCoin.ObstacleGroupId;
            var particlePosition = topCoin.transform.position;
            var revealedCoinCount = 0;
            for (var coinIndex = slot.CoinCount - 1;
                 coinIndex >= 0 && revealedCoinCount < HiddenGroupSize;
                 coinIndex--)
            {
                var coin = slot.GetCoin(coinIndex);
                if (coin.Type != CoinType.Hidden || coin.ObstacleGroupId != groupId)
                {
                    break;
                }

                if (coin.IsHiddenGroupCenter)
                {
                    particlePosition = coin.transform.position;
                }
                coin.RevealHidden();
                revealedCoinCount++;
            }

            slot.PlayHiddenCoinRevealParticle(particlePosition);
        }

        private void AddStickyGroup(Slot slot, CoinBase topCoin)
        {
            for (var coinIndex = slot.CoinCount - 1; coinIndex >= 0; coinIndex--)
            {
                var coin = slot.GetCoin(coinIndex);
                if (coin.Type != CoinType.Sticky || coin.ObstacleGroupId != topCoin.ObstacleGroupId)
                {
                    break;
                }

                _selectedCoins.Add(coin);
            }

            _selectedCoins.Reverse();
        }

        private void ConvertStickyGroupWhenMergeReady(Slot targetSlot, List<CoinBase> transferredCoins)
        {
            if (transferredCoins.Count == 0 || transferredCoins[0].Type != CoinType.Sticky || GetSameTierTopCount(targetSlot) != MergeStackSize)
            {
                return;
            }

            foreach (var coin in transferredCoins)
            {
                coin.ConvertStickyToStandard();
            }
        }

        private static int GetSameTierTopCount(Slot slot)
        {
            if (slot.CoinCount == 0) return 0;
            var tier = slot.GetCoin(slot.CoinCount - 1).Tier;
            var count = 0;
            for (var index = slot.CoinCount - 1; index >= 0 && slot.GetCoin(index).Tier == tier; index--)
            {
                count++;
            }
            return count;
        }

        private void ReduceIcedCountdowns()
        {
            var groups = new Dictionary<int, List<CoinBase>>();
            var coinSlots = new Dictionary<CoinBase, Slot>();
            foreach (var slot in slots)
            {
                for (var coinIndex = 0; coinIndex < slot.CoinCount; coinIndex++)
                {
                    var coin = slot.GetCoin(coinIndex);
                    if (coin.Type != CoinType.Iced)
                    {
                        continue;
                    }

                    if (!groups.TryGetValue(coin.ObstacleGroupId, out var group))
                    {
                        group = new List<CoinBase>();
                        groups.Add(coin.ObstacleGroupId, group);
                    }

                    group.Add(coin);
                    coinSlots.Add(coin, slot);
                }
            }

            foreach (var group in groups.Values)
            {
                var countdown = group[0].IcedCountdown - 1;
                var breakParticlePositions = new Dictionary<Slot, Vector3>();
                foreach (var coin in group)
                {
                    if (countdown == 0)
                    {
                        coin.BreakIce();
                        _soundService.PlaySound(ClipName.IceBreak);
                        breakParticlePositions[coinSlots[coin]] = coin.transform.position;
                    }
                    else
                    {
                        coin.SetIcedCountdown(countdown);
                    }
                }

                foreach (var breakParticlePosition in breakParticlePositions)
                {
                    breakParticlePosition.Key.PlayIceBreakParticle(breakParticlePosition.Value);
                }
            }
        }

        private void TryApplyHardDeal(DealPlan deal)
        {
            var highTierSlot = GetEligibleHighTierSlot(deal.MaxTier);

            if (highTierSlot == null)
            {
                return;
            }

            var highTierStackIndex = GetStackIndexTargetingSlot(deal.Stacks, highTierSlot);

            if (highTierStackIndex < 0)
            {
                return;
            }

            var swappableStackIndices = new List<int>();

            for (var stackIndex = 0; stackIndex < deal.Stacks.Count; stackIndex++)
            {
                if (stackIndex != highTierStackIndex)
                {
                    swappableStackIndices.Add(stackIndex);
                }
            }

            if (swappableStackIndices.Count == 0)
            {
                return;
            }

            var selectedStackIndex = swappableStackIndices[Random.Range(0, swappableStackIndices.Count)];
            var highTierStack = deal.Stacks[highTierStackIndex];
            var selectedStack = deal.Stacks[selectedStackIndex];

            if (!CanSwapDealStacks(deal.Stacks, highTierStack, selectedStack))
            {
                return;
            }

            highTierStack.TargetSlot = selectedStack.TargetSlot;
            selectedStack.TargetSlot = highTierSlot;
        }

        private void TryApplyAutoMergeDeal(DealPlan deal)
        {
            var targetAutoMergeCount = GetTargetAutoMergeCount();
            var autoMergeSlots = GetExistingAutoMergeSlots(deal);

            if (autoMergeSlots.Count >= targetAutoMergeCount)
            {
                return;
            }

            var attemptedCandidateCount = 0;

            for (var slotIndex = slots.Length - 1;
                 slotIndex >= 0 && attemptedCandidateCount < MaximumAutoMergeCandidates;
                 slotIndex--)
            {
                var candidateSlot = slots[slotIndex];

                if (!IsAutoMergeCandidate(candidateSlot, deal.MaxTier) || autoMergeSlots.Contains(candidateSlot))
                {
                    continue;
                }

                attemptedCandidateCount++;

                if (!TryCreateAutoMerge(deal, candidateSlot, autoMergeSlots))
                {
                    continue;
                }

                autoMergeSlots.Add(candidateSlot);

                if (autoMergeSlots.Count >= targetAutoMergeCount)
                {
                    return;
                }
            }
        }

        private static int GetTargetAutoMergeCount()
        {
            var guaranteedAutoMergeCount = Mathf.FloorToInt(AutoMergeDealValue);
            var fractionalAutoMergeChance = AutoMergeDealValue - guaranteedAutoMergeCount;
            return guaranteedAutoMergeCount + (Random.value <= fractionalAutoMergeChance ? 1 : 0);
        }

        private List<Slot> GetExistingAutoMergeSlots(DealPlan deal)
        {
            var autoMergeSlots = new List<Slot>();

            foreach (var slot in slots)
            {
                if (!IsAutoMergeCandidate(slot, deal.MaxTier))
                {
                    continue;
                }

                var requiredCoinCount = MergeStackSize - slot.CoinCount;
                var plannedCoinCount = GetPlannedCoinCount(deal.Stacks, slot);

                if (plannedCoinCount != requiredCoinCount ||
                    !AreAllPlannedCoinsOfTier(deal.Stacks, slot, GetSlotCoinTier(slot)))
                {
                    continue;
                }

                autoMergeSlots.Add(slot);
            }

            return autoMergeSlots;
        }

        private bool TryCreateAutoMerge(DealPlan deal, Slot candidateSlot, List<Slot> autoMergeSlots)
        {
            var requiredCoinCount = MergeStackSize - candidateSlot.CoinCount;
            var candidateTier = GetSlotCoinTier(candidateSlot);

            foreach (var stack in deal.Stacks)
            {
                if (stack.TargetSlot == candidateSlot ||
                    autoMergeSlots.Contains(stack.TargetSlot) ||
                    stack.Tier != candidateTier ||
                    stack.CoinCount < requiredCoinCount)
                {
                    continue;
                }

                var incomingCandidateCoinCount = GetPlannedCoinCount(deal.Stacks, candidateSlot);
                var sourcePlannedCoinCount = GetPlannedCoinCount(deal.Stacks, stack.TargetSlot);
                var sourceCapacity = stack.TargetSlot.AvailableCoinCapacity(slotCapacity);

                if (sourcePlannedCoinCount - requiredCoinCount + incomingCandidateCoinCount > sourceCapacity)
                {
                    continue;
                }

                MoveCandidateStacksToSource(deal.Stacks, candidateSlot, stack.TargetSlot);
                stack.CoinCount -= requiredCoinCount;
                deal.Stacks.Add(new DealStack(candidateTier, requiredCoinCount, candidateSlot));
                RemoveEmptyDealStacks(deal.Stacks);
                return true;
            }

            return false;
        }

        private static void MoveCandidateStacksToSource(List<DealStack> stacks, Slot candidateSlot, Slot sourceSlot)
        {
            foreach (var stack in stacks)
            {
                if (stack.TargetSlot == candidateSlot)
                {
                    stack.TargetSlot = sourceSlot;
                }
            }
        }

        private static void RemoveEmptyDealStacks(List<DealStack> stacks)
        {
            for (var stackIndex = stacks.Count - 1; stackIndex >= 0; stackIndex--)
            {
                if (stacks[stackIndex].CoinCount == 0)
                {
                    stacks.RemoveAt(stackIndex);
                }
            }
        }

        private bool IsAutoMergeCandidate(Slot slot, int maxTier)
        {
            if (!slot.IsUnlocked || slot.CoinCount < 5 || slot.CoinCount >= MergeStackSize)
            {
                return false;
            }

            var tier = GetSlotCoinTier(slot);

            if (tier >= maxTier - 2)
            {
                return false;
            }

            for (var coinIndex = 0; coinIndex < slot.CoinCount; coinIndex++)
            {
                var coin = slot.GetCoin(coinIndex);

                if (coin.Type != CoinType.Standard || coin.Tier != tier)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool AreAllPlannedCoinsOfTier(List<DealStack> stacks, Slot slot, int tier)
        {
            foreach (var stack in stacks)
            {
                if (stack.TargetSlot == slot && stack.Tier != tier)
                {
                    return false;
                }
            }

            return true;
        }

        private static int GetSlotCoinTier(Slot slot)
        {
            return slot.GetCoin(0).Tier;
        }

        private void TryApplyEasyDeal(DealPlan deal)
        {
            if (deal.SkippedSlot == null)
            {
                return;
            }

            var highTierSlot = GetEligibleHighTierSlot(deal.MaxTier);

            if (highTierSlot == null)
            {
                return;
            }

            var highTierStackIndex = GetStackIndexTargetingSlot(deal.Stacks, highTierSlot);

            if (highTierStackIndex < 0)
            {
                return;
            }

            var highTierStack = deal.Stacks[highTierStackIndex];

            if (highTierStack.CoinCount > deal.SkippedSlot.AvailableCoinCapacity(slotCapacity))
            {
                return;
            }

            highTierStack.TargetSlot = deal.SkippedSlot;
        }

        private Slot GetEligibleHighTierSlot(int maxTier)
        {
            foreach (var slot in slots)
            {
                for (var coinIndex = slot.CoinCount - 1; coinIndex >= 0; coinIndex--)
                {
                    var coin = slot.GetCoin(coinIndex);

                    if (coin.Tier != maxTier)
                    {
                        continue;
                    }

                    if (HasBlockingCoinAbove(slot, coinIndex, maxTier))
                    {
                        break;
                    }

                    return slot;
                }
            }

            return null;
        }

        private static bool HasBlockingCoinAbove(Slot slot, int highTierCoinIndex, int maxTier)
        {
            for (var coinIndex = highTierCoinIndex + 1; coinIndex < slot.CoinCount; coinIndex++)
            {
                var coin = slot.GetCoin(coinIndex);

                if (coin.Type == CoinType.Hidden || coin.Tier != maxTier)
                {
                    return true;
                }
            }

            return false;
        }

        private bool CanSwapDealStacks(List<DealStack> stacks, DealStack firstStack, DealStack secondStack)
        {
            var firstTargetCoinCount = GetPlannedCoinCount(stacks, firstStack.TargetSlot);
            var secondTargetCoinCount = GetPlannedCoinCount(stacks, secondStack.TargetSlot);
            var firstTargetCapacity = firstStack.TargetSlot.AvailableCoinCapacity(slotCapacity);
            var secondTargetCapacity = secondStack.TargetSlot.AvailableCoinCapacity(slotCapacity);

            return firstTargetCoinCount - firstStack.CoinCount + secondStack.CoinCount <= firstTargetCapacity &&
                   secondTargetCoinCount - secondStack.CoinCount + firstStack.CoinCount <= secondTargetCapacity;
        }

        private static int GetStackIndexTargetingSlot(List<DealStack> stacks, Slot slot)
        {
            for (var stackIndex = 0; stackIndex < stacks.Count; stackIndex++)
            {
                if (stacks[stackIndex].TargetSlot == slot)
                {
                    return stackIndex;
                }
            }

            return -1;
        }

        private static int GetPlannedCoinCount(List<DealStack> stacks, Slot slot)
        {
            var coinCount = 0;

            foreach (var stack in stacks)
            {
                if (stack.TargetSlot == slot)
                {
                    coinCount += stack.CoinCount;
                }
            }

            return coinCount;
        }

        private static List<Slot> GetDealTargetSlots(List<DealStack> stacks)
        {
            var targetSlots = new List<Slot>();

            foreach (var stack in stacks)
            {
                if (!targetSlots.Contains(stack.TargetSlot))
                {
                    targetSlots.Add(stack.TargetSlot);
                }
            }

            return targetSlots;
        }

        public void SetUsesEasyDeal(bool usesEasyDeal)
        {
            _usesEasyDeal = usesEasyDeal;
        }

        public BoardState GetCurrentBoardState()
        {
            return CreateBoardState();
        }

        public void ShuffleBoard(RectTransform fan, Transform rotor, ParticleSystem particle)
        {
            if (IsAnimating)
            {
                return;
            }

            _soundService.PlaySound(ClipName.FanBooster);
            StopAutoPlay();
            ResetSelection();
            if (_rewardedSlot != null)
            {
                RemoveRewardedPack();
            }

            var shuffledSlots = new List<List<CoinState>>(slots.Length);
            var obstacleGroups = new List<List<CoinState>>();
            var coinCountsByTier = new Dictionary<int, List<CoinState>>();

            for (var slotIndex = 0; slotIndex < slots.Length; slotIndex++)
            {
                shuffledSlots.Add(new List<CoinState>());
                List<CoinState> obstacleGroup = null;
                var obstacleGroupId = -1;

                for (var coinIndex = 0; coinIndex < slots[slotIndex].CoinCount; coinIndex++)
                {
                    var coin = slots[slotIndex].GetCoin(coinIndex);
                    var coinState = new CoinState(coin.Tier, coin.Type, coin.IsHiddenGroupCenter, coin.ObstacleGroupId, coin.IcedCountdown);

                    if (coin.Type != CoinType.Standard)
                    {
                        if (coin.Type == CoinType.Rainbow || obstacleGroup == null || obstacleGroupId != coin.ObstacleGroupId)
                        {
                            obstacleGroup = new List<CoinState>();
                            obstacleGroups.Add(obstacleGroup);
                            obstacleGroupId = coin.ObstacleGroupId;
                        }

                        obstacleGroup.Add(coinState);
                        continue;
                    }

                    obstacleGroup = null;
                    obstacleGroupId = -1;

                    if (!coinCountsByTier.TryGetValue(coin.Tier, out var coins))
                    {
                        coins = new List<CoinState>();
                        coinCountsByTier.Add(coin.Tier, coins);
                    }

                    coins.Add(coinState);
                }
            }

            DistributeObstacleGroups(obstacleGroups, shuffledSlots);
            TrimLowestTierCoins(coinCountsByTier);
            DistributeCompleteStacks(coinCountsByTier, shuffledSlots);
            DistributeRemainingCoins(coinCountsByTier, shuffledSlots);
            var shuffledBoardState = CreateShuffledBoardState(shuffledSlots);
            _isBoardAnimating = true;
            var initialRotation = rotor.localRotation;
            _resetShuffleFan = () =>
            {
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                rotor.localRotation = initialRotation;
                fan.localScale = Vector3.zero;
            };
            fan.gameObject.SetActive(true);
            _shuffleAnimation = DOTween.Sequence()
                .Append(fan.DOScale(Vector3.one, ShuffleScaleDuration).SetEase(Ease.OutBack))
                .OnComplete(() => AnimateShuffle(shuffledBoardState, fan, rotor, particle));
        }

        private void AnimateShuffle(BoardState shuffledBoardState, RectTransform fan, Transform rotor, ParticleSystem particle)
        {
            var coins = new List<ShuffleCoin>();

            foreach (var slot in slots)
            {
                for (var coinIndex = 0; coinIndex < slot.CoinCount; coinIndex++)
                {
                    var reverseCoinIndex = slot.CoinCount - coinIndex - 1;
                    coins.Add(new ShuffleCoin(slot.GetCoin(coinIndex), reverseCoinIndex * TransferCoinDelay));
                }
            }

            var spawnPosition = fan.TransformPoint(fan.rect.center);
            var flightDuration = _transferAnimationDuration * 1.2f;
            _shuffleAnimation = DOTween.Sequence();

            foreach (var shuffleCoin in coins)
            {
                var coin = shuffleCoin.Coin;
                coin.transform.SetParent(selectedCoinParent, true);
                coin.SetIgnoredByLayout(true);
                _shuffleAnimation.Insert(
                    shuffleCoin.StartTime,
                    coin.JumpTo(spawnPosition, flightDuration));
                _shuffleAnimation.Insert(shuffleCoin.StartTime, coin.FadeOut(flightDuration));
            }

            var spinDuration = Mathf.Max(flightDuration, _shuffleAnimation.Duration());
            InsertFanRotation(rotor, spinDuration);
            particle.Play(true);
            _shuffleAnimation.OnComplete(() =>
            {
                var collectedCoins = new List<CoinBase>(coins.Count);
                foreach (var shuffleCoin in coins)
                {
                    collectedCoins.Add(shuffleCoin.Coin);
                }

                MoveShuffledCoins(shuffledBoardState, collectedCoins, spawnPosition, fan, rotor);
            });
        }

        private void InsertFanRotation(Transform rotor, float duration)
        {
            _shuffleAnimation.Insert(0f, rotor.DOLocalRotate(Vector3.forward * FanRotationDegrees, duration,
                RotateMode.LocalAxisAdd).SetEase(Ease.Linear));
        }

        private void MoveShuffledCoins(
            BoardState shuffledBoardState,
            List<CoinBase> coins,
            Vector3 spawnPosition,
            RectTransform fan,
            Transform rotor)
        {
            for (var slotIndex = 0; slotIndex < slots.Length; slotIndex++)
            {
                var slot = slots[slotIndex];
                var coinStates = shuffledBoardState.Slots[slotIndex].Coins;

                for (var coinIndex = 0; coinIndex < coinStates.Count; coinIndex++)
                {
                    var coin = GetMatchingCoin(coins, coinStates[coinIndex]);
                    coins.Remove(coin);
                    coin.transform.SetParent(slot.GetNextCoinParent(), true);
                    coin.transform.localScale = Vector3.one;
                    coin.SetIgnoredByLayout(false);
                }
            }

            foreach (var coin in coins)
            {
                Destroy(coin.gameObject);
            }

            foreach (var slot in slots)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
                for (var coinIndex = 0; coinIndex < slot.CoinCount; coinIndex++)
                {
                    var coin = slot.GetCoin(coinIndex);
                    _returningShuffleCoins.Add(new DealtCoin(coin, slot, coinIndex, coin.transform.position,
                        coinIndex * TransferCoinDelay));
                }
            }

            _shuffleAnimation = DOTween.Sequence();
            foreach (var shuffledCoin in _returningShuffleCoins)
            {
                shuffledCoin.Coin.transform.SetParent(selectedCoinParent, true);
                shuffledCoin.Coin.SetIgnoredByLayout(true);
                shuffledCoin.Coin.transform.position = spawnPosition;
                shuffledCoin.Coin.transform.localScale = Vector3.zero;
                shuffledCoin.Coin.RestoreOpacity();
                var flightDuration = _transferAnimationDuration * 1.2f;
                _shuffleAnimation.Insert(
                    shuffledCoin.StartTime,
                    shuffledCoin.Coin.MoveTo(shuffledCoin.TargetPosition, flightDuration));
                _shuffleAnimation.Insert(shuffledCoin.StartTime,
                    shuffledCoin.Coin.transform.DOScale(Vector3.one, flightDuration));
            }

            if (_returningShuffleCoins.Count > 0)
            {
                InsertFanRotation(rotor, _shuffleAnimation.Duration());
            }

            _shuffleAnimation.AppendCallback(() => RestoreCoinsToSlots(_returningShuffleCoins));
            _shuffleAnimation.Append(fan.DOScale(Vector3.zero, ShuffleScaleDuration));
            _shuffleAnimation.OnComplete(() =>
            {
                _resetShuffleFan();
                _resetShuffleFan = null;
                _shuffleAnimation = null;
                StartShuffleMerges();
            });
        }

        private void StartShuffleMerges()
        {
            var mergeableSlots = new List<Slot>();
            foreach (var slot in slots)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
                RevealTopHiddenCoins(slot);
                if (GetMergeableTopCount(slot) == MergeStackSize)
                {
                    mergeableSlots.Add(slot);
                }
            }

            var upgradedTiers = new List<int>();
            var remainingMerges = mergeableSlots.Count;
            if (remainingMerges == 0)
            {
                FinishDistribution(upgradedTiers, isDeal: false);
                return;
            }

            var highestTier = GetHighestTier();
            foreach (var slot in mergeableSlots)
            {
                var upgradedTier = slot.GetCoin(slot.CoinCount - 1).Tier + 1;
                var createsNewHighestTier = upgradedTier > highestTier;
                highestTier = Mathf.Max(highestTier, upgradedTier);
                MergeTargetStack(slot, upgradedTier, createsNewHighestTier, tiers =>
                {
                    upgradedTiers.AddRange(tiers);
                    if (--remainingMerges == 0)
                    {
                        FinishDistribution(upgradedTiers, isDeal: false);
                    }
                });
            }
        }

        private Vector3 GetDealCoinSpawnPosition()
        {
            return dealCoinSpawnPoint.TransformPoint(dealCoinSpawnPoint.rect.center) +
                   Vector3.up * _selectionLiftOffset;
        }

        private void CancelShuffleAnimation()
        {
            if (_shuffleAnimation == null)
            {
                return;
            }

            _shuffleAnimation.Kill();
            _shuffleAnimation = null;
            RestoreCoinsToSlots(_returningShuffleCoins);
            _resetShuffleFan();
            _resetShuffleFan = null;
        }

        private static CoinBase GetMatchingCoin(List<CoinBase> coins, CoinState coinState)
        {
            foreach (var coin in coins)
            {
                if (coin.Tier == coinState.Tier &&
                    coin.Type == coinState.Type &&
                    coin.IsHiddenGroupCenter == coinState.IsHiddenGroupCenter &&
                    coin.ObstacleGroupId == coinState.ObstacleGroupId &&
                    coin.IcedCountdown == coinState.IcedCountdown)
                {
                    return coin;
                }
            }

            throw new System.InvalidOperationException("No matching coin found while shuffling the board.");
        }

        private void DistributeObstacleGroups(
            List<List<CoinState>> obstacleGroups,
            List<List<CoinState>> shuffledSlots)
        {
            Shuffle(obstacleGroups);

            foreach (var obstacleGroup in obstacleGroups)
            {
                var slotIndices = GetUnlockedSlotIndices();
                Shuffle(slotIndices);

                foreach (var slotIndex in slotIndices)
                {
                    if (shuffledSlots[slotIndex].Count + obstacleGroup.Count > slotCapacity)
                    {
                        continue;
                    }

                    shuffledSlots[slotIndex].AddRange(obstacleGroup);
                    break;
                }
            }
        }

        private static void TrimLowestTierCoins(Dictionary<int, List<CoinState>> coinCountsByTier)
        {
            var lowestTiers = new List<int>(coinCountsByTier.Keys);
            lowestTiers.Sort();

            var tierCount = Mathf.Min(2, lowestTiers.Count);

            for (var tierIndex = 0; tierIndex < tierCount; tierIndex++)
            {
                var coins = coinCountsByTier[lowestTiers[tierIndex]];

                if (coins.Count > MergeStackSize)
                {
                    coins.RemoveRange(MergeStackSize, coins.Count - MergeStackSize);
                }
            }
        }

        private void DistributeCompleteStacks(
            Dictionary<int, List<CoinState>> coinCountsByTier,
            List<List<CoinState>> shuffledSlots)
        {
            var tiers = new List<int>(coinCountsByTier.Keys);
            tiers.Sort((firstTier, secondTier) =>
            {
                var countComparison = coinCountsByTier[secondTier].Count.CompareTo(coinCountsByTier[firstTier].Count);
                return countComparison != 0 ? countComparison : firstTier.CompareTo(secondTier);
            });

            foreach (var tier in tiers)
            {
                var coins = coinCountsByTier[tier];

                while (coins.Count >= MergeStackSize)
                {
                    var slotIndex = GetMostAvailableSlotIndex(shuffledSlots, MergeStackSize);

                    if (slotIndex < 0)
                    {
                        return;
                    }

                    shuffledSlots[slotIndex].AddRange(coins.GetRange(0, MergeStackSize));
                    coins.RemoveRange(0, MergeStackSize);
                }
            }
        }

        private void DistributeRemainingCoins(
            Dictionary<int, List<CoinState>> coinCountsByTier,
            List<List<CoinState>> shuffledSlots)
        {
            var tiers = new List<int>(coinCountsByTier.Keys);
            tiers.Sort((firstTier, secondTier) => secondTier.CompareTo(firstTier));

            foreach (var tier in tiers)
            {
                foreach (var coin in coinCountsByTier[tier])
                {
                    var slotIndex = GetBestSlotIndex(coin, shuffledSlots);

                    if (slotIndex >= 0)
                    {
                        shuffledSlots[slotIndex].Add(coin);
                    }
                }
            }
        }

        private List<int> GetUnlockedSlotIndices()
        {
            var slotIndices = new List<int>();

            for (var slotIndex = 0; slotIndex < slots.Length; slotIndex++)
            {
                if (slots[slotIndex].IsUnlocked)
                {
                    slotIndices.Add(slotIndex);
                }
            }

            return slotIndices;
        }

        private int GetMostAvailableSlotIndex(List<List<CoinState>> shuffledSlots, int requiredCapacity)
        {
            var selectedSlotIndex = -1;
            var largestAvailableCapacity = -1;

            foreach (var slotIndex in GetUnlockedSlotIndices())
            {
                var availableCapacity = slotCapacity - shuffledSlots[slotIndex].Count;

                if (availableCapacity < requiredCapacity || availableCapacity <= largestAvailableCapacity)
                {
                    continue;
                }

                largestAvailableCapacity = availableCapacity;
                selectedSlotIndex = slotIndex;
            }

            return selectedSlotIndex;
        }

        private int GetBestSlotIndex(CoinState coin, List<List<CoinState>> shuffledSlots)
        {
            var selectedSlotIndex = -1;
            var bestScore = int.MaxValue;

            foreach (var slotIndex in GetUnlockedSlotIndices())
            {
                var coins = shuffledSlots[slotIndex];

                if (coins.Count >= slotCapacity)
                {
                    continue;
                }

                var score = GetSlotScore(coin, coins);

                if (score < bestScore)
                {
                    bestScore = score;
                    selectedSlotIndex = slotIndex;
                }
            }

            return selectedSlotIndex;
        }

        private static int GetSlotScore(CoinState coin, List<CoinState> slotCoins)
        {
            var hasMatchingTier = false;
            var distinctTierCount = 0;
            var tiers = new HashSet<int>();

            foreach (var slotCoin in slotCoins)
            {
                hasMatchingTier |= slotCoin.Tier == coin.Tier;

                if (tiers.Add(slotCoin.Tier))
                {
                    distinctTierCount++;
                }
            }

            if (hasMatchingTier)
            {
                return 0;
            }

            if (slotCoins.Count == 0)
            {
                return 1;
            }

            return distinctTierCount == 1 ? 2 : 3;
        }

        private BoardState CreateShuffledBoardState(List<List<CoinState>> shuffledSlots)
        {
            var slotStates = new List<SlotState>(_boardState.Slots.Count);

            for (var slotIndex = 0; slotIndex < _boardState.Slots.Count; slotIndex++)
            {
                var slotState = _boardState.Slots[slotIndex];
                slotStates.Add(new SlotState(
                    slotState.UnlockCoinCost,
                    slotState.AutomaticUnlockLevel,
                    slotState.Type,
                    shuffledSlots[slotIndex]));
            }

            return new BoardState(_boardState.BoardIndex, slotStates);
        }

        public bool HasAvailableMoves()
        {
            foreach (var sourceSlot in slots)
            {
                if (!sourceSlot.IsUnlocked || sourceSlot.CoinCount == 0 || sourceSlot == _rewardedSlot)
                {
                    continue;
                }

                var sourceTopTier = sourceSlot.GetCoin(sourceSlot.CoinCount - 1).Tier;
                if (sourceSlot.GetCoin(sourceSlot.CoinCount - 1).Type == CoinType.Iced)
                {
                    continue;
                }

                foreach (var targetSlot in slots)
                {
                    if (sourceSlot == targetSlot || !targetSlot.IsUnlocked ||
                        ((targetSlot.CoinCount >= slotCapacity || HasUntransformedRainbowOnTop(targetSlot)) &&
                         targetSlot != _rewardedSlot))
                    {
                        continue;
                    }

                    if (targetSlot == _rewardedSlot ||
                        sourceSlot.GetCoin(sourceSlot.CoinCount - 1).Type != CoinType.Sticky && (targetSlot.CoinCount == 0 ||
                        targetSlot.GetCoin(targetSlot.CoinCount - 1).Tier == sourceTopTier)
                    || sourceSlot.GetCoin(sourceSlot.CoinCount - 1).Type == CoinType.Sticky && targetSlot.CoinCount > 0 && targetSlot.GetCoin(targetSlot.CoinCount - 1).Tier == sourceTopTier)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool CanContinuePlaying()
        {
            return IsAnimating || _selectedSlot != null || HasAvailableMoves() || CanDeal();
        }

        public void UnlockSlotsForLevel(int level)
        {
            var hasUnlockedSlot = false;

            for (var slotIndex = 0; slotIndex < slots.Length; slotIndex++)
            {
                var slotState = _boardState.Slots[slotIndex];

                if (!slots[slotIndex].IsUnlocked &&
                    slotState.AutomaticUnlockLevel > 0 &&
                    slotState.AutomaticUnlockLevel <= level)
                {
                    slots[slotIndex].Unlock();
                    _hapticService.HapticMin();
                    _soundService.PlaySound(ClipName.SlotUnlock);
                    UpdateSlotType(slotIndex, SlotType.Unlocked, slotState.UnlockCoinCost);
                    hasUnlockedSlot = true;
                }

            }

            if (hasUnlockedSlot)
            {
                SetNextLockedSlotUnlockable();
                BoardStateChanged?.Invoke(CreateBoardState());
            }
        }

        public void UnlockSlot(Slot slot)
        {
            var slotIndex = System.Array.IndexOf(slots, slot);
            var slotState = _boardState.Slots[slotIndex];
            if (slotState.Type != SlotType.Unlockable)
            {
                return;
            }

            slot.Unlock();
            _hapticService.HapticMin();
            _soundService.PlaySound(ClipName.SlotUnlock);
            UpdateSlotType(slotIndex, SlotType.Unlocked, slotState.UnlockCoinCost);
            SetNextLockedSlotUnlockable();
            BoardStateChanged?.Invoke(CreateBoardState());
        }

        public void RentSlot(Slot slot)
        {
            var slotIndex = System.Array.IndexOf(slots, slot);
            if (_boardState.Slots[slotIndex].Type != SlotType.Rentable || slot.IsUnlocked)
            {
                return;
            }

            slot.Unlock();
            _hapticService.HapticMin();
            _soundService.PlaySound(ClipName.SlotUnlock);
            _rentedSlotIndex = slotIndex;
            _rentalRemainingSeconds = boardConfig.RentableSlotDurationSeconds;
            UpdateSlotType(slotIndex, SlotType.Rented, _boardState.Slots[slotIndex].UnlockCoinCost);
            slot.SetRentalRemainingSeconds(boardConfig.RentableSlotDurationSeconds);
            BoardStateChanged?.Invoke(CreateBoardState());
        }

        private void OnApplicationPause(bool paused)
        {
            _skipRentalFrame = true;
        }

        private void UpdateRental()
        {
            if (_skipRentalFrame)
            {
                _skipRentalFrame = false;
                return;
            }

            if (_rentedSlotIndex < 0)
            {
                return;
            }

            var rentedSlot = slots[_rentedSlotIndex];
            if (_rentalRemainingSeconds > 0f)
            {
                var previousSeconds = Mathf.CeilToInt(_rentalRemainingSeconds);
                _rentalRemainingSeconds = Mathf.Max(0f, _rentalRemainingSeconds - Time.unscaledDeltaTime);
                RentalTimeChanged?.Invoke(_rentedSlotIndex, _rentalRemainingSeconds);
                var seconds = Mathf.CeilToInt(_rentalRemainingSeconds);
                if (seconds != previousSeconds)
                {
                    rentedSlot.SetRentalRemainingSeconds(seconds);
                }
            }

            if (_rentalRemainingSeconds > 0f || IsAnimating)
            {
                return;
            }

            if (rentedSlot.CoinCount > 0 || _selectedSlot == rentedSlot)
            {
                var target = FindRentalTransferTarget(rentedSlot);
                if (target == null)
                {
                    return;
                }

                if (_selectedSlot == rentedSlot)
                {
                    ResetSelection();
                }

                var coins = new List<CoinBase>(rentedSlot.CoinCount);
                for (var i = 0; i < rentedSlot.CoinCount; i++)
                {
                    coins.Add(rentedSlot.GetCoin(i));
                }

                AnimateTransfer(target, coins).OnComplete(() =>
                {
                    FinishTransfer(target, coins);
                    TryFlushCoinOperations();
                });
            }

            rentedSlot.SetRentable();
            UpdateSlotType(_rentedSlotIndex, SlotType.Rentable, _boardState.Slots[_rentedSlotIndex].UnlockCoinCost);
            _rentedSlotIndex = -1;
            BoardStateChanged?.Invoke(CreateBoardState());
        }

        private Slot FindRentalTransferTarget(Slot rentedSlot)
        {
            foreach (var slot in slots)
            {
                if (slot != rentedSlot && slot != _selectedSlot && slot.gameObject.activeSelf &&
                    slot.IsUnlocked && slot.CoinCount == 0)
                {
                    return slot;
                }
            }

            return null;
        }

        private Sequence AnimateTransfer(Slot target, List<CoinBase> coins)
        {
            var sourcePositions = new List<Vector3>(coins.Count);
            foreach (var coin in coins)
            {
                sourcePositions.Add(coin.transform.position);
                coin.transform.SetParent(target.GetNextCoinParent(), true);
                coin.SetIgnoredByLayout(false);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)target.GetNextCoinParent());
            var sequence = DOTween.Sequence();
            _slotAnimations.Add(target, sequence);
            _transferringCoins.Add(target, coins);
            for (var i = 0; i < coins.Count; i++)
            {
                var coin = coins[i];
                var destination = coin.transform.position;
                coin.transform.SetParent(selectedCoinParent, true);
                coin.SetIgnoredByLayout(true);
                coin.transform.position = sourcePositions[i];
                sequence.Insert((coins.Count - 1 - i) * TransferCoinDelay, coin.MoveTo(destination, _transferAnimationDuration));
            }
            return sequence;
        }

        private void FinishTransfer(Slot target, List<CoinBase> coins)
        {
            foreach (var coin in coins)
            {
                coin.transform.SetParent(target.GetNextCoinParent(), true);
                coin.SetIgnoredByLayout(false);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)target.GetNextCoinParent());
            _transferringCoins.Remove(target);
            _slotAnimations.Remove(target);
        }

        private void SetNextLockedSlotUnlockable()
        {
            for (var slotIndex = 0; slotIndex < slots.Length; slotIndex++)
            {
                var slotState = _boardState.Slots[slotIndex];

                if (slotState.Type != SlotType.Locked)
                {
                    continue;
                }

                var unlockCoinCost = GetUnlockCoinCost();
                slots[slotIndex].SetUnlockable(unlockCoinCost, slotState.AutomaticUnlockLevel);
                UpdateSlotType(slotIndex, SlotType.Unlockable, unlockCoinCost);
                return;
            }
        }

        private int GetUnlockCoinCost()
        {
            foreach (var slotState in _boardState.Slots)
            {
                if (slotState.UnlockCoinCost > 0)
                {
                    return slotState.UnlockCoinCost;
                }
            }

            return 0;
        }

        private void UpdateSlotType(int slotIndex, SlotType slotType, int unlockCoinCost)
        {
            var slotStates = new List<SlotState>(_boardState.Slots);
            var slotState = slotStates[slotIndex];
            slotStates[slotIndex] = new SlotState(
                unlockCoinCost,
                slotState.AutomaticUnlockLevel,
                slotType,
                slotState.Coins);
            _boardState = new BoardState(_boardState.BoardIndex, slotStates);
        }

        private BoardState CreateBoardState()
        {
            var slotStates = new List<SlotState>(_boardState.Slots.Count);

            for (var slotIndex = 0; slotIndex < _boardState.Slots.Count; slotIndex++)
            {
                var slot = slots[slotIndex];
                var coins = new List<CoinState>();
                if (_mergingCoinStates.TryGetValue(slot, out var mergingCoins))
                {
                    coins.AddRange(mergingCoins);
                }
                else
                {
                    foreach (var coin in GetLogicalCoins(slot))
                    {
                        coins.Add(new CoinState(coin.Tier, coin.Type, coin.IsHiddenGroupCenter,
                            coin.ObstacleGroupId, coin.IcedCountdown));
                    }
                }

                var originalSlotState = _boardState.Slots[slotIndex];
                slotStates.Add(new SlotState(
                    originalSlotState.UnlockCoinCost,
                    originalSlotState.AutomaticUnlockLevel,
                    originalSlotState.Type,
                    coins,
                    slotIndex == _rentedSlotIndex ? _rentalRemainingSeconds : 0f));
            }

            return new BoardState(_boardState.BoardIndex, slotStates);
        }

        private IEnumerable<CoinBase> GetLogicalCoins(Slot slot)
        {
            for (var coinIndex = 0; coinIndex < slot.CoinCount; coinIndex++)
            {
                var coin = slot.GetCoin(coinIndex);
                if (coin.gameObject.activeSelf)
                {
                    yield return coin;
                }
            }

            if (slot == _selectedSlot)
            {
                foreach (var coin in _selectedCoins)
                {
                    yield return coin;
                }
            }

            if (_transferringCoins.TryGetValue(slot, out var transferringCoins))
            {
                foreach (var coin in transferringCoins)
                {
                    yield return coin;
                }
            }

            foreach (var dealtCoin in _dealtCoins)
            {
                if (dealtCoin.TargetSlot == slot)
                {
                    yield return dealtCoin.Coin;
                }
            }
        }

        private int GetTopStackCount(Slot slot)
        {
            if (slot.CoinCount == 0)
            {
                return 0;
            }

            var topTier = slot.GetCoin(slot.CoinCount - 1).Tier;

            if (slot.GetCoin(slot.CoinCount - 1).Type == CoinType.Rainbow)
            {
                return 1;
            }

            var stackCount = 0;

            for (var coinIndex = slot.CoinCount - 1; coinIndex >= 0; coinIndex--)
            {
                if (slot.GetCoin(coinIndex).Tier != topTier || slot.GetCoin(coinIndex).Type != CoinType.Standard)
                {
                    break;
                }

                stackCount++;
            }

            return stackCount;
        }

        private static int GetMergeableTopCount(Slot slot)
        {
            if (slot.CoinCount == 0)
            {
                return 0;
            }

            var topTier = slot.GetCoin(slot.CoinCount - 1).Tier;
            var stackCount = 0;

            for (var coinIndex = slot.CoinCount - 1; coinIndex >= 0; coinIndex--)
            {
                var coin = slot.GetCoin(coinIndex);

                if (coin.Tier != topTier || (coin.Type != CoinType.Standard && coin.Type != CoinType.Sticky))
                {
                    break;
                }

                stackCount++;
            }

            return stackCount;
        }

        private static bool IsDailyChallengeSlotCompleted(Slot slot)
        {
            if (slot.CoinCount != MergeStackSize)
            {
                return false;
            }

            var tier = slot.GetCoin(0).Tier;
            for (var coinIndex = 0; coinIndex < slot.CoinCount; coinIndex++)
            {
                var coin = slot.GetCoin(coinIndex);
                if (coin.Type != CoinType.Standard || coin.Tier != tier)
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsDailyChallengeSolved()
        {
            var hasCompletedSlot = false;

            foreach (var slot in slots)
            {
                if (!slot.gameObject.activeSelf || slot.CoinCount == 0)
                {
                    continue;
                }

                if (!IsDailyChallengeSlotCompleted(slot))
                {
                    return false;
                }

                hasCompletedSlot = true;
            }

            return hasCompletedSlot;
        }

        private int GetHighestTier()
        {
            var highestTier = 0;

            foreach (var slot in slots)
            {
                foreach (var coin in GetLogicalCoins(slot))
                {
                    highestTier = Mathf.Max(highestTier, coin.Tier);
                }

                if (_mergingCoinStates.TryGetValue(slot, out var mergingCoins))
                {
                    foreach (var coin in mergingCoins)
                    {
                        highestTier = Mathf.Max(highestTier, coin.Tier);
                    }
                }
            }

            return highestTier;
        }

        private void UpdateRetiredCoins()
        {
            var maxTier = GetHighestTier();

            if (maxTier == _currentMaxTier)
            {
                return;
            }

            _currentMaxTier = maxTier;
            var minTier = GetMinTier(maxTier);
            if (_selectedCoins.Count > 0 && _selectedCoins[0].Tier < minTier)
            {
                CompleteSelectionAnimation();
                ClearSelection();
            }

            foreach (var slot in slots)
            {
                for (var coinIndex = slot.CoinCount - 1; coinIndex >= 0; coinIndex--)
                {
                    var coin = slot.GetCoin(coinIndex);

                    if (coin.Tier < minTier)
                    {
                        coin.gameObject.SetActive(false);
                        Destroy(coin.gameObject);
                    }
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slot.GetNextCoinParent());
            }
        }

        private List<Slot> GetAvailableSlots()
        {
            var availableSlots = new List<Slot>();

            foreach (var slot in slots)
            {
                if (slot.IsUnlocked && slot.AvailableCoinCapacity(slotCapacity) > 0)
                {
                    availableSlots.Add(slot);
                }
            }

            return availableSlots;
        }

        private bool CanDeal()
        {
            var maxTier = GetHighestTier();
            return CanDeal(maxTier, GetAvailableSlots());
        }

        private static bool CanDeal(int maxTier, List<Slot> availableSlots)
        {
            return maxTier > GetMinTier(maxTier) && availableSlots.Count > 0;
        }

        private void OrderDealSlots(List<Slot> availableSlots, int maxTier, bool usesEasyDeal)
        {
            if (!usesEasyDeal)
            {
                Shuffle(availableSlots);
                return;
            }

            var highTierSlots = new List<Slot>();

            for (var slotIndex = availableSlots.Count - 1; slotIndex >= 0; slotIndex--)
            {
                var slot = availableSlots[slotIndex];

                if (slot.CoinCount == 0 || slot.GetCoin(slot.CoinCount - 1).Tier != maxTier)
                {
                    continue;
                }

                highTierSlots.Add(slot);
                availableSlots.RemoveAt(slotIndex);
            }

            highTierSlots.Reverse();
            Shuffle(availableSlots);
            availableSlots.AddRange(highTierSlots);
        }

        private static int GetMinTier(int maxTier)
        {
            if (maxTier < 12)
            {
                return 1;
            }

            var baseMin = 9 * ((maxTier - 6) / 9) + 1;
            var remainder = maxTier % 9;
            return baseMin + (remainder == 4 || remainder == 5 ? 1 : 0);
        }

        private static int GetDealCount(int tier, int maxTier)
        {
            if (maxTier == 4 && tier == maxTier)
            {
                return 1;
            }

            if (tier == maxTier - 1)
            {
                return Random.Range(1, 3);
            }

            if (tier == maxTier - 2)
            {
                return Random.Range(3, 5);
            }

            return Random.Range(3, 6);
        }

        private static void Shuffle<T>(IList<T> items)
        {
            for (var itemIndex = items.Count - 1; itemIndex > 0; itemIndex--)
            {
                var randomIndex = Random.Range(0, itemIndex + 1);
                (items[itemIndex], items[randomIndex]) = (items[randomIndex], items[itemIndex]);
            }
        }

        private void AnimateSelectedCoins(Vector3 offset, float duration)
        {
            _selectionAnimation = DOTween.Sequence().SetLink(gameObject);
            var stackBasePosition = _selectedCoins[0].transform.localPosition;
            var localLiftOffset = selectedCoinParent.InverseTransformVector(offset);

            for (var coinIndex = 0; coinIndex < _selectedCoins.Count; coinIndex++)
            {
                var coin = _selectedCoins[coinIndex];
                var squashStartTime = coinIndex * _selectionCoinLiftDelay;
                var liftStartTime = squashStartTime + _selectionSquashDuration;
                var stretchDuration = Mathf.Min(_selectionStretchDuration, duration);
                var settleStartTime = liftStartTime + stretchDuration;
                var settleDuration = Mathf.Min(_selectionSettleDuration, duration - stretchDuration);
                coin.SetIgnoredByLayout(true);
                var coinTransform = coin.transform;
                var originalPosition = coinTransform.localPosition;
                var originalScale = coinTransform.localScale;
                var heightFromBase = originalPosition.y - stackBasePosition.y;
                var squashPosition = originalPosition + Vector3.up * (heightFromBase * (_selectionSquashScale.y - 1f));
                var liftedPosition = originalPosition + localLiftOffset;
                var squashScale = Vector3.Scale(originalScale, new Vector3(_selectionSquashScale.x, _selectionSquashScale.y, 1f));
                var stretchScale = Vector3.Scale(originalScale, new Vector3(_selectionStretchScale.x, _selectionStretchScale.y, 1f));

                _selectionAnimation.Insert(squashStartTime, coinTransform.DOLocalMove(squashPosition, _selectionSquashDuration).SetEase(Ease.OutCubic));
                _selectionAnimation.Insert(squashStartTime, coinTransform.DOScale(squashScale, _selectionSquashDuration).SetEase(Ease.OutCubic));
                _selectionAnimation.Insert(liftStartTime, coinTransform.DOLocalMove(liftedPosition, duration).SetEase(Ease.OutCubic));
                _selectionAnimation.Insert(liftStartTime, coinTransform.DOScale(stretchScale, stretchDuration).SetEase(Ease.OutCubic));
                _selectionAnimation.Insert(settleStartTime, coinTransform.DOScale(originalScale, settleDuration).SetEase(Ease.OutCubic));
            }

            _selectionAnimation.OnComplete(() =>
            {
                _selectionAnimation = null;
            });
        }

        private void CompleteSelectionAnimation()
        {
            if (_selectionAnimation != null)
            {
                _selectionAnimation.Complete();
            }
        }

        private void ClearSelection()
        {
            foreach (var coin in _selectedCoins)
            {
                coin.transform.SetParent(_selectedSlot.GetNextCoinParent(), true);
                coin.SetIgnoredByLayout(false);
            }

            if (_selectedSlot != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_selectedSlot.GetNextCoinParent());
            }

            _selectedCoins.Clear();
            _selectedSlot = null;
            CoinStackSelectionChanged?.Invoke(false);
        }

        private void ResetSelection()
        {
            if (_selectedSlot != null)
            {
                CompleteSelectionAnimation();
                ClearSelection();
            }
        }

        private readonly struct AutoPlayMove
        {
            public Slot SourceSlot { get; }
            public Slot TargetSlot { get; }

            public AutoPlayMove(Slot sourceSlot, Slot targetSlot)
            {
                SourceSlot = sourceSlot;
                TargetSlot = targetSlot;
            }
        }

        private readonly struct ShuffleCoin
        {
            public CoinBase Coin { get; }
            public float StartTime { get; }

            public ShuffleCoin(CoinBase coin, float startTime)
            {
                Coin = coin;
                StartTime = startTime;
            }
        }

        public sealed class DealPlan
        {
            public int MaxTier { get; }
            public Slot SkippedSlot { get; }
            public List<DealStack> Stacks { get; }
            public string ObstacleLog { get; set; }

            public DealPlan(int maxTier, Slot skippedSlot, List<DealStack> stacks)
            {
                MaxTier = maxTier;
                SkippedSlot = skippedSlot;
                Stacks = stacks;
            }
        }

        private readonly struct DealtCoin
        {
            public CoinBase Coin { get; }
            public Slot TargetSlot { get; }
            public int SiblingIndex { get; }
            public Vector3 TargetPosition { get; }
            public float StartTime { get; }

            public DealtCoin(CoinBase coin, Slot targetSlot, int siblingIndex, Vector3 targetPosition, float startTime)
            {
                Coin = coin;
                TargetSlot = targetSlot;
                SiblingIndex = siblingIndex;
                TargetPosition = targetPosition;
                StartTime = startTime;
            }
        }

        public sealed class DealStack
        {
            public int Tier { get; }
            public int CoinCount { get; set; }
            public Slot TargetSlot { get; set; }
            public CoinType Type { get; }
            public bool IsHiddenGroup { get; }
            public int ObstacleGroupId { get; }
            public int IcedCountdown { get; }

            public DealStack(
                int tier,
                int coinCount,
                Slot targetSlot,
                CoinType type = CoinType.Standard,
                bool isHiddenGroup = false,
                int obstacleGroupId = 0,
                int icedCountdown = 0)
            {
                Tier = tier;
                CoinCount = coinCount;
                TargetSlot = targetSlot;
                Type = type;
                IsHiddenGroup = isHiddenGroup;
                ObstacleGroupId = obstacleGroupId;
                IcedCountdown = icedCountdown;
            }
        }
    }
}
