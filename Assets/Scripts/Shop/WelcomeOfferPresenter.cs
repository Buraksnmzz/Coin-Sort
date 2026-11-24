using DG.Tweening;
using General;
using SavedData;
using UI.General;
using UI.Settings;

namespace Shop
{
    public class WelcomeOfferPresenter : BasePresenter<WelcomeOfferView>
    {
        private Tween _closeDelay;
        private IUIService _uiService;
        private ISavedDataService _savedDataService;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            View.PurchaseClicked += OnPurchaseClicked;
            View.CloseClicked += OnCloseClicked;
        }

        public override void ViewShown()
        {
            View.Refresh();
            _closeDelay?.Kill();
            _closeDelay = DOVirtual.DelayedCall(3f, View.EnableClose);
        }

        public override void ViewHidden()
        {
            _closeDelay?.Kill();
        }

        private void OnCloseClicked()
        {
            _uiService.HidePopup<WelcomeOfferPresenter>();
        }

        private void OnPurchaseClicked()
        {
            OfferPurchase.Buy(IAP.ProductIds.WelcomeOffer, View.PurchaseTransform, () =>
            {
                var settings = _savedDataService.GetModel<SettingsModel>();
                settings.WelcomeOfferPurchased = true;
                _savedDataService.SaveData(settings);
                _uiService.HidePopup<WelcomeOfferPresenter>();
            });
        }

        public override void Cleanup()
        {
            _closeDelay?.Kill();
            View.PurchaseClicked -= OnPurchaseClicked;
            View.CloseClicked -= OnCloseClicked;
            base.Cleanup();
        }
    }
}
