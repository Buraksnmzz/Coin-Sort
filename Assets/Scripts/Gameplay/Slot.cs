using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay
{
    public class Slot : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Transform coinParent;
        [SerializeField] private VerticalLayoutGroup coinLayoutGroup;
        private float referenceSlotHeight = 237f;
        private float referenceCoinHeight = 77f;
        private float referenceCoinSpacing = -57f;
        private float referenceCoinTopPadding = -20f;
        [SerializeField] private GameObject unlockedRoot;
        [SerializeField] private GameObject lockedRoot;
        [SerializeField] private GameObject unlockableRoot;
        [SerializeField] private GameObject rentableRoot;
        [SerializeField] private GameObject completedRoot;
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
        }

        public void Initialize(SlotState slotState)
        {
            ClearCoins();
            coinParent.gameObject.SetActive(true);
            IsUnlocked = slotState.Type == SlotType.Unlocked;
            IsCompleted = slotState.Type == SlotType.Completed;

            unlockedRoot.SetActive(IsUnlocked);
            lockedRoot.SetActive(slotState.Type == SlotType.Locked);
            unlockableRoot.SetActive(slotState.Type == SlotType.Unlockable);
            rentableRoot.SetActive(slotState.Type == SlotType.Rentable);
            completedRoot.SetActive(IsCompleted);
            if (slotState.Type == SlotType.Rentable)
            {
                rentalTimerText.gameObject.SetActive(false);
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

        public void Unlock()
        {
            IsUnlocked = true;
            IsCompleted = false;
            unlockedRoot.SetActive(true);
            lockedRoot.SetActive(false);
            unlockableRoot.SetActive(false);
            rentableRoot.SetActive(false);
            completedRoot.SetActive(false);
        }

        public void Complete()
        {
            IsUnlocked = false;
            IsCompleted = true;
            unlockedRoot.SetActive(false);
            lockedRoot.SetActive(false);
            unlockableRoot.SetActive(false);
            rentableRoot.SetActive(false);
            completedRoot.SetActive(true);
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
            completedRoot.SetActive(false);
            rentalTimerText.gameObject.SetActive(false);
        }

        public void SetRentalRemainingSeconds(int remainingSeconds)
        {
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
