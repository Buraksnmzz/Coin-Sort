using System;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DailyChallenge
{
    public class DailyChallengeAnimationManager: MonoBehaviour
    {
        [SerializeField] private SkeletonGraphic skeletonGraphic;
        [SerializeField] private CanvasGroup timerAnimationImage;
        [SerializeField] private TextMeshProUGUI timerText;
        
        public void SetSpineAnimation(DailyChallengeDifficulty difficulty,  bool isTimer, int timerValue)
        {
            skeletonGraphic.AnimationState.ClearTracks();
            if (difficulty == DailyChallengeDifficulty.Hard)
            {
                skeletonGraphic.gameObject.SetActive(true);
                skeletonGraphic.AnimationState.SetAnimation(0, "super_hard", false);
                DOVirtual.DelayedCall(2, () => skeletonGraphic.gameObject.SetActive(false));
            }
            else
            {
                skeletonGraphic.gameObject.SetActive(false);
            }

            var delaydifficulty = difficulty == DailyChallengeDifficulty.Hard ? 2 : 0;
            if (isTimer)
            {
                timerText.SetText(TimeSpan.FromSeconds(timerValue).ToString(@"mm\:ss"));
                DOVirtual.DelayedCall(delaydifficulty, () => StartTimerAnimation());
            }
        }

        private void StartTimerAnimation()
        {
            const float fadeDuration = 0.6f;
            const float holdDuration = 1f;

            timerAnimationImage.DOKill();
            timerAnimationImage.alpha = 0f;
            DOTween.Sequence()
                .SetTarget(timerAnimationImage)
                .Append(timerAnimationImage.DOFade(1f, fadeDuration))
                .AppendInterval(holdDuration)
                .Append(timerAnimationImage.DOFade(0f, fadeDuration));
        }

        public void DisableAll()
        {
            skeletonGraphic.gameObject.SetActive(false);
            timerAnimationImage.alpha = 0f;
        }
    }
}