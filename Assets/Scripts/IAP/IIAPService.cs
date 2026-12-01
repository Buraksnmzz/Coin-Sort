using System;
using General;

namespace IAP
{
    public interface IIAPService : IService
    {
        void Purchase(string productId,  Action<bool> onComplete);
        string GetLocalizedPrice(string productId);
        bool IsPurchased(string productId);
        void RestorePurchasesIOS();
        bool IsInitialized { get; }
    }
}