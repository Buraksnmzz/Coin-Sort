using System;
using UnityEngine;
using UnityEngine.UI;

namespace Tournament
{
    public class TournamentStartView : BaseView
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button closeButton;

        public event Action StartButtonClicked;

        protected override void Awake()
        {
            base.Awake();
            startButton.onClick.AddListener(OnStartButtonClicked);
            closeButton.onClick.AddListener(Hide);
        }

        protected override void OnDestroy()
        {
            startButton.onClick.RemoveListener(OnStartButtonClicked);
            base.OnDestroy();
        }

        private void OnStartButtonClicked()
        {
            StartButtonClicked?.Invoke();
        }
    }
}