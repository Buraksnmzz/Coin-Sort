using System;
using TMPro;
using UI.General;
using UnityEngine;
using UnityEngine.UI;

namespace Tournament
{
    public class TournamentWinView : BaseView
    {
        [SerializeField] private Button okButton;
        [SerializeField] private CoinFlyAnimator coinFlyAnimator;
        [SerializeField] private TextMeshProUGUI coinPrizeText;

        public event Action OkClicked;

        protected override void Awake()
        {
            base.Awake();
            okButton.onClick.AddListener(OnOkClicked);
        }

        public void SetCoinCount(int value)
        {
            coinFlyAnimator.SetCoinCount(value);
        }

        public void SetButtonInteractable(bool isInteractable)
        {
            okButton.interactable = isInteractable;
        }

        public void PlayCoinAnimation(int finalCoinCount, Action onCompleted)
        {
            coinFlyAnimator.Play(okButton.transform.position, finalCoinCount, onCompleted);
        }

        protected override void OnDestroy()
        {
            okButton.onClick.RemoveListener(OnOkClicked);
            base.OnDestroy();
        }

        private void OnOkClicked()
        {
            OkClicked?.Invoke();
        }

        public void SetPrizeCount(int coinPrize)
        {
            coinPrizeText.text = coinPrize.ToString();
        }
    }
}