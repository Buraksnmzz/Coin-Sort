using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Booster
{
    public class BoosterButton : MonoBehaviour
    {
        private const float UnlockPunchScale = 0.3f;
        private const float UnlockPunchDuration = 0.5f;
        private const int UnlockPunchVibrato = 5;

        [SerializeField] private BoosterType boosterType;
        [SerializeField] private Button button;
        [SerializeField] private GameObject lockedImage;
        [SerializeField] private GameObject boosterImage;
        [SerializeField] private Image backImage;
        [SerializeField] private Sprite activeSprite;
        [SerializeField] private Sprite passiveSprite;
        [SerializeField] private TextMeshProUGUI unlockLevelText;
        [SerializeField] private GameObject amountImage;
        [SerializeField] private GameObject plusImage;
        [SerializeField] private TextMeshProUGUI amountText;

        public event Action<BoosterType> Clicked;

        private bool _isUnlocked;

        private void Start()
        {
            button.onClick.AddListener(OnButtonClicked);
        }

        public void Refresh(int unlockLevel, int currentLevel, int amount)
        {
            _isUnlocked = currentLevel >= unlockLevel;

            lockedImage.SetActive(!_isUnlocked);
            boosterImage.SetActive(_isUnlocked);
            backImage.sprite = _isUnlocked ? activeSprite : passiveSprite;
            unlockLevelText.SetText("LV." + unlockLevel);
            amountImage.SetActive(_isUnlocked && amount > 0);
            plusImage.SetActive(_isUnlocked && amount <= 0);

            if (amount > 0)
            {
                amountText.SetText(amount.ToString());
            }
        }

        public void PlayUnlockAnimation()
        {
            var imageTransform = boosterImage.transform;
            imageTransform.DOKill(true);
            imageTransform.DOPunchScale(Vector3.one * UnlockPunchScale, UnlockPunchDuration, UnlockPunchVibrato)
                .SetLink(gameObject);
        }

        private void OnButtonClicked()
        {
            if (!_isUnlocked)
            {
                return;
            }

            Clicked?.Invoke(boosterType);
        }
    }
}
