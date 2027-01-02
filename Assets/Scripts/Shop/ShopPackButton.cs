using System;
using Booster;
using Collectible;
using General;
using IAP;
using JetBrains.Annotations;
using Lives;
using UI.Settings;
using UI.Shop;
using TMPro;
using UnityEngine;

namespace Shop
{
    public class ShopPackButton: ShopPurchaseButton
    {
        [SerializeField] private bool hasNoAds;
        [SerializeField] private bool isOffer;
        [SerializeField] private GameObject noAdsImage;
        [SerializeField][CanBeNull] private TextMeshProUGUI fanAmountText;
        [SerializeField][CanBeNull] private TextMeshProUGUI handAmountText;
        [SerializeField][CanBeNull] private TextMeshProUGUI hammerAmountText;
        [SerializeField][CanBeNull] private TextMeshProUGUI livesDurationText;

        public event Action Purchased;

        public void Refresh()
        {
            SetPurchaseValue();
            SetRewardValue();
        }

        public override void SetRewardValue()
        {
            base.SetRewardValue();
            var reward = GetProductReward();
            fanAmountText?.SetText("x" + reward.fans.ToString());
            handAmountText?.SetText("x" + reward.hands.ToString());
            hammerAmountText?.SetText("x" + reward.hammers.ToString());
            livesDurationText?.SetText(reward.unlimitedLivesDurationHours.ToString() + "h");
            if (isOffer && noAdsImage != null)
                noAdsImage.SetActive(reward.removeAds && !SavedDataService.GetModel<SettingsModel>().IsNoAds);
        }

        protected override void OnPurchaseClicked()
        {
            if (isOffer)
            {
                if (ProgressiveOfferService.IsProgressiveProduct(productId) &&
                    (!new ProgressiveOfferService().TryGetAvailableOffer(out var availableProductId, out _) ||
                     availableProductId != productId))
                {
                    Debug.LogWarning($"Progressive offer is no longer available: {productId}");
                    return;
                }

                OfferPurchase.Buy(productId, transform, () => Purchased?.Invoke());
                return;
            }

            base.OnPurchaseClicked();
        }

        protected override void GiveReward(bool success)
        {
            if (!success)
                return;

            var reward = GetProductReward();
            var coins = SavedDataService.GetModel<CollectibleModel>();
            coins.TotalGolds += reward.coins;
            SavedDataService.SaveData(coins);

            var boosters = ServiceLocator.GetService<IBoosterService>();
            boosters.AddAmount(BoosterType.Shuffle, reward.fans);
            boosters.AddAmount(BoosterType.Hand, reward.hands);
            boosters.AddAmount(BoosterType.Hammer, reward.hammers);
            if (reward.unlimitedLivesDurationHours > 0)
                ServiceLocator.GetService<ILivesService>().AddUnlimitedLives(reward.unlimitedLivesDurationHours);

            var grantsNoAds = GrantsNoAds(reward);
            if (grantsNoAds)
            {
                var settings = SavedDataService.GetModel<SettingsModel>();
                settings.IsNoAds = true;
                SavedDataService.SaveData(settings);
                EventDispatcherService.Dispatch(new BannerVisibilityChangedSignal(false));
            }

            UIService.ShowPopup<ShopRewardPresenter, ShopRewardData>(new ShopRewardData
            {
                coinReward = reward.coins,
                fanReward = reward.fans,
                handReward = reward.hands,
                hammerReward = reward.hammers,
                livesReward = reward.unlimitedLivesDurationHours,
                isNoAds = grantsNoAds,
                rewardType = RewardType.Pack,
                purchaseButtonTransform = transform
            });
            EventDispatcherService.Dispatch(new CoinChangedSignal());
            EventDispatcherService.Dispatch(new BoosterAmountChangedSignal());
            EventDispatcherService.Dispatch(new RewardGivenSignal(transform));
            Purchased?.Invoke();
        }

        protected virtual bool GrantsNoAds(CatalogProduct reward)
        {
            return hasNoAds || reward.removeAds;
        }
    }
}