using DG.Tweening;
using UnityEngine;

namespace General
{
    public class GlowRotator: MonoBehaviour
    {
        private Tween _glowRotationTween;
        private readonly float _glowRotationDuration = 16f;

        private void Start()
        {
            _glowRotationTween = transform
                .DOLocalRotate(new Vector3(0f, 0f, -360f), _glowRotationDuration, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear)
                .SetLoops(-1)
                .SetLink(gameObject);
        }
    }
}