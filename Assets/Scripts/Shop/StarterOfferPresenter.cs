using General;
using SavedData;
using UI.General;
using UI.Settings;

namespace Shop
{
    public class StarterOfferPresenter : BasePresenter<StarterOfferView>
    {
        private IUIService _uiService;
        private ISavedDataService _savedDataService;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            View.Purchased += OnPurchased;
            View.CloseClicked += OnCloseClicked;
        }

        public override void ViewShown()
        {
            View.Refresh();
        }

        private void OnCloseClicked()
        {
            _uiService.HidePopup<StarterOfferPresenter>();
        }

        private void OnPurchased()
        {
            var settings = _savedDataService.GetModel<SettingsModel>();
            settings.StarterOfferPurchased = true;
            _savedDataService.SaveData(settings);
            _uiService.HidePopup<StarterOfferPresenter>();
        }

        public override void Cleanup()
        {
            View.Purchased -= OnPurchased;
            View.CloseClicked -= OnCloseClicked;
            base.Cleanup();
        }
    }
}
