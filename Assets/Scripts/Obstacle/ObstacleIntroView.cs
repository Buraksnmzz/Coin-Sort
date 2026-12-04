using System;
using Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Obstacle
{
    public class ObstacleIntroView : BaseView
    {
        [SerializeField] private TextMeshProUGUI obstacleName;
        [SerializeField] private TextMeshProUGUI obstacleDescription;
        [SerializeField] private Image obstacleImage;
        [SerializeField] private Button continueButton;
        [SerializeField] private Sprite rainbowSprite;
        [SerializeField] private Sprite hiddenSprite;
        [SerializeField] private Sprite stickySprite;
        [SerializeField] private Sprite icedSprite;

        public event Action ContinueButtonClicked;

        private void Start()
        {
            continueButton.onClick.AddListener(OnContinueButtonClicked);
        }

        public void SetObstacle(CoinType obstacleType)
        {
            switch (obstacleType)
            {
                case CoinType.Rainbow:
                    obstacleImage.sprite = rainbowSprite;
                    obstacleName.SetText("Rainbow Coin Unlocked");
                    obstacleDescription.SetText("Rainbow coins transform into the coin type beneath them.");
                    break;
                case CoinType.Hidden:
                    obstacleImage.sprite = hiddenSprite;
                    obstacleName.SetText("Hidden Coins Unlocked");
                    obstacleDescription.SetText("Move the top coins to reveal the hidden coins.");
                    break;
                case CoinType.Sticky:
                    obstacleImage.sprite = stickySprite;
                    obstacleName.SetText("Sticky Coins Unlocked");
                    obstacleDescription.SetText("Sticky coins move together until their stack is completed.");
                    break;
                case CoinType.Iced:
                    obstacleImage.sprite = icedSprite;
                    obstacleName.SetText("Iced Coins Unlocked");
                    obstacleDescription.SetText("Deal coins to break the ice before moving iced coins.");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(obstacleType), obstacleType, null);
            }
        }

        private void OnContinueButtonClicked()
        {
            ContinueButtonClicked?.Invoke();
        }
    }
}