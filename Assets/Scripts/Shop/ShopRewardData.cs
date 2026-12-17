using System;
using UnityEngine;

namespace Shop
{
    public class ShopRewardData
    {
        public int coinReward = 0;
        public int fanReward;
        public int handReward;
        public int hammerReward;
        public int livesReward;
        public bool isNoAds = false;
        public RewardType rewardType;
        public Transform purchaseButtonTransform;
        public bool isOffer;
        public Action closed;
    }

    public enum RewardType
    {
        NoAds,
        Pack,
        Coin,
        DailyChallenge
    }
}