using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DailyChallenge
{
    public class DailyChallengeLoseView : BaseView
    {
        public event Action CloseClicked;

        [SerializeField] private Button closeButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private TextMeshProUGUI addMovesAmountText;
        [SerializeField] private TextMeshProUGUI addMovesExplanationText;

        private void Start()
        {
            closeButton.onClick.AddListener(OnCloseClicked);
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        protected override void OnDestroy()
        {
            closeButton.onClick.RemoveListener(OnCloseClicked);
            continueButton.onClick.RemoveListener(OnContinueClicked);
            base.OnDestroy();
        }

        public event Action ContinueClicked;

        public void SetContinueOffer(int amount, DailyChallengeFailCondition failCondition)
        {
            addMovesAmountText.SetText($"+{amount}");
            addMovesExplanationText.SetText(failCondition == DailyChallengeFailCondition.MoveLimit
                ? $"Add {amount} Moves to keep playing!"
                : $"Add {amount} Seconds to keep playing!");
        }

        public void SetContinueButtonInteractable(bool interactable)
        {
            continueButton.interactable = interactable;
        }

        private void OnCloseClicked()
        {
            CloseClicked?.Invoke();
        }

        private void OnContinueClicked()
        {
            ContinueClicked?.Invoke();
        }
    }
}