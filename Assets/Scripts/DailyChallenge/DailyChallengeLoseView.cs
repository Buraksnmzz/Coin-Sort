using System;
using UnityEngine;
using UnityEngine.UI;

namespace DailyChallenge
{
    public class DailyChallengeLoseView : BaseView
    {
        public event Action CloseClicked;

        [SerializeField] private Button closeButton;

        private void Start()
        {
            closeButton.onClick.AddListener(OnCloseClicked);
        }

        protected override void OnDestroy()
        {
            closeButton.onClick.RemoveListener(OnCloseClicked);
            base.OnDestroy();
        }

        private void OnCloseClicked()
        {
            CloseClicked?.Invoke();
        }
    }
}