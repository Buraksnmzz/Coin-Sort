using IAP;
using SavedData;

namespace GameConfig
{
    public class RemoteConfigModel : IModel
    {
        public string rateTriggerLevels = "5,20,50";
        public readonly int shopCoinReward1 = 300;
        public readonly int shopCoinReward2 = 1500;
        public readonly int shopCoinReward3 = 3000;
        public readonly int shopCoinReward4 = 7500;
        public readonly int shopCoinReward5 = 15000;
        public readonly int shopCoinReward6 = 30000;
        public int dailyRewardAmount1 = 25;
        public int dailyRewardAmount2 = 40;
        public int dailyRewardAmount3 = 75;
        public int dailyRewardAmount4 = 150;
        public int oneHourRewardCoins = 10;
        public int StartingCoins { get; set; } = 100;
        public int winRewardCoins = 10;
        public int dailyChallengeDay3CoinReward = 30;
        public int dailyChallengeDay7CoinReward = 50;
        public int dailyChallengeDay15CoinReward = 100;
        public int dailyChallengeMonthEndCoinReward = 300;
        public int dailyChallengeContinueMoveAmount = 5;
        public int dailyChallengeContinueTimeSeconds = 15;
        public int dailyChallengeUnlockLevel = 5;
        public int tournamentUnlockLevel = 22;
        public int tournamentWinCoinPrize = 2500;
        public CatalogProduct noAdsPackReward = new CatalogProduct
        {
            id = ProductIds.NoAdsPack,
            coins = 1000,
            fans = 1,
            hands = 1,
            hammers = 1,
            removeAds = true
        };
        public CatalogProduct beginnerPackReward = new CatalogProduct
        {
            id = ProductIds.BeginnerPack,
            coins = 900,
            fans = 1,
            hands = 1,
            hammers = 1,
            unlimitedLivesDurationHours = 1,
            removeAds = false
        };
        public CatalogProduct proPackReward = new CatalogProduct
        {
            id = ProductIds.ProPack,
            coins = 3300,
            fans = 2,
            hands = 2,
            hammers = 2,
            unlimitedLivesDurationHours = 2,
            removeAds = false
        };
        public CatalogProduct masterPackReward = new CatalogProduct
        {
            id = ProductIds.MasterPack,
            coins = 10000,
            fans = 4,
            hands = 4,
            hammers = 4,
            unlimitedLivesDurationHours = 6,
            removeAds = false
        };
        public CatalogProduct championPackReward = new CatalogProduct
        {
            id = ProductIds.ChampionPack,
            coins = 25000,
            fans = 10,
            hands = 10,
            hammers = 10,
            unlimitedLivesDurationHours = 12,
            removeAds = false
        };
        public CatalogProduct endGameOfferReward = new CatalogProduct
        {
            id = ProductIds.EndGameOffer, coins = 600, fans = 1, hands = 1, hammers = 1,
            unlimitedLivesDurationHours = 1
        };
        public CatalogProduct welcomeOfferReward = new CatalogProduct
        {
            id = ProductIds.WelcomeOffer, coins = 700, fans = 2, hands = 2, hammers = 2,
            unlimitedLivesDurationHours = 2
        };
        public CatalogProduct starterTier1Reward = new CatalogProduct
        {
            id = ProductIds.StarterTier1, coins = 500, fans = 1, hands = 1, hammers = 1
        };
        public CatalogProduct starterTier2Reward = new CatalogProduct
        {
            id = ProductIds.StarterTier2, coins = 1000, fans = 3, hands = 3, hammers = 3,
            unlimitedLivesDurationHours = 1
        };
        public CatalogProduct starterTier3Reward = new CatalogProduct
        {
            id = ProductIds.StarterTier3, coins = 2000, fans = 5, hands = 5, hammers = 5,
            unlimitedLivesDurationHours = 2, removeAds = true
        };
        public CatalogProduct starterTier4Reward = new CatalogProduct
        {
            id = ProductIds.StarterTier4, coins = 3500, fans = 9, hands = 9, hammers = 9,
            unlimitedLivesDurationHours = 3, removeAds = true
        };
        public CatalogProduct progressiveTier1Reward = new CatalogProduct
        {
            id = ProductIds.ProgressiveTier1, coins = 2000, fans = 2, hands = 2, hammers = 2, unlimitedLivesDurationHours = 2
        };
        public CatalogProduct progressiveTier2Reward = new CatalogProduct
        {
            id = ProductIds.ProgressiveTier2, coins = 3500, fans = 3, hands = 3, hammers = 3, unlimitedLivesDurationHours = 3
        };
        public CatalogProduct progressiveTier3Reward = new CatalogProduct
        {
            id = ProductIds.ProgressiveTier3, coins = 6000, fans = 4, hands = 4, hammers = 4, unlimitedLivesDurationHours = 6
        };
        public CatalogProduct progressiveTier4Reward = new CatalogProduct
        {
            id = ProductIds.ProgressiveTier4, coins = 8000, fans = 6, hands = 6, hammers = 6, unlimitedLivesDurationHours = 12
        };
        public CatalogProduct progressiveTier5Reward = new CatalogProduct
        {
            id = ProductIds.ProgressiveTier5, coins = 15000, fans = 10, hands = 10, hammers = 10, unlimitedLivesDurationHours = 24
        };
        public CatalogProduct progressiveTier6Reward = new CatalogProduct
        {
            id = ProductIds.ProgressiveTier6, coins = 25000, fans = 18, hands = 18, hammers = 18, unlimitedLivesDurationHours = 36
        };
        public int unlockableSlotCoinCost = 600;
        public int rentableSlotCoinCost = 250;
        public int shuffleCost = 250;
        public bool isHardnessConfigActive = true;
        public int rainbowUnlockLevel = 7;
        public int hiddenUnlockLevel = 13;
        public int stickyUnlockLevel = 37;
        public int icedUnlockLevel = 53;
        public bool isDdaActive = true;
        public int ddaStartLevel = 22;
        public float ddaStartingValue = 0.35f;
        public int shuffleBoosterUnlockLevel = 2;
        public int hammerBoosterUnlockLevel = 4;
        public int handBoosterUnlockLevel = 5;
        public int shuffleBoosterCoinCost = 250;
        public int hammerBoosterCoinCost = 270;
        public int handBoosterCoinCost = 330;
        public int swapBoosterCoinCost = 200;
        public int boosterCoinAmount = 3;
        public int boosterVideoAmount = 1;
        public int livesCoinCost = 500;

        public string hardnessConfig = @"{
    ""levels"": [
        { ""level_id"": 5, ""auto_merge_a"": 0.5 },
        { ""level_id"": 14, ""auto_merge_a"": 0.5 },
        { ""level_id"": 17, ""auto_merge_a"": 0.5 },
        { ""level_id"": 28, ""hard_deal_a"": 0.13 },
        { ""level_id"": 32, ""auto_merge_a"": 0.5 },
        { ""level_id"": 42, ""auto_merge_a"": 0.5 },
        { ""level_id"": 52, ""hard_deal_a"": 0.5 },
        { ""level_id"": 53, ""magic_deal_a"": 0.2 },
        { ""level_id"": 61, ""magic_deal_a"": 0.3 },
        { ""level_id"": 67, ""magic_deal_a"": 0.85 },
        { ""level_id"": 94, ""magic_deal_a"": 0.85 },
        { ""level_id"": 98, ""smart_deal_a"": 1 },
        { ""level_id"": 109, ""smart_deal_a"": 0.5 },
        { ""level_id"": 112, ""auto_merge_a"": 0.5 },
        { ""level_id"": 115, ""magic_deal_a"": 0.3 },
        { ""level_id"": 118, ""magic_deal_a"": 0.85 },
        { ""level_id"": 121, ""smart_deal_a"": 0.5 },
        { ""level_id"": 125, ""magic_deal_a"": 0.2 },
        { ""level_id"": 129, ""auto_merge_a"": 0.5 },
        { ""level_id"": 133, ""magic_deal_a"": 0.3 },
        { ""level_id"": 139, ""magic_deal_a"": 0.85 },
        { ""level_id"": 142, ""smart_deal_a"": 0.5 },
        { ""level_id"": 148, ""hard_deal_a"": 0.5 },
        { ""level_id"": 149, ""magic_deal_a"": 0.2 },
        { ""level_id"": 153, ""auto_merge_a"": 0.5 },
        { ""level_id"": 157, ""magic_deal_a"": 0.3 },
        { ""level_id"": 163, ""magic_deal_a"": 0.85 },
        { ""level_id"": 166, ""smart_deal_a"": 0.5 },
        { ""level_id"": 173, ""magic_deal_a"": 0.2 },
        { ""level_id"": 177, ""auto_merge_a"": 0.5 },
        { ""level_id"": 181, ""magic_deal_a"": 0.3 },
        { ""level_id"": 187, ""magic_deal_a"": 0.85 },
        { ""level_id"": 190, ""smart_deal_a"": 0.5 },
        { ""level_id"": 196, ""hard_deal_a"": 0.55 },
        { ""level_id"": 197, ""magic_deal_a"": 0.2 },
        { ""level_id"": 201, ""auto_merge_a"": 0.5 },
        { ""level_id"": 205, ""magic_deal_a"": 0.3 },
        { ""level_id"": 211, ""magic_deal_a"": 0.85 },
        { ""level_id"": 214, ""smart_deal_a"": 0.5 },
        { ""level_id"": 220, ""hard_deal_a"": 0.6 },
        { ""level_id"": 221, ""magic_deal_a"": 0.2 }
    ]
}";
    }
}