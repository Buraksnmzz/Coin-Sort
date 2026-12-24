using UI.General;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Shop
{
    public class ShopView: BaseView
    {
        [FormerlySerializedAs("shopNoAdsPack")] [SerializeField] private Transform beginnerPack;
        [SerializeField] private Transform noAdsOnly;
        [SerializeField] private Transform noAdsPack;
        [SerializeField] private ShopPackButton currentOffer;
        [SerializeField] private CoinFlyAnimator coinFlyAnimator;
        [SerializeField] private Button closeButton;

        public event System.Action OfferRefreshRequested;

        private void Update()
        {
            OfferRefreshRequested?.Invoke();
        }
        
        private void Start()
        {
            closeButton.onClick.AddListener(Hide);
        }

        public void PlayCoinFly(int totalCoins, Transform startTransform)
        {
            coinFlyAnimator.Play(startTransform.position, totalCoins, Hide);
        }

        public void SetCoinCount(int value)
        {
            coinFlyAnimator.SetCoinCount(value);
        }

        public void SetCurrentOffer(string productId)
        {
            currentOffer.gameObject.SetActive(productId != null);
            if (productId != null)
                currentOffer.SetProduct(productId);
        }

        public void SetNonConsumableOffers(
            bool isBeginnerPackVisible,
            bool isNoAdsOnlyVisible,
            bool isNoAdsPackVisible)
        {
            beginnerPack.gameObject.SetActive(isBeginnerPackVisible);
            noAdsOnly.gameObject.SetActive(isNoAdsOnlyVisible);
            noAdsPack.gameObject.SetActive(isNoAdsPackVisible);
        }

        public event System.Action CurrentOfferPurchased
        {
            add => currentOffer.Purchased += value;
            remove => currentOffer.Purchased -= value;
        }
    }
}