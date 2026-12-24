using System;
using System.Collections.Generic;
using GameConfig;
using UnityEngine.Serialization;

namespace IAP
{
    public static class ProductRewardResolver
    {
        private static readonly Dictionary<string, Func<RemoteConfigModel, CatalogProduct>> PackRewards =
            new Dictionary<string, Func<RemoteConfigModel, CatalogProduct>>
            {
                { ProductIds.NoAdsPack, config => config.noAdsPackReward },
                { ProductIds.BeginnerPack, config => config.beginnerPackReward },
                { ProductIds.ProPack, config => config.proPackReward },
                { ProductIds.MasterPack, config => config.masterPackReward },
                { ProductIds.ChampionPack, config => config.championPackReward },
                { ProductIds.EndGameOffer, config => config.endGameOfferReward },
                { ProductIds.WelcomeOffer, config => config.welcomeOfferReward },
                { ProductIds.StarterTier1, config => config.starterTier1Reward },
                { ProductIds.StarterTier2, config => config.starterTier2Reward },
                { ProductIds.StarterTier3, config => config.starterTier3Reward },
                { ProductIds.StarterTier4, config => config.starterTier4Reward },
                { ProductIds.ProgressiveTier1, config => config.progressiveTier1Reward },
                { ProductIds.ProgressiveTier2, config => config.progressiveTier2Reward },
                { ProductIds.ProgressiveTier3, config => config.progressiveTier3Reward },
                { ProductIds.ProgressiveTier4, config => config.progressiveTier4Reward },
                { ProductIds.ProgressiveTier5, config => config.progressiveTier5Reward },
                { ProductIds.ProgressiveTier6, config => config.progressiveTier6Reward }
            };

        private static readonly Dictionary<string, Func<RemoteConfigModel, int>> CoinRewards =
            new Dictionary<string, Func<RemoteConfigModel, int>>
            {
                { ProductIds.CoinPack1, config => config.shopCoinReward1 },
                { ProductIds.CoinPack2, config => config.shopCoinReward2 },
                { ProductIds.CoinPack3, config => config.shopCoinReward3 },
                { ProductIds.CoinPack4, config => config.shopCoinReward4 },
                { ProductIds.CoinPack5, config => config.shopCoinReward5 },
                { ProductIds.CoinPack6, config => config.shopCoinReward6 }
            };

        public static CatalogProduct Resolve(RemoteConfigModel configModel, string productId)
        {
            if (PackRewards.TryGetValue(productId, out var packReward))
                return packReward(configModel);

            if (CoinRewards.TryGetValue(productId, out var coinReward))
                return new CatalogProduct { id = productId, coins = coinReward(configModel) };

            throw new ArgumentException($"Unknown reward product: {productId}", nameof(productId));
        }
    }

    [Serializable]
    public class CatalogProduct
    {
        public string id;
        public int coins;
        public int fans;
        public int hands;
        public int hammers;
        public int unlimitedLivesDurationHours;
        public bool removeAds;
    }
}
