using System;
using General;
using UI.General;

namespace Shop
{
    public class ProgressiveOfferPresenter : BasePresenter<ProgressiveOfferView>
    {
        private IUIService _uiService;
        private ProgressiveOfferService _offerService;
        private string _productId;
        private long _lastRefreshSecond = -1;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _offerService = new ProgressiveOfferService();
            View.PurchaseClicked += OnPurchaseClicked;
            View.CloseClicked += OnCloseClicked;
            View.AvailabilityRefreshRequested += OnAvailabilityRefreshRequested;
        }

        public override void ViewShown()
        {
            if (!_offerService.TryGetAvailableOffer(out _productId, out _))
            {
                _uiService.HidePopup<ProgressiveOfferPresenter>();
                return;
            }

            View.SetProduct(_productId);
            _offerService.MarkShown();
        }

        private void OnPurchaseClicked()
        {
            if (!_offerService.TryGetAvailableOffer(out var productId, out _) || productId != _productId)
            {
                _uiService.HidePopup<ProgressiveOfferPresenter>();
                return;
            }

            OfferPurchase.Buy(_productId, View.PurchaseTransform, () =>
            {
                _offerService.RecordPurchase(_productId);
                _uiService.HidePopup<ProgressiveOfferPresenter>();
            });
        }

        private void OnCloseClicked()
        {
            _uiService.HidePopup<ProgressiveOfferPresenter>();
        }

        private void OnAvailabilityRefreshRequested()
        {
            var currentSecond = DateTime.Now.Ticks / TimeSpan.TicksPerSecond;
            if (currentSecond == _lastRefreshSecond)
                return;

            _lastRefreshSecond = currentSecond;
            if (!_offerService.TryGetAvailableOffer(out var productId, out _) || productId != _productId)
                _uiService.HidePopup<ProgressiveOfferPresenter>();
        }

        public override void Cleanup()
        {
            View.PurchaseClicked -= OnPurchaseClicked;
            View.CloseClicked -= OnCloseClicked;
            View.AvailabilityRefreshRequested -= OnAvailabilityRefreshRequested;
            base.Cleanup();
        }
    }
}
