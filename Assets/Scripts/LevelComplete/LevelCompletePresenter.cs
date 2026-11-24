using General;
using General.EventDispatcher;
using UI.General;

namespace LevelComplete
{
    public class LevelCompletePresenter: BasePresenter<LevelCompleteView>
    {
        private IUIService _uiService;
        private IEventDispatcherService _eventDispatcherService;

        protected override void OnInitialize()
        {
            _uiService = ServiceLocator.GetService<IUIService>();
            _eventDispatcherService = ServiceLocator.GetService<IEventDispatcherService>();
            View.NextLevelButtonClicked += OnNextLevelButtonClicked;
        }

        public override void Cleanup()
        {
            View.NextLevelButtonClicked -= OnNextLevelButtonClicked;
            base.Cleanup();
        }

        private void OnNextLevelButtonClicked()
        {
            _uiService.HidePopup<LevelCompletePresenter>();
            _eventDispatcherService.Dispatch(new LevelCompleteContinuedSignal());
        }
    }

    public sealed class LevelCompleteContinuedSignal : ISignal
    {
    }
}