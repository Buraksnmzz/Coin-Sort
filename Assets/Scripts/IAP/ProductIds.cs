using System.Collections.Generic;
using UnityEngine.Purchasing;

namespace IAP
{
    // Central place to keep product id strings used across the project.
    // Replace the placeholder ids below with the real ids from your store/catalog.
    public static class ProductIds
    {
        public const string CoinPack1 = "coinsort_pack_1";
        public const string CoinPack2 = "coinsort_pack_2";
        public const string CoinPack3 = "coinsort_pack_3";
        public const string CoinPack4 = "coinsort_pack_4";
        public const string CoinPack5 = "coinsort_pack_5";
        public const string CoinPack6 = "coinsort_pack_6";
        public const string NoAdsOnly = "coinsort_noads";
        public const string NoAdsPack = "coinsort_noads_pack";
        public const string BeginnerPack = "coinsort_beginner_pack"; 
        public const string ProPack = "coinsort_pro_pack"; 
        public const string MasterPack = "coinsort_master_pack"; 
        public const string ChampionPack = "coinsort_champion_pack"; 
        public const string EndGameOffer = "coinsort_end_game_offer";
        public const string WelcomeOffer = "coinsort_welcome_offer";
        public const string StarterTier1 = "coinsort_starter_tier_1";
        public const string StarterTier2 = "coinsort_starter_tier_2";
        public const string StarterTier3 = "coinsort_starter_tier_3";
        public const string StarterTier4 = "coinsort_starter_tier_4";
        public const string ProgressiveTier1 = "coinsort_progressive_tier_1";
        public const string ProgressiveTier2 = "coinsort_progressive_tier_2";
        public const string ProgressiveTier3 = "coinsort_progressive_tier_3";
        public const string ProgressiveTier4 = "coinsort_progressive_tier_4";
        public const string ProgressiveTier5 = "coinsort_progressive_tier_5";
        public const string ProgressiveTier6 = "coinsort_progressive_tier_6";
        public const string DailyChallengeUnlockAllDays = "coinsort_daily_challenge_unlock_all_days";

        public static readonly string[] StarterOfferIds =
        {
            StarterTier1,
            StarterTier2,
            StarterTier3,
            StarterTier4
        };

        public static readonly Dictionary<string, ProductType> ProductTypeMap = new Dictionary<string, ProductType>
        {
            { CoinPack1, ProductType.Consumable },
            { CoinPack2, ProductType.Consumable },
            { CoinPack3, ProductType.Consumable },
            { CoinPack4, ProductType.Consumable },
            { CoinPack5, ProductType.Consumable },
            { CoinPack6, ProductType.Consumable },
            { ProPack, ProductType.Consumable },
            { MasterPack, ProductType.Consumable },
            { ChampionPack, ProductType.Consumable },
            { NoAdsOnly, ProductType.NonConsumable },
            { NoAdsPack, ProductType.NonConsumable },
            { BeginnerPack, ProductType.NonConsumable },
            { EndGameOffer, ProductType.Consumable },
            { WelcomeOffer, ProductType.NonConsumable },
            { StarterTier1, ProductType.NonConsumable },
            { StarterTier2, ProductType.NonConsumable },
            { StarterTier3, ProductType.NonConsumable },
            { StarterTier4, ProductType.NonConsumable },
            { ProgressiveTier1, ProductType.Consumable },
            { ProgressiveTier2, ProductType.Consumable },
            { ProgressiveTier3, ProductType.Consumable },
            { ProgressiveTier4, ProductType.Consumable },
            { ProgressiveTier5, ProductType.Consumable },
            { ProgressiveTier6, ProductType.Consumable },
            { DailyChallengeUnlockAllDays, ProductType.NonConsumable }
        };
    }
}