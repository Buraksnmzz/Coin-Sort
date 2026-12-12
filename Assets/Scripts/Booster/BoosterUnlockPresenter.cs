using General;
using General.EventDispatcher;
using UI.General;

namespace Booster
{
    public class BoosterUnlockPresenter: BasePresenterWithData<BoosterUnlockView, BoosterUnlockData>
    {
        private const int UnlockRewardAmount = 1;

        private IBoosterService _boosterService;
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;

        protected override void OnInitialize()
        {
            _boosterService = ServiceLocator.GetService<IBoosterService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.ClaimButtonClicked += OnClaimButtonClicked;
            View.CloseButtonClicked += OnCloseButtonClicked;
        }

        protected override void OnDataSet()
        {
            View.SetBooster(Data.BoosterType);
        }

        public override void Cleanup()
        {
            View.ClaimButtonClicked -= OnClaimButtonClicked;
            View.CloseButtonClicked -= OnCloseButtonClicked;
            base.Cleanup();
        }

        private void OnClaimButtonClicked()
        {
            ClaimUnlockRewardAndHide();
        }

        private void OnCloseButtonClicked()
        {
            ClaimUnlockRewardAndHide();
        }

        private void ClaimUnlockRewardAndHide()
        {
            if (_boosterService.TryClaimUnlockReward(Data.BoosterType, UnlockRewardAmount))
            {
                _eventDispatcherService.Dispatch(new BoosterAmountChangedSignal());
            }

            _uiService.HidePopup<BoosterUnlockPresenter>();
            _eventDispatcherService.Dispatch(new BoosterUnlockClosedSignal(Data.BoosterType));
        }
    }
}