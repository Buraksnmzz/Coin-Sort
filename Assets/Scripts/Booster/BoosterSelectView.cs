using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Booster
{
    public class BoosterSelectView : BaseView
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Image boosterImage;
        [SerializeField] private Sprite hammerSprite;
        [SerializeField] private Sprite handSprite;
        [SerializeField] private TextMeshProUGUI boosterInfoText;

        public event Action CloseButtonClicked;

        protected override void Awake()
        {
            base.Awake();
            backgroundImage.gameObject.SetActive(false);
        }

        private void Start()
        {
            closeButton.onClick.AddListener(OnCloseButtonClicked);
        }

        public void SetBooster(BoosterType boosterType)
        {
            switch (boosterType)
            {
                case BoosterType.Hammer:
                    boosterImage.sprite = hammerSprite;
                    boosterInfoText.SetText("Select a slot to break its coins.");
                    break;
                case BoosterType.Hand:
                    boosterImage.sprite = handSprite;
                    boosterInfoText.SetText("Select coins and move them to another slot.");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(boosterType), boosterType, null);
            }
        }

        private void OnCloseButtonClicked()
        {
            CloseButtonClicked?.Invoke();
        }
    }
}