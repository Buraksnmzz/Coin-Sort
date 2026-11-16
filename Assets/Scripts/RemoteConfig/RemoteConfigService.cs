using System;
using Collectible;
using GameConfig;
using General;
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
                ApplyInt(root, "daily_reward_amount_1", v => _remoteConfigModel.dailyRewardAmount1 = v);
                ApplyInt(root, "daily_reward_amount_2", v => _remoteConfigModel.dailyRewardAmount2 = v);
                ApplyInt(root, "daily_reward_amount_3", v => _remoteConfigModel.dailyRewardAmount3 = v);
                ApplyInt(root, "daily_reward_amount_4", v => _remoteConfigModel.dailyRewardAmount4 = v);
                ApplyInt(root, "one_hour_reward_amount", v => _remoteConfigModel.oneHourRewardCoins = v);
                ApplyInt(root, "starting_coins", v => _remoteConfigModel.StartingCoins = v);
                ApplyInt(root, "win_reward_coins", v => _remoteConfigModel.winRewardCoins = v);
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
                ApplyInt(root, "booster_coin_amount", v => _remoteConfigModel.boosterCoinAmount = v);
                ApplyInt(root, "booster_video_amount", v => _remoteConfigModel.boosterVideoAmount = v);
                ApplyInt(root, "lives_coin_cost", v => _remoteConfigModel.livesCoinCost = v);
                ApplyInt(root, "rainbow_unlock_level", v => _remoteConfigModel.rainbowUnlockLevel = v);
                ApplyInt(root, "hidden_unlock_level", v => _remoteConfigModel.hiddenUnlockLevel = v);
                ApplyInt(root, "sticky_unlock_level", v => _remoteConfigModel.stickyUnlockLevel = v);
                ApplyInt(root, "iced_unlock_level", v => _remoteConfigModel.icedUnlockLevel = v);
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
