using System;
using Booster;
using Collectible;
using General;
using General.EventDispatcher;
using IAP;
using Lives;
using SavedData;
using UI.General;
using UI.Settings;
using UI.Shop;
using UnityEngine;

namespace Shop
{
    public static class OfferPurchase
    {
        private static bool _purchasePending;

        public static CatalogProduct GetReward(string productId)
        {
            var config = ServiceLocator.GetService<ISavedDataService>().GetModel<GameConfig.RemoteConfigModel>();
            return ProductRewardResolver.Resolve(config, productId);
        }

        public static void Buy(string productId, Transform buttonTransform, Action onPurchased)
        {
            if (_purchasePending)
                return;

            _purchasePending = true;
            ServiceLocator.GetService<IIAPService>().Purchase(productId, success =>
            {
                _purchasePending = false;
                if (!success)
                    return;

                var reward = GetReward(productId);
                var savedData = ServiceLocator.GetService<ISavedDataService>();
                var coins = savedData.GetModel<CollectibleModel>();
                coins.TotalGolds += reward.coins;
                savedData.SaveData(coins);

                var boosters = ServiceLocator.GetService<IBoosterService>();
                boosters.AddAmount(BoosterType.Shuffle, reward.fans);
                boosters.AddAmount(BoosterType.Hand, reward.hands);
                boosters.AddAmount(BoosterType.Hammer, reward.hammers);
                if (reward.unlimitedLivesDurationHours > 0)
                    ServiceLocator.GetService<ILivesService>().AddUnlimitedLives(reward.unlimitedLivesDurationHours);

                if (reward.removeAds)
                {
                    var settings = savedData.GetModel<SettingsModel>();
                    settings.IsNoAds = true;
                    savedData.SaveData(settings);
                    ServiceLocator.GetService<IEventDispatcherService>().Dispatch(new BannerVisibilityChangedSignal(false));
                }

                onPurchased?.Invoke();
                ServiceLocator.GetService<IUIService>().ShowPopup<ShopRewardPresenter, ShopRewardData>(new ShopRewardData
                {
                    coinReward = reward.coins,
                    fanReward = reward.fans,
                    handReward = reward.hands,
                    hammerReward = reward.hammers,
                    livesReward = reward.unlimitedLivesDurationHours,
                    isNoAds = reward.removeAds,
                    isOffer = true,
                    rewardType = RewardType.Pack,
                    purchaseButtonTransform = buttonTransform
                });
                var dispatcher = ServiceLocator.GetService<IEventDispatcherService>();
                dispatcher.Dispatch(new CoinChangedSignal());
                dispatcher.Dispatch(new BoosterAmountChangedSignal());
                dispatcher.Dispatch(new RewardGivenSignal(buttonTransform));
            });
        }
    }
}
