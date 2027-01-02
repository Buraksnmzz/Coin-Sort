using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Tournament
{
    public class TournamentInfoView : BaseView
    {
        private const float ScaleDuration = 0.5f;
        private const float ScaleStartInterval = 0.6f;

        [SerializeField] private List<Transform> scaleObjects = new();
        [SerializeField] private Button tapToContinueButton;

        public event Action ContinueClicked;

        private Sequence _scaleSequence;

        protected override void Awake()
        {
            base.Awake();
            tapToContinueButton.onClick.AddListener(OnContinueClicked);
        }

        public override void Show()
        {
            _scaleSequence?.Kill();
            foreach (var scaleObject in scaleObjects)
            {
                scaleObject.localScale = Vector3.zero;
            }

            base.Show();
        }

        public override void Hide()
        {
            _scaleSequence?.Kill();
            base.Hide();
        }

        protected override Sequence PlayEntranceAnimation()
        {
            _scaleSequence = DOTween.Sequence();
            for (var i = 0; i < scaleObjects.Count; i++)
            {
                _scaleSequence.Insert(i * ScaleStartInterval,
                    scaleObjects[i].DOScale(Vector3.one, ScaleDuration).SetEase(Ease.OutBack, 1f));
            }

            return _scaleSequence;
        }

        protected override void OnDestroy()
        {
            _scaleSequence?.Kill();
            tapToContinueButton.onClick.RemoveListener(OnContinueClicked);
            base.OnDestroy();
        }

        private void OnContinueClicked()
        {
            ContinueClicked?.Invoke();
        }
    }
}