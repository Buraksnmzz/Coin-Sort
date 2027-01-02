using DG.Tweening;
using UI.General;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Shop
{
    public class ShopView: BaseView
    {
        private const string ProgressiveOfferTitle = "Progressive Offer";
        private const string StarterPackTitle = "Starter Pack";
        private const float EntranceScaleDuration = 0.4f;
        private const float EntranceStagger = 0.05f;

        [SerializeField] private ScrollRect scrollRect;
        [FormerlySerializedAs("shopNoAdsPack")] [SerializeField] private Transform beginnerPack;
        [SerializeField] private Transform noAdsOnly;
        [SerializeField] private Transform noAdsPack;
        [SerializeField] private ShopPackButton currentOffer;
        [SerializeField] private TextMeshProUGUI currentOfferTitleText;
        [SerializeField] private CoinFlyAnimator coinFlyAnimator;
        [SerializeField] private Button closeButton;

        public event System.Action OfferRefreshRequested;
        public event System.Action Closed;

        private Sequence _contentEntrance;

        public void PlayContentEntrance()
        {
            _contentEntrance?.Kill(true);
            Canvas.ForceUpdateCanvases();
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
            _contentEntrance = DOTween.Sequence().SetLink(gameObject);
            var startTime = 0f;
            foreach (Transform item in scrollRect.content)
            {
                if (!item.gameObject.activeSelf)
                    continue;

                item.localScale = Vector3.zero;
                _contentEntrance.Insert(startTime, item.DOScale(Vector3.one, EntranceScaleDuration)
                    .SetEase(Ease.OutQuad));
                startTime += EntranceStagger;
            }
        }

        private void Update()
        {
            OfferRefreshRequested?.Invoke();
        }
        
        private void Start()
        {
            closeButton.onClick.AddListener(Hide);
        }

        protected override void OnHidden()
        {
            _contentEntrance?.Kill(true);
            base.OnHidden();
            Closed?.Invoke();
        }

        public void PlayCoinFly(int totalCoins, Transform startTransform)
        {
            var sourceRect = (RectTransform)startTransform;
            coinFlyAnimator.Play(sourceRect.TransformPoint(sourceRect.rect.center), totalCoins, Hide);
        }

        public void SetCoinCount(int value)
        {
            coinFlyAnimator.SetCoinCount(value);
        }

        public void SetCurrentOffer(string productId)
        {
            currentOffer.gameObject.SetActive(productId != null);
            if (productId != null)
            {
                currentOffer.SetProduct(productId);
                currentOfferTitleText.SetText(ProgressiveOfferService.IsProgressiveProduct(productId)
                    ? ProgressiveOfferTitle
                    : StarterPackTitle);
            }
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