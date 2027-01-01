using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay
{
    public class Slot : MonoBehaviour
    {
        private const float ReferenceSlotWidth = 99f;
        private const float ReferenceSlotHeight = 235f;
        private const float ReferenceParticleWidth = 32f;
        private const float ReferenceParticleHeight = 54f;
        private const float CompletionScaleDuration = 0.3f;

        [SerializeField] private Button button;
        [SerializeField] private Transform coinParent;
        [SerializeField] private VerticalLayoutGroup coinLayoutGroup;
        private float referenceSlotHeight = 237f;
        private float referenceCoinHeight = 77f;
        private float referenceCoinSpacing = -57f;
        private float referenceCoinTopPadding = -20f;
        [SerializeField] private ParticleSystem mergeParticle;
        [SerializeField] private ParticleSystem mergedCoinParticle;
        [SerializeField] private ParticleSystem hiddenCoinRevealParticle;
        [SerializeField] private ParticleSystem iceBreakParticle;
        [SerializeField] private ParticleSystem unlockParticle;
        [SerializeField] private GameObject unlockedRoot;
        [SerializeField] private GameObject lockedRoot;
        [SerializeField] private GameObject unlockableRoot;
        [SerializeField] private GameObject rentableRoot;
        [SerializeField] private GameObject completedRoot;
        [SerializeField] private GameObject rentedRoot;
        [SerializeField] private TextMeshProUGUI unlockCoinCostText;
        [SerializeField] private TextMeshProUGUI automaticUnlockLevelText;
        [SerializeField] private TextMeshProUGUI rentalTimerText;

        public event Action<Slot> Clicked;

        public bool IsUnlocked { get; private set; }
        public bool IsCompleted { get; private set; }
        public int CoinCount => coinParent.childCount;
        private float CoinLayoutScale => ((RectTransform)transform).rect.height / referenceSlotHeight;

        public int AvailableCoinCapacity(int capacity)
        {
            return capacity - CoinCount;
        }

        private void Awake()
        {
            button.onClick.AddListener(OnClicked);
            mergeParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            mergedCoinParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            hiddenCoinRevealParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            iceBreakParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            unlockParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void Initialize(SlotState slotState)
        {
            ClearCoins();
            coinParent.gameObject.SetActive(true);
            IsUnlocked = slotState.Type == SlotType.Unlocked || slotState.Type == SlotType.Rented;
            IsCompleted = slotState.Type == SlotType.Completed;

            unlockedRoot.SetActive(IsUnlocked);
            lockedRoot.SetActive(slotState.Type == SlotType.Locked);
            unlockableRoot.SetActive(slotState.Type == SlotType.Unlockable);
            rentableRoot.SetActive(slotState.Type == SlotType.Rentable);
            rentedRoot.SetActive(slotState.Type == SlotType.Rented);
            completedRoot.transform.DOKill();
            completedRoot.transform.localScale = Vector3.one;
            completedRoot.SetActive(IsCompleted);
            rentalTimerText.gameObject.SetActive(slotState.Type == SlotType.Rented);
            if (slotState.Type == SlotType.Rented)
            {
                SetRentalRemainingSeconds(Mathf.CeilToInt(slotState.RentalRemainingSeconds));
            }

            if (slotState.Type == SlotType.Unlockable)
            {
                unlockCoinCostText.SetText("{0}", slotState.UnlockCoinCost);
                automaticUnlockLevelText.SetText("{0}", slotState.AutomaticUnlockLevel);
            }
        }

        public Transform GetNextCoinParent()
        {
            return coinParent;
        }

        public CoinBase CreateCoin(CoinBase coinPrefab)
        {
            var coin = Instantiate(coinPrefab, coinParent);
            ResizeCoin(coin);
            return coin;
        }

        public void RefreshCoinLayout()
        {
            var scale = CoinLayoutScale;
            coinLayoutGroup.spacing = referenceCoinSpacing * scale;
            coinLayoutGroup.padding.top = Mathf.RoundToInt(referenceCoinTopPadding * scale);
            ResizeMergeParticle();

            for (var coinIndex = 0; coinIndex < CoinCount; coinIndex++)
            {
                ResizeCoin(GetCoin(coinIndex));
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)coinParent);
        }

        private void ResizeCoin(CoinBase coin)
        {
            var coinRectTransform = (RectTransform)coin.transform;
            coinRectTransform.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical, referenceCoinHeight * CoinLayoutScale);
        }

        public void PlayMergeParticle()
        {
            mergeParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            mergeParticle.Play(true);
        }

        public void PlayMergedCoinParticle(Vector3 worldPosition)
        {
            PlayParticleAt(mergedCoinParticle, worldPosition);
        }

        public void PlayHiddenCoinRevealParticle(Vector3 worldPosition)
        {
            PlayParticleAt(hiddenCoinRevealParticle, worldPosition);
        }

        public void PlayIceBreakParticle(Vector3 worldPosition)
        {
            PlayParticleAt(iceBreakParticle, worldPosition);
        }

        private static void PlayParticleAt(ParticleSystem particle, Vector3 worldPosition)
        {
            particle.transform.position = worldPosition;
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.Play(true);
        }

        private void ResizeMergeParticle()
        {
            var slotSize = ((RectTransform)transform).rect.size;
            mergeParticle.transform.localScale = new Vector3(
                ReferenceParticleWidth * slotSize.x / ReferenceSlotWidth,
                ReferenceParticleHeight * slotSize.y / ReferenceSlotHeight,
                ReferenceParticleWidth * slotSize.x / ReferenceSlotWidth);
        }

        public void Unlock()
        {
            IsUnlocked = true;
            IsCompleted = false;
            unlockedRoot.SetActive(true);
            lockedRoot.SetActive(false);
            unlockableRoot.SetActive(false);
            rentableRoot.SetActive(false);
            rentedRoot.SetActive(false);
            completedRoot.SetActive(false);
            unlockParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            unlockParticle.Play(true);
        }

        public void Complete()
        {
            IsUnlocked = false;
            IsCompleted = true;
            unlockedRoot.SetActive(false);
            lockedRoot.SetActive(false);
            unlockableRoot.SetActive(false);
            rentableRoot.SetActive(false);
            rentedRoot.SetActive(false);
            completedRoot.transform.DOKill();
            completedRoot.transform.localScale = Vector3.zero;
            completedRoot.SetActive(true);
            completedRoot.transform
                .DOScale(Vector3.one, CompletionScaleDuration)
                .SetEase(Ease.OutBack)
                .SetLink(completedRoot);
            coinParent.gameObject.SetActive(false);
        }

        public void SetUnlockable(int unlockCoinCost, int automaticUnlockLevel)
        {
            IsUnlocked = false;
            IsCompleted = false;
            unlockedRoot.SetActive(false);
            lockedRoot.SetActive(false);
            unlockableRoot.SetActive(true);
            rentableRoot.SetActive(false);
            rentedRoot.SetActive(false);
            completedRoot.SetActive(false);
            unlockCoinCostText.SetText("{0}", unlockCoinCost);
            automaticUnlockLevelText.SetText("{0}", automaticUnlockLevel);
        }

        public void SetRentable()
        {
            IsUnlocked = false;
            IsCompleted = false;
            unlockedRoot.SetActive(false);
            lockedRoot.SetActive(false);
            unlockableRoot.SetActive(false);
            rentableRoot.SetActive(true);
            rentedRoot.SetActive(false);
            completedRoot.SetActive(false);
            rentalTimerText.gameObject.SetActive(false);
        }

        public void SetRentalRemainingSeconds(int remainingSeconds)
        {
            rentedRoot.SetActive(true);
            rentalTimerText.gameObject.SetActive(true);
            rentalTimerText.SetText(remainingSeconds.ToString());
        }

        public CoinBase GetCoin(int index)
        {
            return coinParent.GetChild(index).GetComponent<CoinBase>();
        }

        public void RefreshIcedCountdownVisibility()
        {
            for (var coinIndex = 0; coinIndex < CoinCount; coinIndex++)
            {
                var coin = GetCoin(coinIndex);
                var isTopOfIcedGroup = coin.Type == CoinType.Iced &&
                                      (coinIndex == CoinCount - 1 ||
                                       GetCoin(coinIndex + 1).Type != CoinType.Iced ||
                                       GetCoin(coinIndex + 1).ObstacleGroupId != coin.ObstacleGroupId);
                coin.SetIcedCountdownVisible(isTopOfIcedGroup);
            }
        }

        private void OnClicked()
        {
            Clicked?.Invoke(this);
        }

        private void ClearCoins()
        {
            for (var childIndex = coinParent.childCount - 1; childIndex >= 0; childIndex--)
            {
                var coin = coinParent.GetChild(childIndex);
                coin.SetParent(null, false);
                Destroy(coin.gameObject);
            }
        }
    }
}
