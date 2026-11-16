using General;
using UI.General;

namespace Booster
{
    public class BoosterUnlockPresenter: BasePresenterWithData<BoosterUnlockView, BoosterUnlockData>
    {
        private const int UnlockRewardAmount = 1;

        private IBoosterService _boosterService;
        private IUIService _uiService;

        protected override void OnInitialize()
        {
            _boosterService = ServiceLocator.GetService<IBoosterService>();
            _uiService = ServiceLocator.GetService<IUIService>();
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
            _boosterService.TryClaimUnlockReward(Data.BoosterType, UnlockRewardAmount);
            _uiService.HidePopup<BoosterUnlockPresenter>();
        }
    }
}