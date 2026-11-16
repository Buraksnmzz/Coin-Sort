using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Booster
{
    public class BoosterButton : MonoBehaviour
    {
        [SerializeField] private BoosterType boosterType;
        [SerializeField] private Button button;
        [SerializeField] private GameObject lockedImage;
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
            unlockLevelText.SetText(unlockLevel.ToString());
            amountImage.SetActive(_isUnlocked && amount > 0);
            plusImage.SetActive(_isUnlocked && amount <= 0);

            if (amount > 0)
            {
                amountText.SetText(amount.ToString());
            }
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
