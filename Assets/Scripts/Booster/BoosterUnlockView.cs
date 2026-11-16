using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

namespace Booster
{
    public class BoosterUnlockView: BaseView
    {
        [SerializeField] private Image boosterImage;
        [SerializeField] private TextMeshProUGUI boosterNameText;
        [SerializeField] private TextMeshProUGUI boosterInfoText;
        [SerializeField] private Image boosterBoardImage;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Sprite hammerSprite;
        [SerializeField] private Sprite fanSprite;
        [SerializeField] private Sprite handSprite;
        [SerializeField] private Sprite hammerBoardSprite;
        [SerializeField] private Sprite fanBoardSprite;
        [SerializeField] private Sprite handBoardSprite;

        public event Action ClaimButtonClicked;
        public event Action CloseButtonClicked;

        private void Start()
        {
            claimButton.onClick.AddListener(OnClaimButtonClicked);
            closeButton.onClick.AddListener(OnCloseButtonClicked);
        }

        public void SetBooster(BoosterType boosterType)
        {
            switch (boosterType)
            {
                case BoosterType.Shuffle:
                    boosterImage.sprite = fanSprite;
                    boosterBoardImage.sprite = fanBoardSprite;
                    boosterNameText.SetText("Fan Booster Unlocked");
                    boosterInfoText.SetText("You can shuffle all coins on the board.");
                    break;
                case BoosterType.Hammer:
                    boosterImage.sprite = hammerSprite;
                    boosterBoardImage.sprite = hammerBoardSprite;
                    boosterNameText.SetText("Hammer Booster Unlocked");
                    boosterInfoText.SetText("You can break one coin on the board.");
                    break;
                case BoosterType.Hand:
                    boosterImage.sprite = handSprite;
                    boosterBoardImage.sprite = handBoardSprite;
                    boosterNameText.SetText("Hand Booster Unlocked");
                    boosterInfoText.SetText("You can move one coin to another slot.");
                    break;
            }
        }

        private void OnClaimButtonClicked()
        {
            ClaimButtonClicked?.Invoke();
        }

        private void OnCloseButtonClicked()
        {
            CloseButtonClicked?.Invoke();
        }
    }
}