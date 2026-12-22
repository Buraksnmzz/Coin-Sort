using General;
using General.EventDispatcher;
using UI.General;

namespace Booster
{
    public class BoosterSelectPresenter : BasePresenterWithData<BoosterSelectView, BoosterType>
    {
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.CloseButtonClicked += OnCloseButtonClicked;
        }

        protected override void OnDataSet()
        {
            View.SetBooster(Data);
        }

        public override void Cleanup()
        {
            View.CloseButtonClicked -= OnCloseButtonClicked;
            base.Cleanup();
        }

        private void OnCloseButtonClicked()
        {
            _eventDispatcherService.Dispatch(new BoosterSelectionCancelledSignal(Data));
            _uiService.HidePopup<BoosterSelectPresenter>();
        }
    }
}