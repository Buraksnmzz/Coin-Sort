using DailyChallenge;
using Gameplay;
using General;
using General.EventDispatcher;
using IAP;
using OutOfMoves;
using SavedData;
using Settings;
using Sound;
using UI.General;

namespace UI.Settings
{
    public class SettingsPresenter : BasePresenter<SettingsView>
    {
        private ISavedDataService _savedDataService;
        private ISoundService _soundService;
        private IEventDispatcherService _eventDispatcherService;
        private IUIService _uiService;
        private IIAPService _iapService;
        private IDailyChallengeService _dailyChallengeService;
        private SettingsModel _settingsModel;

        protected override void OnInitialize()
        {
            base.OnInitialize();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _soundService = ServiceLocator.GetService<ISoundService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _iapService = ServiceLocator.GetService<IIAPService>();
            _dailyChallengeService = ServiceLocator.GetService<IDailyChallengeService>();
            _settingsModel = _savedDataService.GetModel<SettingsModel>();

            View.OnSoundToggled += OnSoundToggled;
            View.OnMusicToggled += OnMusicToggled;
            View.OnHapticToggled += OnHapticToggled;
            View.RestartClicked += OnRestartClicked;
            View.RestorePurchaseClicked += OnRestorePurchaseClicked;
            View.LanguageClicked += OnLanguageClicked;
            View.AboutClicked += OnAboutClicked;
        }

        public override void ViewShown()
        {
            base.ViewShown();
            View.SetRestoreButton();
            View.SetSettings(
                _settingsModel.IsSoundOn,
                _settingsModel.IsMusicOn,
                _settingsModel.IsHapticOn,
                _dailyChallengeService.HasActiveDailyChallengeGame);
        }

        public override void Cleanup()
        {
            View.OnSoundToggled -= OnSoundToggled;
            View.OnMusicToggled -= OnMusicToggled;
            View.OnHapticToggled -= OnHapticToggled;
            View.RestartClicked -= OnRestartClicked;
            View.RestorePurchaseClicked -= OnRestorePurchaseClicked;
            View.LanguageClicked -= OnLanguageClicked;
            View.AboutClicked -= OnAboutClicked;
            base.Cleanup();
        }

        private void OnSoundToggled()
        {
            _settingsModel.IsSoundOn = !_settingsModel.IsSoundOn;
            SaveSettings();
            View.SetSound(_settingsModel.IsSoundOn);
        }

        private void OnMusicToggled()
        {
            _settingsModel.IsMusicOn = !_settingsModel.IsMusicOn;
            SaveSettings();
            View.SetMusic(_settingsModel.IsMusicOn);

            if (_settingsModel.IsMusicOn)
            {
                _soundService.PlayMusic();
                return;
            }

            _soundService.StopMusic();
        }

        private void OnHapticToggled()
        {
            _settingsModel.IsHapticOn = !_settingsModel.IsHapticOn;
            SaveSettings();
            View.SetHaptic(_settingsModel.IsHapticOn);
        }

        private void OnRestartClicked()
        {
            _uiService.HidePopup<SettingsPresenter>();

            if (_dailyChallengeService.HasActiveDailyChallengeGame)
            {
                _dailyChallengeService.ClearActiveDailyChallengeGame();
                _uiService.HidePopup<GameplayPresenter>(false);
                _uiService.ShowPopup<GameplayPresenter>(false, false);
                return;
            }

            _eventDispatcherService.Dispatch(new RestartLevelSignal());
        }

        private void OnRestorePurchaseClicked()
        {
            _iapService.RestorePurchasesIOS();
        }

        private void OnLanguageClicked()
        {
            _uiService.ShowPopup<LanguageSelectPresenter>();
        }

        private void OnAboutClicked()
        {
            _uiService.ShowPopup<AboutPresenter>();
        }

        private void SaveSettings()
        {
            _savedDataService.SaveData(_settingsModel);
        }
    }
}