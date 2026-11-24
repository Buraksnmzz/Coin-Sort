using General.EventDispatcher;
using UnityEngine;

namespace Shop
{
    public class ShopRewardClosedSignal : ISignal
    {
        public bool isNoAdsOnly;
        public Transform PurchaseButtonTransform;

        public ShopRewardClosedSignal(bool isNoAdsOnly, Transform purchaseButtonTransform)
        {
            this.isNoAdsOnly = isNoAdsOnly;
            PurchaseButtonTransform = purchaseButtonTransform;
        }
    }
}