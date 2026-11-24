using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gameplay
{
    public class XpFlyAnimator : MonoBehaviour
    {
        [SerializeField] private RectTransform xpPrefab;
        [SerializeField] private Transform target;
        [SerializeField] private ParticleSystem targetParticle;
        private readonly int _xpIconCount = 8;
        private readonly float _iconScaleDuration = 0.35f;
        private readonly float _moveDuration = 0.5f;
        private readonly float _iconStagger = 0.08f;
        private readonly float _iconRandomOffset = 3f;
        private readonly float _curveOffset = -12f;
        private readonly float _targetPunchScale = 0.2f;
        private readonly float _targetPunchDuration = 0.08f;

        public void Play(Vector3 startPosition, System.Action onFirstIconReachedTarget)
        {
            var flightBatch = new FlightBatch(onFirstIconReachedTarget);
            var sequence = DOTween.Sequence();

            for (var iconIndex = 0; iconIndex < _xpIconCount; iconIndex++)
            {
                var xp = Instantiate(xpPrefab, target.parent);
                xp.position = startPosition + new Vector3(
                    Random.Range(-_iconRandomOffset, _iconRandomOffset),
                    Random.Range(-_iconRandomOffset, _iconRandomOffset),
                    0f);
                xp.localScale = Vector3.zero;

                sequence.Insert(_iconStagger * iconIndex,
                    xp.DOScale(Vector3.one, _iconScaleDuration)
                        .SetEase(Ease.OutBack)
                        .OnComplete(() => MoveToTarget(xp, flightBatch)));
            }
        }

        private void MoveToTarget(RectTransform xp, FlightBatch flightBatch)
        {
            var startPosition = xp.position;
            var targetPosition = target.position;
            var direction = targetPosition - startPosition;
            var perpendicular = Vector3.Cross(direction.normalized, Vector3.forward);
            var controlPosition = (startPosition + targetPosition) * 0.5f + perpendicular * _curveOffset;

            DOVirtual.Float(0f, 1f, _moveDuration, progress =>
                {
                    var remainingProgress = 1f - progress;
                    xp.position = remainingProgress * remainingProgress * startPosition +
                                  2f * remainingProgress * progress * controlPosition +
                                  progress * progress * target.position;
                })
                .SetEase(Ease.Linear)
                .SetLink(xp.gameObject)
                .OnComplete(() => CompleteFlight(xp, flightBatch));
        }

        private void CompleteFlight(RectTransform xp, FlightBatch flightBatch)
        {
            target.DOComplete();
            target.DOPunchScale(Vector3.one * _targetPunchScale, _targetPunchDuration);

            if (!flightBatch.HasPlayedParticle)
            {
                flightBatch.HasPlayedParticle = true;
                flightBatch.OnFirstIconReachedTarget.Invoke();
                targetParticle.Play();
            }

            Destroy(xp.gameObject);
        }

        private sealed class FlightBatch
        {
            public System.Action OnFirstIconReachedTarget { get; }
            public bool HasPlayedParticle { get; set; }

            public FlightBatch(System.Action onFirstIconReachedTarget)
            {
                OnFirstIconReachedTarget = onFirstIconReachedTarget;
            }
        }
    }
}
