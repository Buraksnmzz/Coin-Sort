using General;
using SavedData;
using UI.General;
using UI.Settings;

namespace Shop
{
    public class OfferDisplayService
    {
        private const int WelcomeFirstLevel = 3;
        private const int StarterFirstLevel = 6;

        private readonly ISavedDataService _savedDataService = ServiceLocator.GetService<ISavedDataService>();
        private readonly IUIService _uiService = ServiceLocator.GetService<IUIService>();

        public void ShowForLevel(int level, bool isNewSession)
        {
            var settings = _savedDataService.GetModel<SettingsModel>();
            if (level == WelcomeFirstLevel && !settings.WelcomeOfferPurchased &&
                !settings.WelcomeOfferFirstShown && settings.LastWelcomeOfferShownUtcTicks == 0)
            {
                if (_uiService.ShowPopup<WelcomeOfferPresenter>() != null)
                {
                    settings.WelcomeOfferFirstShown = true;
                    _savedDataService.SaveData(settings);
                }
                return;
            }

            if (!settings.StarterOfferPurchased && level >= StarterFirstLevel &&
                (isNewSession || !settings.StarterOfferFirstShown))
            {
                if (_uiService.ShowPopup<StarterOfferPresenter>() != null)
                {
                    settings.StarterOfferFirstShown = true;
                    _savedDataService.SaveData(settings);
                }
            }
        }
    }
}
