using System;
using DG.Tweening;
using UI.General;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    public class StarterOfferView : BaseView
    {
        private const float TierButtonScaleDuration = 0.5f;
        private const float TierButtonAnimationInterval = 0.12f;

        [SerializeField] private ShopPackButton tier1Button;
        [SerializeField] private ShopPackButton tier2Button;
        [SerializeField] private ShopPackButton tier3Button;
        [SerializeField] private ShopPackButton tier4Button;
        [SerializeField] private Button closeButton;

        private Sequence _tierButtonAnimation;

        public event Action Purchased;
        public event Action CloseClicked;

        protected override void Awake()
        {
            base.Awake();
            tier1Button.Purchased += OnPurchased;
            tier2Button.Purchased += OnPurchased;
            tier3Button.Purchased += OnPurchased;
            tier4Button.Purchased += OnPurchased;
            closeButton.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public override void Show()
        {
            base.Show();
            PrepareTierButtons();
        }

        protected override void OnShown()
        {
            AnimateTierButtons();
        }

        protected override void OnHidden()
        {
            _tierButtonAnimation?.Kill();
            base.OnHidden();
        }

        protected override void OnDestroy()
        {
            _tierButtonAnimation?.Kill();
            base.OnDestroy();
        }

        private void OnPurchased()
        {
            Purchased?.Invoke();
        }

        private void PrepareTierButtons()
        {
            tier1Button.transform.localScale = Vector3.zero;
            tier2Button.transform.localScale = Vector3.zero;
            tier3Button.transform.localScale = Vector3.zero;
            tier4Button.transform.localScale = Vector3.zero;
        }

        private void AnimateTierButtons()
        {
            _tierButtonAnimation?.Kill();
            _tierButtonAnimation = DOTween.Sequence();
            _tierButtonAnimation.Insert(0f,
                tier1Button.transform.DOScale(Vector3.one, TierButtonScaleDuration).SetEase(Ease.OutBack));
            _tierButtonAnimation.Insert(TierButtonAnimationInterval,
                tier2Button.transform.DOScale(Vector3.one, TierButtonScaleDuration).SetEase(Ease.OutBack));
            _tierButtonAnimation.Insert(TierButtonAnimationInterval * 2f,
                tier3Button.transform.DOScale(Vector3.one, TierButtonScaleDuration).SetEase(Ease.OutBack));
            _tierButtonAnimation.Insert(TierButtonAnimationInterval * 3f,
                tier4Button.transform.DOScale(Vector3.one, TierButtonScaleDuration).SetEase(Ease.OutBack));
            _tierButtonAnimation.OnComplete(base.OnShown);
        }

        public void Refresh()
        {
            tier1Button.Refresh();
            tier2Button.Refresh();
            tier3Button.Refresh();
            tier4Button.Refresh();
        }
    }
}
