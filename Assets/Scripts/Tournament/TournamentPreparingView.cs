using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tournament
{
    public class TournamentPreparingView : BaseView
    {
        private const float ScaleDuration = 0.5f;
        private const float ScaleStartInterval = 0.3f;
        private const float PlayerCountDuration = 2f;

        [SerializeField] private List<Transform> objectsList = new();
        [SerializeField] private Button continueButton;
        [SerializeField] private TextMeshProUGUI playersCountText;
        [SerializeField] private TextMeshProUGUI totalPrizeText;

        public event Action ContinueClicked;

        private Sequence _animationSequence;

        protected override void Awake()
        {
            base.Awake();
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        public override void Show()
        {
            _animationSequence?.Kill();
            foreach (var scaleObject in objectsList)
            {
                scaleObject.localScale = Vector3.zero;
            }

            SetPlayersCount(0);
            base.Show();
        }

        public void SetTotalPrize(int totalPrize)
        {
            totalPrizeText.text = totalPrize.ToString();
        }

        public override void Hide()
        {
            _animationSequence?.Kill();
            base.Hide();
        }

        protected override Sequence PlayEntranceAnimation()
        {
            _animationSequence = DOTween.Sequence();

            for (var i = 0; i < objectsList.Count; i++)
            {
                _animationSequence.Insert(i * ScaleStartInterval,
                    objectsList[i].DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack));
            }

            var playerCountStartTime = objectsList.Count == 0
                ? 0f
                : (objectsList.Count - 1) * ScaleStartInterval + ScaleDuration;
            _animationSequence.Insert(playerCountStartTime,
                DOVirtual.Int(0, TournamentService.StartingPlayerCount, PlayerCountDuration, SetPlayersCount));
            return _animationSequence;
        }

        protected override void OnDestroy()
        {
            _animationSequence?.Kill();
            continueButton.onClick.RemoveListener(OnContinueClicked);
            base.OnDestroy();
        }

        private void OnContinueClicked()
        {
            _animationSequence?.Complete();
            SetPlayersCount(TournamentService.StartingPlayerCount);
            ContinueClicked?.Invoke();
        }

        private void SetPlayersCount(int playerCount)
        {
            playersCountText.text = $"{playerCount}/{TournamentService.StartingPlayerCount}";
        }
    }
}