using System;
using DG.Tweening;
using GameConfig;
using General;
using General.EventDispatcher;
using OutOfMoves;
using SavedData;
using UI.General;
using UI.Settings;

namespace Tournament
{
    public class TournamentPresenter : BasePresenterWithData<TournamentView, TournamentViewData>
    {
        private const float InfoShowDelay = 0.5f;

        private ITournamentService _tournamentService;
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;
        private ISavedDataService _savedDataService;
        private TournamentModel _tournamentModel;
        private Tween _infoShowDelay;
        private bool _isWinViewShown;

        protected override void OnInitialize()
        {
            _tournamentService = ServiceLocator.GetService<ITournamentService>();
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            _savedDataService = ServiceLocator.GetService<ISavedDataService>();
            _tournamentModel = _savedDataService.GetModel<TournamentModel>();
            View.ContinueClicked += OnContinueClicked;
            View.InfoClicked += OnInfoClicked;
            View.RefreshRequested += RefreshRemainingTime;
            View.StepAnimationCompleted += OnStepAnimationCompleted;
        }

        protected override void OnDataSet()
        {
            _isWinViewShown = false;
            View.SetData(Data);
            View.SetGiftAmount(_savedDataService.GetModel<RemoteConfigModel>().tournamentWinCoinPrize);
        }

        public override void ViewShown()
        {
            SetBannerVisibility(false);
            RefreshRemainingTime();
            View.PlayStepAnimation(Data);
            _infoShowDelay?.Kill();
            if (!_tournamentModel.InfoShown)
            {
                _infoShowDelay = DOVirtual.DelayedCall(InfoShowDelay, ShowInfo);
            }
        }

        public override void ViewHidden()
        {
            _infoShowDelay?.Kill();
            SetBannerVisibility(true);
        }

        public override void Cleanup()
        {
            _infoShowDelay?.Kill();
            View.ContinueClicked -= OnContinueClicked;
            View.InfoClicked -= OnInfoClicked;
            View.RefreshRequested -= RefreshRemainingTime;
            View.StepAnimationCompleted -= OnStepAnimationCompleted;
            base.Cleanup();
        }

        private void OnInfoClicked()
        {
            _infoShowDelay?.Kill();
            ShowInfo();
        }

        private void SetBannerVisibility(bool isVisible)
        {
            if (_savedDataService.GetModel<SettingsModel>().IsNoAds)
            {
                return;
            }

            if (isVisible)
            {
                YoogoLabManager.ShowBanner();
            }
            else
            {
                YoogoLabManager.HideBanner();
            }

            _eventDispatcherService.Dispatch(new BannerVisibilityChangedSignal(isVisible));
        }

        private void ShowInfo()
        {
            var presenter = _uiService.ShowPopup<TournamentInfoPresenter>();
            if (presenter == null)
            {
                throw new InvalidOperationException("Tournament info view could not be found.");
            }

            if (!_tournamentModel.InfoShown)
            {
                _tournamentModel.InfoShown = true;
                _savedDataService.SaveData(_tournamentModel);
            }
        }

        private void RefreshRemainingTime()
        {
            _tournamentService.Refresh();
            View.SetRemainingTime(_tournamentService.ActiveRemainingTime);
        }

        private void OnContinueClicked()
        {
            if (Data.Mode == TournamentViewMode.Win)
            {
                return;
            }

            _uiService.HidePopup<TournamentPresenter>();

            switch (Data.Continuation)
            {
                case TournamentContinuation.CompleteLevel:
                    _eventDispatcherService.Dispatch(new TournamentProgressContinuedSignal());
                    break;
                case TournamentContinuation.ShowRestart:
                    _uiService.ShowPopup<RestartPresenter>();
                    break;
            }
        }

        private void OnStepAnimationCompleted()
        {
            if (Data.Mode != TournamentViewMode.Win || _isWinViewShown)
            {
                return;
            }

            _isWinViewShown = true;
            _uiService.ShowPopup<TournamentWinPresenter>();
        }
    }

    public sealed class TournamentProgressContinuedSignal : ISignal
    {
    }
}