using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tournament
{
    public class TournamentView : BaseView
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Button infoButton;
        [SerializeField] private TextMeshProUGUI remainingTimeText;
        [SerializeField] private TextMeshProUGUI currentStepText;
        [SerializeField] private TextMeshProUGUI currentPlayerCountText;
        [SerializeField] private List<Transform> steps;
        [SerializeField] private Image movingCoinsCurrent;
        [SerializeField] private Image movingCoinsPrevious;
        [SerializeField] private Button tapToContinueButton;
        private readonly float _stepJumpPower = 5f;
        private readonly float _stepJumpDuration = 0.6f;

        public event Action ContinueClicked;
        public event Action InfoClicked;
        public event Action RefreshRequested;
        public event Action StepAnimationCompleted;

        private Tween _stepTween;
        private int _currentStep;

        protected override void Awake()
        {
            base.Awake();
            closeButton.onClick.AddListener(OnContinueClicked);
            tapToContinueButton.onClick.AddListener(OnContinueClicked);
            infoButton.onClick.AddListener(OnInfoClicked);
        }

        private void Update()
        {
            RefreshRequested?.Invoke();
        }

        public void SetData(TournamentViewData data)
        {
            _stepTween?.Kill();
            _currentStep = data.CurrentStep;
            currentStepText.SetText($"{data.CurrentStep}/{TournamentService.FinalStep}");
            currentPlayerCountText.SetText($"{data.CurrentPlayerCount}/{TournamentService.StartingPlayerCount}");
            movingCoinsCurrent.transform.position = steps[data.PreviousStep].position;
            movingCoinsPrevious.transform.position = steps[data.PreviousStep].position;

            if (!data.ShouldAnimateStep)
            {
                movingCoinsCurrent.transform.position = steps[data.CurrentStep].position;
                movingCoinsPrevious.transform.position = steps[data.CurrentStep].position;
            }
        }

        public void SetRemainingTime(TimeSpan remainingTime)
        {
            remainingTimeText.SetText(
                $"{(int)remainingTime.TotalHours:00}:{remainingTime.Minutes:00}:{remainingTime.Seconds:00}");
        }

        public void PlayStepAnimation(TournamentViewData data)
        {
            if (!data.ShouldAnimateStep)
            {
                return;
            }

            _stepTween = movingCoinsCurrent.transform
                .DOJump(steps[data.CurrentStep].position, _stepJumpPower, 1, _stepJumpDuration)
                .SetEase(Ease.Linear)
                .OnComplete(() => StepAnimationCompleted?.Invoke());
        }

        protected override void OnDestroy()
        {
            _stepTween?.Kill();
            closeButton.onClick.RemoveListener(OnContinueClicked);
            tapToContinueButton.onClick.RemoveListener(OnContinueClicked);
            infoButton.onClick.RemoveListener(OnInfoClicked);
            base.OnDestroy();
        }

        private void OnInfoClicked()
        {
            InfoClicked?.Invoke();
        }

        private void OnContinueClicked()
        {
            if (_stepTween != null && _stepTween.IsActive())
            {
                _stepTween.Complete();
            }

            movingCoinsCurrent.transform.position = steps[_currentStep].position;
            ContinueClicked?.Invoke();
        }
    }
}