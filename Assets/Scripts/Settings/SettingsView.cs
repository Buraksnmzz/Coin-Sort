using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Settings
{
    public class SettingsView : BaseView
    {
        [SerializeField] private Button soundButton;
        [SerializeField] private Button musicButton;
        [SerializeField] private Button hapticButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Image soundImage;
        [SerializeField] private Image musicImage;
        [SerializeField] private Image hapticImage;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;
        [SerializeField] private Sprite musicOnSprite;
        [SerializeField] private Sprite musicOffSprite;
        [SerializeField] private Sprite hapticOnSprite;
        [SerializeField] private Sprite hapticOffSprite;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button restorePurchaseButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button aboutButton;
        [SerializeField] private TextMeshProUGUI restartText;

        public event Action OnSoundToggled;
        public event Action OnMusicToggled;
        public event Action OnHapticToggled;
        public event Action RestartClicked;
        public event Action RestorePurchaseClicked;
        public event Action LanguageClicked;
        public event Action AboutClicked;

        protected override void Awake()
        {
            base.Awake();
            soundButton.onClick.AddListener(OnSoundClicked);
            musicButton.onClick.AddListener(OnMusicClicked);
            hapticButton.onClick.AddListener(OnHapticClicked);
            backButton.onClick.AddListener(OnBackClicked);
            restartButton.onClick.AddListener(OnRestartClicked);
            restorePurchaseButton.onClick.AddListener(OnRestorePurchaseClicked);
            languageButton.onClick.AddListener(OnLanguageClicked);
            aboutButton.onClick.AddListener(OnAboutClicked);
        }

        public void SetSettings(bool isSoundOn, bool isMusicOn, bool isHapticOn, bool isDailyChallenge)
        {
            soundImage.sprite = isSoundOn ? soundOnSprite : soundOffSprite;
            musicImage.sprite = isMusicOn ? musicOnSprite : musicOffSprite;
            hapticImage.sprite = isHapticOn ? hapticOnSprite : hapticOffSprite;
            restartText.SetText(isDailyChallenge ? "Leave" : "Restart");
        }

        public void SetSound(bool isOn)
        {
            soundImage.sprite = isOn ? soundOnSprite : soundOffSprite;
        }

        public void SetMusic(bool isOn)
        {
            musicImage.sprite = isOn ? musicOnSprite : musicOffSprite;
        }

        public void SetHaptic(bool isOn)
        {
            hapticImage.sprite = isOn ? hapticOnSprite : hapticOffSprite;
        }

        private void OnAboutClicked()
        {
            AboutClicked?.Invoke();
        }

        private void OnRestartClicked()
        {
            RestartClicked?.Invoke();
        }

        private void OnMusicClicked()
        {
            OnMusicToggled?.Invoke();
        }

        private void OnLanguageClicked()
        {
            LanguageClicked?.Invoke();
        }

        public void SetRestoreButton()
        {
#if UNITY_IOS
            restorePurchaseButton.gameObject.SetActive(true);
#else
            restorePurchaseButton.gameObject.SetActive(false);
#endif
        }

        private void OnRestorePurchaseClicked()
        {
            RestorePurchaseClicked?.Invoke();
        }

        private void OnBackClicked()
        {
            Hide();
        }

        private void OnHapticClicked()
        {
            OnHapticToggled?.Invoke();
        }

        private void OnSoundClicked()
        {
            OnSoundToggled?.Invoke();
        }
    }
}
