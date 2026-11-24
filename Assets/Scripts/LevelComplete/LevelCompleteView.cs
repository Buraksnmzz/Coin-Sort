using System;
using UnityEngine;
using UnityEngine.UI;

namespace LevelComplete
{
    public class LevelCompleteView: BaseView
    {
        [SerializeField] private Button nextLevelButton;

        public event Action NextLevelButtonClicked;

        protected override void Awake()
        {
            base.Awake();
            nextLevelButton.onClick.AddListener(OnNextLevelButtonClicked);
        }

        protected override void OnDestroy()
        {
            nextLevelButton.onClick.RemoveListener(OnNextLevelButtonClicked);
            base.OnDestroy();
        }

        private void OnNextLevelButtonClicked()
        {
            NextLevelButtonClicked?.Invoke();
        }
    }
}