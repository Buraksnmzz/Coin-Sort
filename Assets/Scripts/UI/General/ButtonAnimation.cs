using DG.Tweening;
using UnityEngine;

namespace UI.General
{
    public class ButtonAnimation : MonoBehaviour
    {
        [SerializeField] private Transform animationTransform;
        [SerializeField] private Vector3 stretchScaleMultiplier = new(1.04f, 0.96f, 1f);
        [SerializeField] private Vector3 squashScaleMultiplier = new(0.96f, 1.04f, 1f);
        [SerializeField] private float animationDuration = 0.2f;
        [SerializeField] private float animationInterval = 5f;

        private Vector3 _originalScale;
        private Sequence _animationSequence;

        private void Awake()
        {
            _originalScale = animationTransform.localScale;
        }

        private void OnEnable()
        {
            animationTransform.localScale = _originalScale;
            _animationSequence = DOTween.Sequence()
                .Append(animationTransform.DOScale(
                    Vector3.Scale(_originalScale, stretchScaleMultiplier),
                    animationDuration))
                .Append(animationTransform.DOScale(
                    Vector3.Scale(_originalScale, squashScaleMultiplier),
                    animationDuration))
                .Append(animationTransform.DOScale(_originalScale, animationDuration))
                .AppendInterval(animationInterval)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1);
        }

        private void OnDisable()
        {
            _animationSequence?.Kill();
            _animationSequence = null;
            animationTransform.localScale = _originalScale;
        }
    }
}