using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DailyReward
{
    public class DailyRewardCard: MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI rewardAmountText;
        [SerializeField] private GameObject readyImage;
        [SerializeField] private GameObject notReadyImage;
        [SerializeField] private GameObject videoImage;
        [SerializeField] private GameObject lockImage;
        [SerializeField] private GameObject videoLockParentObject;
        [SerializeField] private GameObject currentRewardIndicator;
        [SerializeField] private GameObject rewardCompletedIndicator;
        [SerializeField] private TextMeshProUGUI freeText;
        [SerializeField] private Button cardButton;

        public event Action<int> Clicked;

        private int _cardIndex;

        private void Awake()
        {
            cardButton.onClick.AddListener(OnCardClicked);
        }

        public void SetState(int cardIndex, int rewardAmount, DailyRewardCardState state)
        {
            _cardIndex = cardIndex;
            rewardAmountText.text = rewardAmount.ToString();

            var isCompleted = state == DailyRewardCardState.Completed;
            var isCurrent = state == DailyRewardCardState.Current;
            
            freeText.text = isCompleted ? "Completed" : "Free";
            readyImage.SetActive(isCurrent);
            notReadyImage.SetActive(!isCurrent && !isCompleted);
            videoImage.SetActive(isCurrent);
            lockImage.SetActive(!isCurrent && !isCompleted);
            videoLockParentObject.SetActive(!isCompleted);
            currentRewardIndicator.SetActive(isCurrent);
            rewardCompletedIndicator.SetActive(isCompleted);
            cardButton.interactable = isCurrent;
        }

        private void OnCardClicked()
        {
            Clicked?.Invoke(_cardIndex);
        }
    }

    public enum DailyRewardCardState
    {
        Current,
        Locked,
        Completed
    }
}