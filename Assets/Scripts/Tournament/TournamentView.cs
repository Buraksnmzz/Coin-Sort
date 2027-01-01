using System;
using System.Collections.Generic;
using DG.Tweening;
using General;
using Sound;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tournament
{
    public class TournamentView : BaseView
    {
        [SerializeField] private Image headerImage;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button infoButton;
        [SerializeField] private TextMeshProUGUI remainingTimeText;
        [SerializeField] private TextMeshProUGUI currentStepText;
        [SerializeField] private TextMeshProUGUI currentPlayerCountText;
        [SerializeField] private List<Transform> stepCoinPositionParents;
        [SerializeField] private Image playerMovingCoin;
        [SerializeField] private List<Image> opponentMovingCoins;
        [SerializeField] private Button tapToContinueButton;
        [SerializeField] private TextMeshProUGUI giftAmountText;
        private const float HeaderSlideDuration = 0.5f;
        private const float StepJumpPower = 5f;
        private const float StepJumpDuration = 0.6f;
        private const float StepJumpInterval = 0.1f;

        private readonly List<Image> _orderedOpponentCoins = new List<Image>();
        private readonly List<List<Vector3>> _stepCoinPositions = new List<List<Vector3>>();

        public event Action ContinueClicked;
        public event Action InfoClicked;
        public event Action RefreshRequested;
        public event Action StepAnimationCompleted;

        private Sequence _stepSequence;
        private Tween _headerSlideTween;
        private ISoundService _soundService;

        protected override void Awake()
        {
            base.Awake();
            _soundService = ServiceLocator.GetService<ISoundService>();
            CacheStepCoinPositions();
            closeButton.onClick.AddListener(OnContinueClicked);
            tapToContinueButton.onClick.AddListener(OnContinueClicked);
            infoButton.onClick.AddListener(OnInfoClicked);
        }

        public override void Show()
        {
            base.Show();
            _headerSlideTween?.Kill(true);
            var header = headerImage.rectTransform;
            var targetPosition = header.anchoredPosition;
            header.anchoredPosition = targetPosition + Vector2.up * header.rect.height;
            _headerSlideTween = header.DOAnchorPosY(targetPosition.y, HeaderSlideDuration)
                .SetEase(Ease.OutBack);
        }

        private void Update()
        {
            RefreshRequested?.Invoke();
        }

        public void SetData(TournamentViewData data)
        {
            _stepSequence?.Kill();
            OrderOpponentCoins(data.OpponentOrderSeed);
            currentStepText.SetText($"{data.CurrentStep}/{TournamentService.FinalStep}");
            currentPlayerCountText.SetText($"{data.CurrentPlayerCount}/{TournamentService.StartingPlayerCount}");
            SetCoinPositions(data.PreviousStep);

            if (!data.ShouldAnimateStep)
            {
                SetCoinPositions(data.CurrentStep);
            }
        }

        public void SetRemainingTime(TimeSpan remainingTime)
        {
            remainingTimeText.SetText(
                $"{(int)remainingTime.TotalHours:00}:{remainingTime.Minutes:00}:{remainingTime.Seconds:00}");
        }

        public void SetGiftAmount(int giftAmount)
        {
            giftAmountText.SetText(giftAmount.ToString());
        }

        public void PlayStepAnimation(TournamentViewData data)
        {
            if (!data.ShouldAnimateStep)
            {
                return;
            }

            var targetCoins = GetMovingCoins(data);
            var movingCoins = new List<Image>(targetCoins);
            ShuffleCoins(movingCoins);
            _soundService.PlaySound(ClipName.TournamentPlayersMoving);
            _stepSequence = DOTween.Sequence();

            for (var index = 0; index < movingCoins.Count; index++)
            {
                var movingCoin = movingCoins[index];
                var targetLocalPosition = GetStepLocalPosition(movingCoin, data.CurrentStep, targetCoins);
                var targetParent = stepCoinPositionParents[data.CurrentStep];
                movingCoin.transform.SetParent(targetParent, true);
                var jumpTween = movingCoin.transform
                    .DOJump(targetParent.TransformPoint(targetLocalPosition), StepJumpPower, 1, StepJumpDuration)
                    .OnComplete(() => movingCoin.transform.localPosition = targetLocalPosition)
                    .SetEase(Ease.Linear);
                _stepSequence.Insert(index * StepJumpInterval, jumpTween);
            }

            foreach (var targetCoin in targetCoins)
            {
                targetCoin.transform.SetAsLastSibling();
            }

            _stepSequence.OnComplete(() => StepAnimationCompleted?.Invoke());
        }

        protected override void OnDestroy()
        {
            _headerSlideTween?.Kill();
            _stepSequence?.Kill();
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
            if (_stepSequence != null && _stepSequence.IsActive())
            {
                _stepSequence.Complete(true);
            }

            ContinueClicked?.Invoke();
        }

        private void OrderOpponentCoins(int opponentOrderSeed)
        {
            _orderedOpponentCoins.Clear();
            _orderedOpponentCoins.AddRange(opponentMovingCoins);
            ShuffleCoins(_orderedOpponentCoins, new System.Random(opponentOrderSeed));
        }

        private void SetCoinPositions(int step)
        {
            var activeCoins = GetActiveCoins(step);

            foreach (var activeCoin in activeCoins)
            {
                SetCoinPosition(activeCoin, step, activeCoins);
            }

            for (var index = opponentMovingCoins.Count - step; index < _orderedOpponentCoins.Count; index++)
            {
                var eliminatedCoin = _orderedOpponentCoins[index];
                var eliminationStep = opponentMovingCoins.Count - index - 1;
                var eliminationStepCoins = GetActiveCoins(eliminationStep);
                SetCoinPosition(eliminatedCoin, eliminationStep, eliminationStepCoins);
            }
        }

        private List<Image> GetMovingCoins(TournamentViewData data)
        {
            var movingCoins = new List<Image>();
            var movingOpponentCount = opponentMovingCoins.Count - data.PreviousStep;

            if (data.Mode != TournamentViewMode.Fail)
            {
                movingCoins.Add(playerMovingCoin);
                movingOpponentCount--;
            }

            for (var index = 0; index < movingOpponentCount; index++)
            {
                movingCoins.Add(_orderedOpponentCoins[index]);
            }

            return movingCoins;
        }

        private List<Image> GetActiveCoins(int step)
        {
            var activeCoins = new List<Image> { playerMovingCoin };
            var activeOpponentCount = opponentMovingCoins.Count - step;

            for (var index = 0; index < activeOpponentCount; index++)
            {
                activeCoins.Add(_orderedOpponentCoins[index]);
            }

            return activeCoins;
        }

        private Vector3 GetStepLocalPosition(Image coin, int step, List<Image> coinsAtStep)
        {
            var coinIndex = coinsAtStep.IndexOf(coin);
            return _stepCoinPositions[step][coinIndex];
        }

        private void SetCoinPosition(Image coin, int step, List<Image> coinsAtStep)
        {
            coin.transform.SetParent(stepCoinPositionParents[step], false);
            coin.transform.localPosition = GetStepLocalPosition(coin, step, coinsAtStep);
            coin.transform.SetAsLastSibling();
        }

        private void CacheStepCoinPositions()
        {
            foreach (var stepCoinPositionParent in stepCoinPositionParents)
            {
                var positions = new List<Vector3>();

                for (var index = 0; index < stepCoinPositionParent.childCount; index++)
                {
                    positions.Add(stepCoinPositionParent.GetChild(index).localPosition);
                }

                _stepCoinPositions.Add(positions);
            }
        }

        private static void ShuffleCoins(List<Image> coins)
        {
            for (var index = coins.Count - 1; index > 0; index--)
            {
                var randomIndex = UnityEngine.Random.Range(0, index + 1);
                (coins[index], coins[randomIndex]) = (coins[randomIndex], coins[index]);
            }
        }

        private static void ShuffleCoins(List<Image> coins, System.Random random)
        {
            for (var index = coins.Count - 1; index > 0; index--)
            {
                var randomIndex = random.Next(0, index + 1);
                (coins[index], coins[randomIndex]) = (coins[randomIndex], coins[index]);
            }
        }
    }
}