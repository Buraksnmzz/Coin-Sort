using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DailyReward
{
    public class DailyRewardCard : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI rewardAmountText;
        [SerializeField] private GameObject notReadyImage;
        [SerializeField] private GameObject freeWithVideoImage;
        [SerializeField] private GameObject claimedImage;
        [SerializeField] private GameObject currentRewardIndicator;
        [SerializeField] private GameObject rewardCompletedIndicator;
        [SerializeField] private Button cardButton;

        public event Action<int> Clicked;

        private int _cardIndex;

        private void Awake()
        {
            cardButton.onClick.AddListener(OnCardClicked);
        }

        public void SetState(int cardIndex, string rewardText, DailyRewardCardState state)
        {
            _cardIndex = cardIndex;
            rewardAmountText.text = rewardText;

            var isFreeWithVideo = state == DailyRewardCardState.FreeWithVideo;
            var isNotReady = state == DailyRewardCardState.NotReady;
            var isClaimed = state == DailyRewardCardState.Claimed;
            freeWithVideoImage.SetActive(isFreeWithVideo);
            notReadyImage.SetActive(isNotReady);
            claimedImage.SetActive(isClaimed);
            currentRewardIndicator.SetActive(isFreeWithVideo);
            rewardCompletedIndicator.SetActive(isClaimed);
            cardButton.interactable = isFreeWithVideo;
        }

        private void OnCardClicked()
        {
            Clicked?.Invoke(_cardIndex);
        }
    }

    public enum DailyRewardCardState
    {
        FreeWithVideo,
        NotReady,
        Claimed
    }
}