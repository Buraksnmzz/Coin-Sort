using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    public class ShopRewardView: BaseView
    {
        [SerializeField] private GameObject packReward;
        [SerializeField] private GameObject noAdsReward;
        [SerializeField] private GameObject coinReward;
        [SerializeField] private GameObject dailyChallengeReward;
        [SerializeField] TextMeshProUGUI packFanAmountText;
        [SerializeField] TextMeshProUGUI packHandAmountText;
        [SerializeField] TextMeshProUGUI packHammerAmountText;
        [SerializeField] TextMeshProUGUI packCoinAmountText;
        [SerializeField] TextMeshProUGUI packLivesAmountText;
        [SerializeField] TextMeshProUGUI coinOnlyAmountText;
        [SerializeField] Button okButton;
        [SerializeField] GameObject packNoAdsObject;
        
        public event Action OkClicked;

        private void Start()
        {
            okButton.onClick.AddListener(()=>OkClicked?.Invoke());
        }

        public override void Show()
        {
            base.Show();
        }

        public void HideAllRewards()
        {
            packReward.SetActive(false);
            noAdsReward.SetActive(false);
            coinReward.SetActive(false);
            dailyChallengeReward.SetActive(false);
        }

        public void ShowNoAds()
        {
            noAdsReward.SetActive(true);
        }

        public void ShowPack(int dataCoinReward, int fanReward, int  handReward, int hammerReward, int livesReward, bool isNoAds)
        {
            packReward.SetActive(true);
            packCoinAmountText.text = dataCoinReward.ToString();
            packFanAmountText.text = "x" + fanReward.ToString();
            packHandAmountText.text = "x" + handReward.ToString();
            packHammerAmountText.text = "x" + hammerReward.ToString();
            packLivesAmountText.text = livesReward.ToString() + "h";
            packNoAdsObject.SetActive(isNoAds);
        }

        public void ShowCoin(int dataCoinReward)
        {
            coinReward.SetActive(true);
            coinOnlyAmountText.text = dataCoinReward.ToString();
        }

        public void ShowDailyChallenge()
        {
            dailyChallengeReward.SetActive(true);
        }
    }
}