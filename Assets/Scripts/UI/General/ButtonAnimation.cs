using System;
using DG.Tweening;
using UnityEngine;

namespace UI.General
{
    public class ButtonAnimation : MonoBehaviour
    {
        public enum AnimationType
        {
            StretchSquash,
            TiltStretch,
            SquashJump,
            HeartbeatSpin
        }

        [Serializable]
        private class MotionSettings
        {
            [Range(0f, 0.8f)] public float amount;
            [Min(0.01f)] public float duration;

            public MotionSettings(float amount, float duration)
            {
                this.amount = amount;
                this.duration = duration;
            }
        }

        private const float TiltAngle = 10f;
        private const float FullTurn = 360f;

        [SerializeField] private AnimationType animationType;
        [SerializeField] private Vector3 stretchScaleMultiplier = new(1.04f, 0.96f, 1f);
        [SerializeField] private Vector3 squashScaleMultiplier = new(0.96f, 1.04f, 1f);
        [SerializeField] private float animationDuration = 0.2f;
        [SerializeField] private MotionSettings tiltStretch = new(0.12f, 0.9f);
        [SerializeField] private MotionSettings squashJump = new(0.3f, 0.8f);
        [SerializeField] private MotionSettings heartbeatSpin = new(0.16f, 1.2f);
        [SerializeField, Min(0f)] private float startDelay;
        [SerializeField, Min(0f)] private float animationInterval = 5f;

        private Vector3 _originalScale;
        private Sequence _animationSequence;

        private void OnEnable()
        {
            _originalScale = transform.localScale;
            _animationSequence = animationType switch
            {
                AnimationType.StretchSquash => CreateStretchSquash(),
                AnimationType.TiltStretch => CreateTiltStretch(),
                AnimationType.SquashJump => CreateSquashJump(),
                AnimationType.HeartbeatSpin => CreateHeartbeatSpin(),
                _ => throw new ArgumentOutOfRangeException(nameof(animationType))
            };
            _animationSequence.AppendInterval(animationInterval)
                .SetLoops(-1)
                .SetDelay(startDelay, asPrependedIntervalIfSequence: false);
        }

        private Sequence CreateStretchSquash()
        {
            return DOTween.Sequence()
                .Append(transform.DOScale(Vector3.Scale(_originalScale, stretchScaleMultiplier), animationDuration))
                .Append(transform.DOScale(Vector3.Scale(_originalScale, squashScaleMultiplier), animationDuration))
                .Append(transform.DOScale(_originalScale, animationDuration))
                .SetEase(Ease.InOutSine);
        }

        private Sequence CreateTiltStretch()
        {
            var rotation = transform.localRotation;
            var phase = tiltStretch.duration / 5f;
            var stretch = DeformedScale(tiltStretch.amount);
            var squash = DeformedScale(-tiltStretch.amount);
            var sequence = DOTween.Sequence();
            for (var direction = 1; direction >= -1; direction -= 2)
            {
                var tilt = rotation * Quaternion.AngleAxis(direction * TiltAngle, Vector3.forward);
                sequence.Append(transform.DOScale(stretch, phase).SetEase(Ease.InOutSine))
                    .Join(transform.DOLocalRotateQuaternion(tilt, phase).SetEase(Ease.InOutSine))
                    .Append(transform.DOScale(squash, phase).SetEase(Ease.InOutSine))
                    .Join(transform.DOLocalRotateQuaternion(rotation, phase).SetEase(Ease.InOutSine));
            }

            return sequence.Append(transform.DOScale(_originalScale, phase).SetEase(Ease.OutSine));
        }

        private Sequence CreateSquashJump()
        {
            var amount = squashJump.amount;
            var duration = squashJump.duration;
            var height = transform is RectTransform rect ? rect.rect.height : 1f;
            var rise = height * Mathf.Abs(_originalScale.y) * amount * 0.5f;
            return DOTween.Sequence()
                .Append(transform.DOScale(DeformedScale(-amount), duration * 0.4f).SetEase(Ease.InQuad))
                .Append(transform.DOScale(DeformedScale(amount), duration * 0.12f).SetEase(Ease.OutQuad))
                .Join(MoveVertically(rise, duration * 0.22f).SetEase(Ease.OutQuad))
                .Append(MoveVertically(-rise, duration * 0.2f).SetEase(Ease.InQuad))
                .Append(transform.DOScale(DeformedScale(-amount * 0.5f), duration * 0.1f))
                .Append(transform.DOScale(DeformedScale(amount * 0.25f), duration * 0.08f))
                .Append(transform.DOScale(_originalScale, duration * 0.1f));
        }

        private Tween MoveVertically(float distance, float duration)
        {
            return transform is RectTransform rect
                ? rect.DOAnchorPosY(distance, duration).SetRelative()
                : transform.DOLocalMoveY(distance, duration).SetRelative();
        }

        private Sequence CreateHeartbeatSpin()
        {
            var punch = _originalScale * heartbeatSpin.amount;
            var duration = heartbeatSpin.duration;
            return DOTween.Sequence()
                .Append(transform.DOPunchScale(punch, duration * 0.16f, 1, 0f))
                .AppendInterval(duration * 0.04f)
                .Append(transform.DOPunchScale(punch, duration * 0.16f, 1, 0f))
                .Append(transform.DOLocalRotate(Vector3.forward * FullTurn, duration * 0.64f, RotateMode.LocalAxisAdd)
                    .SetEase(Ease.InOutBack));
        }

        private Vector3 DeformedScale(float stretch)
        {
            return Vector3.Scale(_originalScale, new Vector3(1f - stretch, 1f + stretch, 1f));
        }

        private void OnDisable()
        {
            _animationSequence.Rewind();
            _animationSequence.Kill();
        }
    }
}