using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DailyChallenge
{
    [Serializable]
    public sealed class DailyChallengeGiftNode
    {
        private const float GiftClosedTargetScale = 0.5f;
        private const float CompletionAnimationDuration = 0.5f;

        [SerializeField] private GameObject giftOpen;
        [SerializeField] private GameObject giftClosed;
        [SerializeField] private GameObject completedImage;
        [SerializeField] private TextMeshProUGUI targetDayText;

        private Sequence _completionSequence;

        public void SetState(int targetDay, bool isClaimed)
        {
            targetDayText.text = targetDay.ToString();
            giftClosed.SetActive(!isClaimed);
            giftClosed.transform.localScale = Vector3.one;
            giftOpen.SetActive(isClaimed);
            giftOpen.transform.localScale = Vector3.one;
            completedImage.SetActive(isClaimed);
            completedImage.transform.localScale = Vector3.one;
        }

        public void PlayCompletion(Action completed)
        {
            _completionSequence?.Kill();
            giftClosed.SetActive(true);
            giftClosed.transform.localScale = Vector3.one;
            giftOpen.SetActive(false);
            giftOpen.transform.localScale = Vector3.one * GiftClosedTargetScale;
            completedImage.SetActive(false);
            completedImage.transform.localScale = Vector3.zero;

            _completionSequence = DOTween.Sequence()
                .Append(giftClosed.transform
                    .DOScale(GiftClosedTargetScale, CompletionAnimationDuration)
                    .SetEase(Ease.InBack))
                .AppendCallback(() =>
                {
                    giftClosed.SetActive(false);
                    giftOpen.SetActive(true);
                    completedImage.SetActive(true);
                })
                .Append(giftOpen.transform
                    .DOScale(Vector3.one, CompletionAnimationDuration)
                    .SetEase(Ease.OutBack, 3))
                .Join(completedImage.transform
                    .DOScale(Vector3.one, CompletionAnimationDuration)
                    .SetEase(Ease.OutBack))
                .OnComplete(() => completed?.Invoke());
        }

        public void KillAnimation()
        {
            _completionSequence?.Kill();
        }
    }

    public class DailyChallengeView : BaseView
    {
        private const float FillAnimationDuration = 0.8f;
        private const float EntranceScaleDuration = 0.3f;
        private const float EntranceStagger = 0.2f;
        private const int CalendarColumnCount = 7;
        private const int CompactCalendarRowCount = 7;
        private const float CompactCalendarCellSize = 58f;
        private const float StandardCalendarCellSize = 64f;

        public event Action PreviousMonthClicked;
        public event Action NextMonthClicked;
        public event Action PlayClicked;
        public event Action<int> DayClicked;
        public event Action DebugCompleteDayClicked;
        public event Action DebugResetAllDaysClicked;
        public event Action DebugCompleteAllDaysClicked;
        public event Action BackButtonClicked;
        public event Action CompletedDayPulseCompleted;
        public event Action UnlockAllDaysClicked;

        [SerializeField] private RectTransform topBarRoot;
        [SerializeField] private RectTransform calendarRoot;
        [SerializeField] private Button previousMonthButton;
        [SerializeField] private Button nextMonthButton;
        [SerializeField] private Button playButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button debugCompleteDayButton;
        [SerializeField] private Button debugResetAllDaysButton;
        [SerializeField] private Button debugCompleteAllDaysButton;
        [SerializeField] private TextMeshProUGUI monthText;
        [SerializeField] private Transform dayContainer;
        [SerializeField] private DailyChallengeDayView dayPrefab;
        [SerializeField] private TMP_Text[] weekdayHeaderLabels;
        [SerializeField] private Image milestoneFillImage;
        [SerializeField] private DailyChallengeGiftNode[] giftNodes;
        [SerializeField] private GameObject playButtonVideoIcon;
        [SerializeField] private Button unlockAllDaysButton;
        [SerializeField] private TextMeshProUGUI todayText;
        [SerializeField] private TextMeshProUGUI unlockLevelsPriceText;
        [SerializeField] private GridLayoutGroup calendarGridLayout;

        private readonly List<DailyChallengeDayView> _dayViews = new List<DailyChallengeDayView>();
        private Tween _fillTween;
        private Sequence _entranceSequence;

        public override void Show()
        {
            base.Show();
            _entranceSequence?.Kill();
            _entranceSequence = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);
            AddEntranceScale(topBarRoot, 0f);
            AddEntranceScale(calendarRoot, EntranceStagger);
            AddEntranceScale(unlockAllDaysButton.transform, 2 * EntranceStagger);
            AddEntranceScale(playButton.transform, 3 * EntranceStagger);
        }

        private void AddEntranceScale(Transform target, float startTime)
        {
            target.localScale = Vector3.zero;
            _entranceSequence.Insert(startTime, target.DOScale(Vector3.one, EntranceScaleDuration)
                .SetEase(Ease.OutCubic));
        }

        private void Start()
        {
            previousMonthButton.onClick.AddListener(() => PreviousMonthClicked?.Invoke());
            nextMonthButton.onClick.AddListener(() => NextMonthClicked?.Invoke());
            playButton.onClick.AddListener(() => PlayClicked?.Invoke());
            debugCompleteDayButton.onClick.AddListener(() => DebugCompleteDayClicked?.Invoke());
            debugResetAllDaysButton.onClick.AddListener(() => DebugResetAllDaysClicked?.Invoke());
            debugCompleteAllDaysButton.onClick.AddListener(() => DebugCompleteAllDaysClicked?.Invoke());
            backButton.onClick.AddListener(() => BackButtonClicked?.Invoke());
            unlockAllDaysButton.onClick.AddListener(() => UnlockAllDaysClicked?.Invoke());
        }

        public void SetMonthText(string value)
        {
            monthText.text = value;
        }

        public void SetTodayText(string value)
        {
            todayText.text = value;
        }

        public void SetWeekdayHeaderLabels(IReadOnlyList<string> weekdayLabels)
        {
            if (weekdayHeaderLabels == null || weekdayLabels == null)
                return;

            var count = Mathf.Min(weekdayHeaderLabels.Length, weekdayLabels.Count);
            for (var index = 0; index < count; index++)
            {
                if (weekdayHeaderLabels[index] != null)
                    weekdayHeaderLabels[index].text = weekdayLabels[index];
            }
        }

        public void SetNavigationButtons(bool canGoPrevious, bool canGoNext)
        {
            previousMonthButton.interactable = canGoPrevious;
            nextMonthButton.interactable = canGoNext;
        }

        public void SetPlayButton(bool isInteractable)
        {
            playButton.gameObject.SetActive(isInteractable);
        }

        public void SetPlayButtonVideoIcon(bool isActive)
        {
            playButtonVideoIcon.SetActive(isActive);
        }

        public void SetUnlockAllDaysButton(bool isActive, bool isInteractable)
        {
            unlockAllDaysButton.gameObject.SetActive(isActive);
            unlockAllDaysButton.interactable = isInteractable;
        }

        public void SetUnlockAllDaysPrice(string value)
        {
            unlockLevelsPriceText.text = value;
        }

        public void SetMilestones(
            int completedDayCount,
            IReadOnlyList<int> targetDays,
            IReadOnlyList<bool> claimedMilestones)
        {
            _fillTween?.Kill();
            milestoneFillImage.fillAmount = CalculateFillAmount(completedDayCount, targetDays);

            for (var index = 0; index < giftNodes.Length; index++)
            {
                giftNodes[index].SetState(targetDays[index], claimedMilestones[index]);
            }
        }

        public void AnimateMilestoneProgress(
            int completedDayCount,
            IReadOnlyList<int> targetDays,
            Action completed)
        {
            _fillTween?.Kill();
            _fillTween = milestoneFillImage
                .DOFillAmount(CalculateFillAmount(completedDayCount, targetDays), FillAnimationDuration)
                .SetEase(Ease.InOutSine)
                .OnComplete(() => completed?.Invoke());
        }

        public void PlayMilestoneCompletion(int targetDay, IReadOnlyList<int> targetDays, Action completed)
        {
            for (var index = 0; index < targetDays.Count; index++)
            {
                if (targetDays[index] != targetDay)
                    continue;

                giftNodes[index].PlayCompletion(completed);
                return;
            }
        }

        public void SetDays(IReadOnlyList<DailyChallengeDayModel> days)
        {
            ClearDays();

            if (dayPrefab == null || dayContainer == null)
                return;

            var calendarCellCount = days.Count + weekdayHeaderLabels.Length;
            var calendarRowCount = Mathf.CeilToInt(calendarCellCount / (float)CalendarColumnCount);
            var cellSize = calendarRowCount >= CompactCalendarRowCount
                ? CompactCalendarCellSize
                : StandardCalendarCellSize;
            calendarGridLayout.cellSize = new Vector2(cellSize, cellSize);

            foreach (var day in days)
            {
                var dayView = Instantiate(dayPrefab, dayContainer);
                dayView.Clicked += OnDayClicked;
                dayView.SetDay(day);
                _dayViews.Add(dayView);
            }
        }

        public void PlayCompletedDayPulse(int day)
        {
            foreach (var dayView in _dayViews)
            {
                if (dayView == null || !dayView.IsDay(day))
                    continue;

                dayView.PlayCompletedPulse(() => CompletedDayPulseCompleted?.Invoke());
                return;
            }

            CompletedDayPulseCompleted?.Invoke();
        }

        protected override void OnDestroy()
        {
            if (previousMonthButton != null)
                previousMonthButton.onClick.RemoveAllListeners();
            if (nextMonthButton != null)
                nextMonthButton.onClick.RemoveAllListeners();
            if (playButton != null)
                playButton.onClick.RemoveAllListeners();
            if (debugCompleteDayButton != null)
                debugCompleteDayButton.onClick.RemoveAllListeners();
            if (debugResetAllDaysButton != null)
                debugResetAllDaysButton.onClick.RemoveAllListeners();
            if (debugCompleteAllDaysButton != null)
                debugCompleteAllDaysButton.onClick.RemoveAllListeners();
            if (backButton != null)
                backButton.onClick.RemoveAllListeners();
            if (unlockAllDaysButton != null)
                unlockAllDaysButton.onClick.RemoveAllListeners();

            ClearDays();
            _fillTween?.Kill();
            foreach (var giftNode in giftNodes)
            {
                giftNode.KillAnimation();
            }

            base.OnDestroy();
        }

        private void ClearDays()
        {
            foreach (var dayView in _dayViews)
            {
                if (dayView == null)
                    continue;

                dayView.Clicked -= OnDayClicked;
                Destroy(dayView.gameObject);
            }

            _dayViews.Clear();
        }

        private void OnDayClicked(int day)
        {
            DayClicked?.Invoke(day);
        }

        private static float CalculateFillAmount(int completedDayCount, IReadOnlyList<int> targetDays)
        {
            const float segmentFill = 0.25f;
            var fillAmount = 0f;
            var previousTargetDay = 0;

            foreach (var targetDay in targetDays)
            {
                if (completedDayCount >= targetDay)
                {
                    fillAmount += segmentFill;
                    previousTargetDay = targetDay;
                    continue;
                }

                var daysInSegment = targetDay - previousTargetDay;
                var completedDaysInSegment = Mathf.Max(0, completedDayCount - previousTargetDay);
                fillAmount += segmentFill * completedDaysInSegment / daysInSegment;
                break;
            }

            return fillAmount;
        }
    }
}