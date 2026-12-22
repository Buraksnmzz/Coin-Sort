using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Booster
{
    public class BoosterSelectView: BaseView
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Image boosterImage;
        [SerializeField] private Sprite hammerSprite;
        [SerializeField] private Sprite handSprite;
        [SerializeField] private TextMeshProUGUI boosterInfoText;
    }
}