using General;
using General.EventDispatcher;
using UI.General;
using UI.Shop;
using UnityEngine.AI;

namespace Shop
{
    public class ShopRewardPresenter: BasePresenterWithData<ShopRewardView, ShopRewardData>
    {
        IEventDispatcherService _eventDispatcher;
        IUIService _uiService;
        protected override void OnInitialize()
        {
            base.OnInitialize();
            _eventDispatcher = ServiceLocator.GetService<IEventDispatcherService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            View.OkClicked += OnOkClicked;
        }

        private void OnOkClicked()
        {
            _uiService.HidePopup<ShopRewardPresenter>();
            Data.closed?.Invoke();
            if (!Data.isOffer)
                _eventDispatcher.Dispatch(new ShopRewardClosedSignal(Data.rewardType == RewardType.NoAds, Data.purchaseButtonTransform));
        }

        protected override void OnDataSet()
        {
            base.OnDataSet();
            View.HideAllRewards();
            if (Data.rewardType == RewardType.NoAds)
                View.ShowNoAds();
            else if (Data.rewardType == RewardType.Pack)
                View.ShowPack(Data.coinReward, Data.fanReward,  Data.handReward, Data.hammerReward, Data.livesReward, Data.isNoAds);
            else if (Data.rewardType == RewardType.Coin)
                View.ShowCoin(Data.coinReward);
            else if (Data.rewardType == RewardType.DailyChallenge)
                View.ShowDailyChallenge();
        }
    }
}