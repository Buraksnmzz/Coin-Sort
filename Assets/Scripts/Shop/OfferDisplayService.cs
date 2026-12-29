using General;
using IAP;
using SavedData;
using UI.General;
using UI.Settings;

namespace Shop
{
    public enum OfferDisplayResult
    {
        None,
        Welcome,
        Starter
    }

    public class OfferDisplayService
    {
        private const int WelcomeFirstLevel = 3;
        private const int StarterFirstLevel = 6;

        private readonly ISavedDataService _savedDataService = ServiceLocator.GetService<ISavedDataService>();
        private readonly IUIService _uiService = ServiceLocator.GetService<IUIService>();
        private readonly IIAPService _iapService = ServiceLocator.GetService<IIAPService>();

        public OfferDisplayResult ShowForLevel(int level, bool isNewSession)
        {
            if (!_iapService.IsInitialized)
                return OfferDisplayResult.None;

            var settings = _savedDataService.GetModel<SettingsModel>();
            if (level == WelcomeFirstLevel && !_iapService.IsPurchased(ProductIds.WelcomeOffer) &&
                !settings.WelcomeOfferFirstShown && settings.LastWelcomeOfferShownUtcTicks == 0)
            {
                if (_uiService.ShowPopup<WelcomeOfferPresenter>() != null)
                {
                    settings.WelcomeOfferFirstShown = true;
                    _savedDataService.SaveData(settings);
                    return OfferDisplayResult.Welcome;
                }

                return OfferDisplayResult.None;
            }

            if (!IsStarterOfferPurchased(settings) && level >= StarterFirstLevel &&
                (isNewSession || !settings.StarterOfferFirstShown))
            {
                if (_uiService.ShowPopup<StarterOfferPresenter>() != null)
                {
                    settings.StarterOfferFirstShown = true;
                    _savedDataService.SaveData(settings);
                    return OfferDisplayResult.Starter;
                }
            }

            return OfferDisplayResult.None;
        }

        private bool IsStarterOfferPurchased(SettingsModel settings)
        {
            return settings.StarterOfferPurchased ||
                   System.Array.Exists(ProductIds.StarterOfferIds, _iapService.IsPurchased);
        }
    }
}
