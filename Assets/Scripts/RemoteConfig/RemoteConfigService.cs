using System;
using Collectible;
using GameConfig;
using General;
using IAP;
using Newtonsoft.Json.Linq;
using SavedData;
using UnityEngine;

namespace RemoteConfig
{
    public class RemoteConfigService : IRemoteConfigService
    {
        private readonly ISavedDataService _savedDataService;
        private readonly RemoteConfigModel _remoteConfigModel;

        public RemoteConfigService()
        {
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _remoteConfigModel = _savedDataService.GetModel<RemoteConfigModel>();
        }

        public bool ApplyFromRemoteConfigJson(string rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson) || rawJson == "{}")
                return false;

            try
            {
                var root = JObject.Parse(rawJson);
                ApplyString(root, "rate_trigger_levels", v => _remoteConfigModel.rateTriggerLevels = v);
                ApplyPack(root, "no_ads_pack_reward", ProductIds.NoAdsPack, true, v => _remoteConfigModel.noAdsPackReward = v);
                ApplyPack(root, "beginner_pack_reward", ProductIds.BeginnerPack, true, v => _remoteConfigModel.beginnerPackReward = v);
                ApplyPack(root, "pro_pack_reward", ProductIds.ProPack, false, v => _remoteConfigModel.proPackReward = v);
                ApplyPack(root, "master_pack_reward", ProductIds.MasterPack, false, v => _remoteConfigModel.masterPackReward = v);
                ApplyPack(root, "champion_pack_reward", ProductIds.ChampionPack, false, v => _remoteConfigModel.championPackReward = v);
                ApplyPack(root, "end_game_offer_reward", ProductIds.EndGameOffer, false, v => _remoteConfigModel.endGameOfferReward = v);
                ApplyPack(root, "welcome_offer_reward", ProductIds.WelcomeOffer, false, v => _remoteConfigModel.welcomeOfferReward = v);
                ApplyPack(root, "starter_tier_1_reward", ProductIds.StarterTier1, false, v => _remoteConfigModel.starterTier1Reward = v);
                ApplyPack(root, "starter_tier_2_reward", ProductIds.StarterTier2, false, v => _remoteConfigModel.starterTier2Reward = v);
                ApplyPack(root, "starter_tier_3_reward", ProductIds.StarterTier3, true, v => _remoteConfigModel.starterTier3Reward = v);
                ApplyPack(root, "starter_tier_4_reward", ProductIds.StarterTier4, true, v => _remoteConfigModel.starterTier4Reward = v);
                ApplyPack(root, "progressive_tier_1_reward", ProductIds.ProgressiveTier1, false, v => _remoteConfigModel.progressiveTier1Reward = v);
                ApplyPack(root, "progressive_tier_2_reward", ProductIds.ProgressiveTier2, false, v => _remoteConfigModel.progressiveTier2Reward = v);
                ApplyPack(root, "progressive_tier_3_reward", ProductIds.ProgressiveTier3, false, v => _remoteConfigModel.progressiveTier3Reward = v);
                ApplyPack(root, "progressive_tier_4_reward", ProductIds.ProgressiveTier4, false, v => _remoteConfigModel.progressiveTier4Reward = v);
                ApplyPack(root, "progressive_tier_5_reward", ProductIds.ProgressiveTier5, false, v => _remoteConfigModel.progressiveTier5Reward = v);
                ApplyPack(root, "progressive_tier_6_reward", ProductIds.ProgressiveTier6, false, v => _remoteConfigModel.progressiveTier6Reward = v);
                ApplyInt(root, "daily_reward_amount_1", v => _remoteConfigModel.dailyRewardAmount1 = v);
                ApplyInt(root, "daily_reward_amount_2", v => _remoteConfigModel.dailyRewardAmount2 = v);
                ApplyInt(root, "daily_reward_amount_3", v => _remoteConfigModel.dailyRewardAmount3 = v);
                ApplyInt(root, "daily_reward_amount_4", v => _remoteConfigModel.dailyRewardAmount4 = v);
                ApplyInt(root, "one_hour_reward_amount", v => _remoteConfigModel.oneHourRewardCoins = v);
                ApplyInt(root, "starting_coins", v => _remoteConfigModel.StartingCoins = v);
                ApplyInt(root, "win_reward_coins", v => _remoteConfigModel.winRewardCoins = v);
                ApplyInt(root, "daily_challenge_day_3_coin_reward", v => _remoteConfigModel.dailyChallengeDay3CoinReward = v);
                ApplyInt(root, "daily_challenge_day_7_coin_reward", v => _remoteConfigModel.dailyChallengeDay7CoinReward = v);
                ApplyInt(root, "daily_challenge_day_15_coin_reward", v => _remoteConfigModel.dailyChallengeDay15CoinReward = v);
                ApplyInt(root, "daily_challenge_month_end_coin_reward", v => _remoteConfigModel.dailyChallengeMonthEndCoinReward = v);
                ApplyInt(root, "daily_challenge_continue_move_amount", v => _remoteConfigModel.dailyChallengeContinueMoveAmount = v);
                ApplyInt(root, "daily_challenge_continue_time_seconds", v => _remoteConfigModel.dailyChallengeContinueTimeSeconds = v);
                ApplyInt(root, "unlockable_slot_coin_cost", v => _remoteConfigModel.unlockableSlotCoinCost = v);
                ApplyInt(root, "rentable_slot_coin_cost", v => _remoteConfigModel.rentableSlotCoinCost = v);
                ApplyInt(root, "shuffle_cost", v => _remoteConfigModel.shuffleCost = v);
                ApplyBool(root, "is_hardness_config_active", v => _remoteConfigModel.isHardnessConfigActive = v);
                ApplyJson(root, "hardness_config", v => _remoteConfigModel.hardnessConfig = v);
                ApplyBool(root, "is_dda_active", v => _remoteConfigModel.isDdaActive = v);
                ApplyInt(root, "dda_start_level", v => _remoteConfigModel.ddaStartLevel = v);
                ApplyFloat(root, "dda_starting_value", v => _remoteConfigModel.ddaStartingValue = v);
                ApplyInt(root, "shuffle_booster_unlock_level", v => _remoteConfigModel.shuffleBoosterUnlockLevel = v);
                ApplyInt(root, "hammer_booster_unlock_level", v => _remoteConfigModel.hammerBoosterUnlockLevel = v);
                ApplyInt(root, "hand_booster_unlock_level", v => _remoteConfigModel.handBoosterUnlockLevel = v);
                ApplyInt(root, "shuffle_booster_coin_cost", v => _remoteConfigModel.shuffleBoosterCoinCost = v);
                ApplyInt(root, "hammer_booster_coin_cost", v => _remoteConfigModel.hammerBoosterCoinCost = v);
                ApplyInt(root, "hand_booster_coin_cost", v => _remoteConfigModel.handBoosterCoinCost = v);
                ApplyInt(root, "swap_booster_coin_cost", v => _remoteConfigModel.swapBoosterCoinCost = v);
                ApplyInt(root, "booster_coin_amount", v => _remoteConfigModel.boosterCoinAmount = v);
                ApplyInt(root, "booster_video_amount", v => _remoteConfigModel.boosterVideoAmount = v);
                ApplyInt(root, "lives_coin_cost", v => _remoteConfigModel.livesCoinCost = v);
                ApplyInt(root, "rainbow_unlock_level", v => _remoteConfigModel.rainbowUnlockLevel = v);
                ApplyInt(root, "hidden_unlock_level", v => _remoteConfigModel.hiddenUnlockLevel = v);
                ApplyInt(root, "sticky_unlock_level", v => _remoteConfigModel.stickyUnlockLevel = v);
                ApplyInt(root, "iced_unlock_level", v => _remoteConfigModel.icedUnlockLevel = v);
                ApplyInt(root, "daily_challenge_unlock_level", v => _remoteConfigModel.dailyChallengeUnlockLevel = v);
                ApplyInt(root, "tournament_unlock_level", v => _remoteConfigModel.tournamentUnlockLevel = v);
                ApplyInt(root, "tournament_win_coin_prize", v => _remoteConfigModel.tournamentWinCoinPrize = v);
                _savedDataService.SaveData(_remoteConfigModel);
                SetCollectibleModel();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[RemoteConfig] Failed to parse/apply RC: " + e.Message);
                return false;
            }
        }
        
        private void SetCollectibleModel()
        {
            if (_savedDataService.HasData<CollectibleModel>())
            {
                return;
            }
            var collectibleModel = _savedDataService.GetModel<CollectibleModel>();
            collectibleModel.TotalGolds = _remoteConfigModel.StartingCoins;
            _savedDataService.SaveData(collectibleModel);
        }

        
        private void ApplyString(JObject root, string key, Action<string> setter)
        {
            if (!root.TryGetValue(key, out var token))
                return;

            var value = token.Type == JTokenType.String ? token.Value<string>() : token.ToString();
            if (string.IsNullOrWhiteSpace(value))
                return;

            setter(value);
        }

        private void ApplyInt(JObject root, string key, Action<int> setter)
        {
            if (!root.TryGetValue(key, out var token))
                return;

            if (!TryReadInt(token, out var value))
                return;

            setter(value);
        }

        private void ApplyBool(JObject root, string key, Action<bool> setter)
        {
            if (!root.TryGetValue(key, out var token))
                return;

            if (token.Type == JTokenType.Boolean)
            {
                setter(token.Value<bool>());
                return;
            }

            if (token.Type == JTokenType.String && bool.TryParse(token.Value<string>(), out var value))
            {
                setter(value);
            }
        }

        private void ApplyJson(JObject root, string key, Action<string> setter)
        {
            if (!root.TryGetValue(key, out var token))
                return;

            var rawJson = token.Type == JTokenType.String ? token.Value<string>() : token.ToString();
            JObject.Parse(rawJson);
            setter(rawJson);
        }

        private static void ApplyPack(JObject root, string key, string productId, bool removeAds, Action<CatalogProduct> setter)
        {
            if (!root.TryGetValue(key, out var token))
                return;

            var packJson = token.Type == JTokenType.String ? JObject.Parse(token.Value<string>()) : (JObject)token;
            foreach (var field in new[] { "coins", "fans", "hands", "hammers", "unlimitedLivesDurationHours" })
            {
                if (!packJson.TryGetValue(field, out var value) || value.Type != JTokenType.Integer)
                    throw new FormatException($"Missing or invalid {field} in remote config pack: {key}");
            }

            var pack = packJson.ToObject<CatalogProduct>();
            if (packJson.ContainsKey("id") || packJson.ContainsKey("removeAds") ||
                pack.coins < 0 || pack.fans < 0 || pack.hands < 0 || pack.hammers < 0 ||
                pack.unlimitedLivesDurationHours < 0)
                throw new FormatException($"Invalid remote config pack: {key}");

            pack.id = productId;
            pack.removeAds = removeAds;
            setter(pack);
        }

        private void ApplyFloat(JObject root, string key, Action<float> setter)
        {
            if (!root.TryGetValue(key, out var token))
                return;

            if (token.Type == JTokenType.Float || token.Type == JTokenType.Integer)
            {
                setter(token.Value<float>());
                return;
            }

            if (token.Type == JTokenType.String && float.TryParse(token.Value<string>(), out var value))
            {
                setter(value);
            }
        }

        private bool TryReadInt(JToken token, out int value)
        {
            if (token.Type == JTokenType.Integer)
            {
                value = token.Value<int>();
                return true;
            }

            if (token.Type == JTokenType.Float)
            {
                value = (int)token.Value<float>();
                return true;
            }

            if (token.Type == JTokenType.String && int.TryParse(token.Value<string>(), out var parsed))
            {
                value = parsed;
                return true;
            }

            value = 0;
            return false;
        }
    }
}
