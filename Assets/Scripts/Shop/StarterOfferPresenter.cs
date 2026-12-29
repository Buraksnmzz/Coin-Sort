using General;
using General.EventDispatcher;
using IAP;
using SavedData;
using UI.General;
using UI.Settings;

namespace Shop
{
    public class StarterOfferPresenter : BasePresenter<StarterOfferView>
    {
        private IUIService _uiService;
        private ISavedDataService _savedDataService;
        private IEventDispatcherService _eventDispatcherService;
        private IIAPService _iapService;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _iapService = ServiceLocator.GetService<IIAPService>();
            View.Purchased += OnPurchased;
            View.CloseClicked += OnCloseClicked;
        }

        public override void ViewShown()
        {
            var settings = _savedDataService.GetModel<SettingsModel>();
            if (!_iapService.IsInitialized || settings.StarterOfferPurchased ||
                System.Array.Exists(ProductIds.StarterOfferIds, _iapService.IsPurchased))
            {
                _uiService.HidePopup<StarterOfferPresenter>();
                return;
            }

            View.Refresh();
        }

        private void OnCloseClicked()
        {
            _uiService.HidePopup<StarterOfferPresenter>();
            _eventDispatcherService.Dispatch(new StarterOfferClosedSignal());
        }

        private void OnPurchased()
        {
            var settings = _savedDataService.GetModel<SettingsModel>();
            settings.StarterOfferPurchased = true;
            _savedDataService.SaveData(settings);
            _uiService.HidePopup<StarterOfferPresenter>();
            _eventDispatcherService.Dispatch(new StarterOfferClosedSignal());
        }

        public override void Cleanup()
        {
            View.Purchased -= OnPurchased;
            View.CloseClicked -= OnCloseClicked;
            base.Cleanup();
        }

    }

    public sealed class StarterOfferClosedSignal : ISignal
    {
    }
}
