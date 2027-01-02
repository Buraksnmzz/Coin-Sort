using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Booster;
using DailyChallenge;
using General;
using Sound;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay
{
    public class GameplayView : BaseView
    {
        private const float LevelProgressFillDuration = 0.5f;
        private const float TutorialStartDelay = 0.3f;

        [SerializeField] private Board board;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private Image levelProgressFillImage;
        [SerializeField] private Image hammerIconImage;
        [SerializeField] private Image fanImage;
        [SerializeField] private Image fanRotateImage;
        [SerializeField] private ParticleSystem fanParticle;
        [SerializeField] private ParticleSystem hammerHitParticle;
        [SerializeField] private ParticleSystem levelCompleteConfettiParticle;
        [SerializeField] private Image fanIconImage;
        [SerializeField] private Button nextBoardButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button dailyRewardButton;
        [SerializeField] private Button offerButton;
        [SerializeField] private Button previousBoardButton;
        [SerializeField] private Button dealButton;
        private Vector2 dealButtonReferenceBoardSize = new Vector2(720f, 1054f);
        private Vector2 dealButtonReferenceSize = new Vector2(375f, 99f);
        private Vector2 dealButtonReferencePosition = new Vector2(0f, -446f);
        [SerializeField] private float smallBoardDealButtonYOffset = 10f;
        [SerializeField] private BoosterButton shuffleBoosterButton;
        [SerializeField] private BoosterButton hammerBoosterButton;
        [SerializeField] private BoosterButton handBoosterButton;
        [SerializeField] private BoosterButton swapBoosterButton;
        [SerializeField] private Button autoPlayButton;
        [SerializeField] private Button stopAutoPlayButton;
        [SerializeField] private Button debugEasyDealButton;
        [SerializeField] private Button debugBasicDealButton;
        [SerializeField] private Button debugHardDealButton;
        [SerializeField] private Button debugAutoMergeDealButton;
        [SerializeField] private Button debugSmartDealButton;
        [SerializeField] private Button livesButton;    
        [SerializeField] private Button goldButton;
        [SerializeField] private TextMeshProUGUI livesText;
        [SerializeField] private TextMeshProUGUI goldText;
        [SerializeField] private TextMeshProUGUI livesFillCounterText;
        [SerializeField] private TextMeshProUGUI fullText;
        [SerializeField] private TextMeshProUGUI debugDealtTypeText;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button progressiveOfferButton;
        [SerializeField] private Button dailyChallengeButton;
        [SerializeField] private GameObject dailyChallengeLockImage;
        [SerializeField] private TextMeshProUGUI dcUnlockLevelText;
        [SerializeField] private TextMeshProUGUI dailyText;
        [SerializeField] private Image dailyImage;
        [SerializeField] private Image dailyIconImage;
        [SerializeField] private Sprite dailyActiveSprite;
        [SerializeField] private Sprite dailyPassiveSprite;
        [SerializeField] private Button tournamentButton;
        [SerializeField] private Image tournamentImage;
        [SerializeField] private Image tournamentIconImage;
        [SerializeField] private Sprite tournamentActiveSprite;
        [SerializeField] private Sprite tournamentPassiveSprite;
        [SerializeField] private TextMeshProUGUI tournamentTimeRemainingText;
        [SerializeField] private TextMeshProUGUI tournamentNextRemainingText;
        [SerializeField] private TextMeshProUGUI tournamentUnlockLevelText;
        [SerializeField] private TextMeshProUGUI tournamentText;
        [SerializeField] private GameObject tournamentLockImage;
        [SerializeField] private TextMeshProUGUI progressiveOfferRemainingText;
        [SerializeField] private GameObject topbar2;
        [SerializeField] private GameObject normalLevelInfo;
        [SerializeField] private GameObject dailyChallengeLevelInfo;
        [SerializeField] private Image difficultyImageDc;
        [SerializeField] private Sprite hardSpriteDc;
        [SerializeField] private Sprite normalSpriteDc;
        [SerializeField] private TextMeshProUGUI dateText;
        [SerializeField] private TextMeshProUGUI remainingMovesText;
        [SerializeField] private GameObject remainingTimeObject;
        [SerializeField] private TextMeshProUGUI remainingTimeText;
        [SerializeField] private GameObject hardTextDc;
        [SerializeField] private GameObject normalTextDc;
        [SerializeField] private Button dcBackButton;
        [SerializeField] private Button dcHomeButton;
        [SerializeField] private GameObject tutorialMaskImage;
        [SerializeField] private TextMeshProUGUI tutorialInfoText;
        [SerializeField] private Transform handImage;
        [SerializeField] private GridLayoutGroup boardGridLayoutGroup;
        [SerializeField] private Image boardImage;
        [SerializeField] private Sprite boardSpriteNormal;
        [SerializeField] private Sprite boardSpriteSmall;
        private readonly Vector2 _boardReferenceSize = new Vector2(720f, 1052f);
        //private readonly Vector2 _boardReferenceCellSize = new Vector2(105f, 250f);
        private readonly Vector2 _boardReferenceCellSize = new Vector2(110f, 260f);
        //private readonly Vector2 _boardReferenceSpacing = new Vector2(16f, 25f);
        private readonly Vector2 _boardReferenceSpacing = new Vector2(14f, 26f);
        private Vector2 compactBoardHeightAndTop = new Vector2(1052f, 29f);
        private Vector2 mediumBoardHeightAndTop = new Vector2(1065f, 34f);
        private Vector2 tallBoardHeightAndTop = new Vector2(1082f, 42f);
        private const float SmallDailyChallengeTopPaddingMultiplier = 1.7f;
        [SerializeField] private VerticalLayoutGroup gameplayVerticalLayoutGroup;
        [SerializeField] private Vector3 tutorialHandOffset;
        [SerializeField] private GameObject infiniteLivesImage;
        [SerializeField] private GameObject dcIndicatorText;
        [SerializeField] private GameObject dealText;
        [SerializeField] private GameObject coinNotifyImage;
        [SerializeField] private float tutorialMergeMaskAlpha = 0.2f;
        [SerializeField] private DailyChallengeAnimationManager dailyChallengeAnimationManager;

        public event Action NextBoardButtonClicked;
        public event Action SettingsButtonClicked;
        public event Action PreviousBoardButtonClicked;
        public event Action AutoPlayButtonClicked;
        public event Action StopAutoPlayButtonClicked;
        public event Action DailyRewardButtonClicked;
        public event Action WelcomeOfferButtonClicked;
        public event Action LivesButtonClicked;
        public event Action GoldButtonClicked;
        public event Action LivesRefreshRequested;
        public event Action DailyRewardRefreshRequested;
        public event Action InitialOutOfMovesDelayElapsed;
        public event Action OpeningCoinAnimationCompleted;
        public event Action<IReadOnlyList<int>> CoinsCreated;
        public event Action<int, int> HighestTierCoinsDestroyed;
        public event Action<BoardState> BoardStateChanged;
        public event Action<int, float> RentalTimeChanged
        {
            add => board.RentalTimeChanged += value;
            remove => board.RentalTimeChanged -= value;
        }
        public event Action<BoosterType> BoosterButtonClicked;
        public event Action<BoosterType> BoosterApplied;
        public event Action<SlotState, Slot> LockedSlotClicked;
        public event Action RewardedCoinClicked;
        public event Action ProgressiveOfferClicked;
        public event Action DailyChallengeButtonClicked;
        public event Action DailyChallengeBackButtonClicked;
        public event Action DailyChallengeHomeButtonClicked;
        public event Action ProgressiveOfferRefreshRequested;
        public event Action WelcomeOfferRefreshRequested;
        public event Action LevelProgressFillCompleted;
        public event Action TournamentButtonClicked;
        public event Action TournamentRefreshRequested;
        public event Action ShopButtonClicked;
        public event Action<float> DailyChallengeTicked;
        public event Action DailyChallengeSlotClicked
        {
            add => board.DailyChallengeSlotClicked += value;
            remove => board.DailyChallengeSlotClicked -= value;
        }
        public event Action<bool> DailyChallengeMoveCompleted;
        public event Action TutorialCompleted;

        private Tween _levelProgressFillTween;
        private RectTransform _dealTextRect;
        private Vector2 _dealTextRestPosition;
        private bool _boardLayoutRefreshPending;
        private bool _hasXpFlightLevelUpdate;
        private bool _hasFirstXpIconReachedTarget;
        private bool _hasPendingLevelProgress;
        private bool _isCompletingLevel;
        private float _pendingLevelProgress;
        private bool _isDailyChallenge;
        private bool _isTutorialActive;
        private int _tutorialStepIndex;
        private Transform _highlightedTutorialTarget;
        private Transform _highlightedTutorialTargetParent;
        private int _highlightedTutorialTargetSiblingIndex;
        private Transform _tutorialHandParent;
        private int _tutorialHandSiblingIndex;
        private Image _tutorialHandImage;
        private Image _tutorialMask;
        private float _tutorialMaskDefaultAlpha;
        private IHapticService _hapticService;
        private ISoundService _soundService;

        private static readonly int[] TutorialSlotSequence =
        {
            0, 1,
            2, 1,
            1, 0,
            2, 0,
            0, 3,
            4, 3
        };

        protected override void Awake()
        {
            base.Awake();
            _hapticService = ServiceLocator.GetService<IHapticService>();
            _soundService = ServiceLocator.GetService<ISoundService>();
            ExcludeButtonFromClickSound(dealButton);
            _dealTextRect = (RectTransform)dealText.transform;
            _dealTextRestPosition = _dealTextRect.anchoredPosition;
            dealButton.image.RegisterDirtyVerticesCallback(SyncDealTextPosition);
            SyncDealTextPosition();
            _tutorialMask = tutorialMaskImage.GetComponent<Image>();
            _tutorialMaskDefaultAlpha = _tutorialMask.color.a;
            tutorialMaskImage.SetActive(false);
            tutorialInfoText.gameObject.SetActive(false);
            handImage.gameObject.SetActive(false);
            _tutorialHandImage = handImage.GetComponent<Image>();
            _tutorialHandImage.raycastTarget = false;
            _tutorialHandParent = handImage.parent;
            _tutorialHandSiblingIndex = handImage.GetSiblingIndex();
            hammerHitParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            fanImage.rectTransform.localScale = Vector3.zero;
            fanParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public override void Show()
        {
            base.Show();
            RefreshLayout();
        }

        public void RefreshLayout()
        {
            _boardLayoutRefreshPending = true;
        }

        private void OnRectTransformDimensionsChange()
        {
            RefreshLayout();
        }

        private void LateUpdate()
        {
            if (!_boardLayoutRefreshPending)
            {
                return;
            }

            _boardLayoutRefreshPending = false;
            if (boardGridLayoutGroup.enabled)
            {
                RefreshBoardLayout();
            }
        }

        private void RefreshBoardLayout()
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                (RectTransform)gameplayVerticalLayoutGroup.transform);

            var boardRectTransform = (RectTransform)boardGridLayoutGroup.transform;
            var boardSize = boardRectTransform.rect.size;
            var scale = Mathf.Min(boardSize.x / _boardReferenceSize.x, boardSize.y / _boardReferenceSize.y);
            float topPadding;
            if (boardImage.sprite == boardSpriteSmall && _isDailyChallenge)
            {
                var spriteSize = boardSpriteSmall.rect.size;
                var spriteScale = Mathf.Min(boardSize.x / spriteSize.x, boardSize.y / spriteSize.y);
                scale = spriteSize.x * spriteScale / _boardReferenceSize.x;
                var topInset = (boardSize.y - spriteSize.y * spriteScale) * 0.5f;
                topPadding = (topInset + compactBoardHeightAndTop.y * scale) * SmallDailyChallengeTopPaddingMultiplier;
            }
            else
            {
                var lower = boardSize.y <= mediumBoardHeightAndTop.x * scale ? compactBoardHeightAndTop : mediumBoardHeightAndTop;
                var upper = boardSize.y <= mediumBoardHeightAndTop.x * scale ? mediumBoardHeightAndTop : tallBoardHeightAndTop;
                var t = Mathf.InverseLerp(lower.x * scale, upper.x * scale, boardSize.y);
                topPadding = Mathf.Lerp(lower.y, upper.y, t) * scale;
            }

            boardGridLayoutGroup.cellSize = _boardReferenceCellSize * scale;
            boardGridLayoutGroup.spacing = _boardReferenceSpacing * scale;
            boardGridLayoutGroup.padding = new RectOffset(0, 0, Mathf.RoundToInt(topPadding), 0);
            LayoutRebuilder.ForceRebuildLayoutImmediate(boardRectTransform);
            RefreshDealButtonLayout(boardSize);
            board.RefreshCoinLayouts();
        }

        private void RefreshDealButtonLayout(Vector2 boardSize)
        {
            var referenceSpriteSize = boardSpriteNormal.rect.size;
            var spriteSize = boardImage.sprite.rect.size;
            var referenceSpriteScale = Mathf.Min(
                dealButtonReferenceBoardSize.x / referenceSpriteSize.x,
                dealButtonReferenceBoardSize.y / referenceSpriteSize.y);
            var boardSpriteScale = Mathf.Min(
                boardSize.x / spriteSize.x,
                boardSize.y / spriteSize.y);
            var scale = boardSpriteScale / referenceSpriteScale;
            var dealButtonRectTransform = (RectTransform)dealButton.transform;
            dealButtonRectTransform.anchorMin = Vector2.one * 0.5f;
            dealButtonRectTransform.anchorMax = Vector2.one * 0.5f;
            dealButtonRectTransform.sizeDelta = dealButtonReferenceSize * scale;
            var position = dealButtonReferencePosition * scale;
            position.y += (referenceSpriteSize.y - spriteSize.y) * boardSpriteScale * 0.5f;
            if (boardImage.sprite == boardSpriteSmall)
            {
                position.y += smallBoardDealButtonYOffset * scale;
            }

            dealButtonRectTransform.anchoredPosition = position;
        }

        private void Start()
        {
            hammerIconImage.transform.localScale = Vector3.zero;
            hammerIconImage.transform.localRotation = Quaternion.identity;
            nextBoardButton.onClick.AddListener(OnNextBoardButtonClicked);
            previousBoardButton.onClick.AddListener(OnPreviousBoardButtonClicked);
            dealButton.onClick.AddListener(OnDealButtonClicked);
            autoPlayButton.onClick.AddListener(OnAutoPlayButtonClicked);
            stopAutoPlayButton.onClick.AddListener(OnStopAutoPlayButtonClicked);
            debugEasyDealButton.onClick.AddListener(OnDebugEasyDealButtonClicked);
            debugBasicDealButton.onClick.AddListener(OnDebugBasicDealButtonClicked);
            debugHardDealButton.onClick.AddListener(OnDebugHardDealButtonClicked);
            debugAutoMergeDealButton.onClick.AddListener(OnDebugAutoMergeDealButtonClicked);
            debugSmartDealButton.onClick.AddListener(OnDebugSmartDealButtonClicked);
            shuffleBoosterButton.Clicked += OnBoosterButtonClicked;
            hammerBoosterButton.Clicked += OnBoosterButtonClicked;
            handBoosterButton.Clicked += OnBoosterButtonClicked;
            swapBoosterButton.Clicked += OnBoosterButtonClicked;
            dailyRewardButton.onClick.AddListener(OnDailyRewardButtonClicked);
            settingsButton.onClick.AddListener(()=>SettingsButtonClicked?.Invoke());
            offerButton.onClick.AddListener(() => WelcomeOfferButtonClicked?.Invoke());
            livesButton.onClick.AddListener(OnLivesButtonClicked);
            goldButton.onClick.AddListener(OnGoldButtonClicked);
            progressiveOfferButton.onClick.AddListener(() => ProgressiveOfferClicked?.Invoke());
            dailyChallengeButton.onClick.AddListener(() => DailyChallengeButtonClicked?.Invoke());
            dcBackButton.onClick.AddListener(() => DailyChallengeBackButtonClicked?.Invoke());
            dcHomeButton.onClick.AddListener(() => DailyChallengeHomeButtonClicked?.Invoke());
            tournamentButton.onClick.AddListener(() => TournamentButtonClicked?.Invoke());
            shopButton.onClick.AddListener(() => ShopButtonClicked?.Invoke());
        }

        private void Update()
        {
            if (_isDailyChallenge)
            {
                DailyChallengeTicked?.Invoke(Time.unscaledDeltaTime);
                return;
            }

            LivesRefreshRequested?.Invoke();
            DailyRewardRefreshRequested?.Invoke();
            WelcomeOfferRefreshRequested?.Invoke();
            ProgressiveOfferRefreshRequested?.Invoke();
            TournamentRefreshRequested?.Invoke();
        }

        public void SetProgressiveOffer(TimeSpan remaining, bool isAvailable)
        {
            progressiveOfferButton.gameObject.SetActive(isAvailable);
            if (isAvailable)
                progressiveOfferRemainingText.SetText(
                    $"{(int)remaining.TotalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}");
        }

        public void SetWelcomeOfferActive(bool isActive)
        {
            offerButton.gameObject.SetActive(isActive);
        }

        public void SetTournament(
            bool isUnlocked,
            bool isActive,
            bool isAvailable,
            TimeSpan activeRemainingTime,
            TimeSpan nextTournamentRemainingTime,
            int unlockLevel)
        {
            tournamentButton.gameObject.SetActive(true);
            tournamentButton.interactable = isUnlocked && (isActive || isAvailable);
            tournamentImage.sprite = isUnlocked ? tournamentActiveSprite : tournamentPassiveSprite;
            tournamentIconImage.gameObject.SetActive(isUnlocked);
            tournamentLockImage.SetActive(!isUnlocked);
            tournamentUnlockLevelText.gameObject.SetActive(!isUnlocked);
            tournamentUnlockLevelText.SetText("Level " + unlockLevel);
            tournamentTimeRemainingText.gameObject.SetActive(isUnlocked && isActive);
            tournamentNextRemainingText.gameObject.SetActive(isUnlocked && !isActive && !isAvailable);
            tournamentText.gameObject.SetActive(isUnlocked && !isActive && isAvailable);

            if (isActive)
            {
                tournamentTimeRemainingText.SetText(
                    $"{(int)activeRemainingTime.TotalHours:00}:{activeRemainingTime.Minutes:00}:{activeRemainingTime.Seconds:00}");
                return;
            }

            tournamentNextRemainingText.SetText(
                $"{(int)nextTournamentRemainingTime.TotalHours:00}:{nextTournamentRemainingTime.Minutes:00}:{nextTournamentRemainingTime.Seconds:00}");
        }

        public void ShowInitialOutOfMovesAfterDelay()
        {
            StartCoroutine(WaitForInitialOutOfMoves());
        }

        private IEnumerator WaitForInitialOutOfMoves()
        {
            yield return new WaitForSecondsRealtime(1f);
            InitialOutOfMovesDelayElapsed?.Invoke();
        }

        private void OnDailyRewardButtonClicked()
        {
            DailyRewardButtonClicked?.Invoke();
        }

        private void OnLivesButtonClicked()
        {
            LivesButtonClicked?.Invoke();
        }

        private void OnGoldButtonClicked()
        {
            GoldButtonClicked?.Invoke();
        }

        public void SetGold(int totalGolds)
        {
            goldText.SetText(totalGolds.ToString());
        }

        public void SetCoinNotifyActive(bool isActive)
        {
            coinNotifyImage.SetActive(isActive);
        }

        public void SetLives(int currentLives, long nextLifeRegenerationRemainingSeconds, bool hasUnlimitedLives)
        {
            infiniteLivesImage.SetActive(hasUnlimitedLives);
            livesText.gameObject.SetActive(!hasUnlimitedLives);
            livesText.SetText(currentLives.ToString());
            var isFull = currentLives == Lives.LivesService.MaximumLives;
            fullText.gameObject.SetActive(isFull);
            livesFillCounterText.gameObject.SetActive(!isFull);

            if (!isFull)
            {
                var minutes = nextLifeRegenerationRemainingSeconds / 60;
                var seconds = nextLifeRegenerationRemainingSeconds % 60;
                livesFillCounterText.SetText($"{minutes:00}:{seconds:00}");
            }
        }

        public void SetBoard(BoardState boardState)
        {
            board.CoinsCreated -= OnCoinsCreated;
            board.CoinsCreated += OnCoinsCreated;
            board.BoardStateChanged -= OnBoardStateChanged;
            board.BoardStateChanged += OnBoardStateChanged;
            board.DealExecuted -= OnDealExecuted;
            board.DealExecuted += OnDealExecuted;
            board.HighestTierCoinsDestroyed -= OnHighestTierCoinsDestroyed;
            board.HighestTierCoinsDestroyed += OnHighestTierCoinsDestroyed;
            board.BoosterApplied -= OnBoosterApplied;
            board.BoosterApplied += OnBoosterApplied;
            board.HammerTargetSelected -= PlayHammerAnimation;
            board.HammerTargetSelected += PlayHammerAnimation;
            board.LockedSlotClicked -= OnLockedSlotClicked;
            board.LockedSlotClicked += OnLockedSlotClicked;
            board.RewardedCoinClicked -= OnRewardedCoinClicked;
            board.RewardedCoinClicked += OnRewardedCoinClicked;
            board.XpFlightStarted -= OnXpFlightStarted;
            board.XpFlightStarted += OnXpFlightStarted;
            board.FirstXpIconReachedTarget -= OnFirstXpIconReachedTarget;
            board.FirstXpIconReachedTarget += OnFirstXpIconReachedTarget;
            board.DailyChallengeMoveCompleted -= OnDailyChallengeMoveCompleted;
            board.DailyChallengeMoveCompleted += OnDailyChallengeMoveCompleted;
            board.CoinStackSelectionChanged -= OnCoinStackSelectionChanged;
            board.CoinStackSelectionChanged += OnCoinStackSelectionChanged;
            board.SlotSelected -= OnTutorialSlotSelected;
            board.SlotSelected += OnTutorialSlotSelected;
            board.SlotMoveStarted -= OnTutorialSlotMoveStarted;
            board.SlotMoveStarted += OnTutorialSlotMoveStarted;
            board.SlotMoveCompleted -= OnTutorialSlotMoveCompleted;
            board.SlotMoveCompleted += OnTutorialSlotMoveCompleted;
            board.Initialize(boardState);
            RefreshLayout();
        }

        public void PlayOpeningCoinAnimation()
        {
            var canvasGroup = panel.GetComponent<CanvasGroup>();
            canvasGroup.interactable = false;
            board.CreateOpeningCoinSequence().AppendCallback(() =>
            {
                canvasGroup.interactable = true;
                OpeningCoinAnimationCompleted?.Invoke();
            });
        }

        public void StartTutorial()
        {
            StartCoroutine(StartTutorialAfterDelay());
        }

        private IEnumerator StartTutorialAfterDelay()
        {
            yield return new WaitForSeconds(TutorialStartDelay);
            _isTutorialActive = true;
            _tutorialStepIndex = 0;
            boardGridLayoutGroup.enabled = false;
            ShowTutorialSlotStep();
        }

        private void OnTutorialSlotSelected(Slot slot)
        {
            if (!_isTutorialActive || _tutorialStepIndex >= TutorialSlotSequence.Length ||
                slot != board.GetSlot(TutorialSlotSequence[_tutorialStepIndex]) ||
                _tutorialStepIndex % 2 != 0)
            {
                return;
            }

            RestoreTutorialTarget();
            _tutorialStepIndex++;
            ShowTutorialSlotStep();
        }

        private void OnTutorialSlotMoveStarted(Slot sourceSlot, Slot targetSlot)
        {
            if (!_isTutorialActive || _tutorialStepIndex >= TutorialSlotSequence.Length ||
                targetSlot != board.GetSlot(TutorialSlotSequence[_tutorialStepIndex]) ||
                _tutorialStepIndex % 2 == 0)
            {
                return;
            }

            RestoreTutorialTarget();
            FadeOutTutorialHand(() => handImage.gameObject.SetActive(false));
            tutorialInfoText.gameObject.SetActive(false);
            if (IsTutorialMergeStep())
            {
                SetTutorialMaskAlpha(tutorialMergeMaskAlpha);
            }
        }

        private void OnTutorialSlotMoveCompleted(Slot sourceSlot, Slot targetSlot)
        {
            if (!_isTutorialActive || _tutorialStepIndex >= TutorialSlotSequence.Length ||
                targetSlot != board.GetSlot(TutorialSlotSequence[_tutorialStepIndex]) ||
                _tutorialStepIndex % 2 == 0)
            {
                return;
            }

            _tutorialStepIndex++;
            if (_tutorialStepIndex == TutorialSlotSequence.Length)
            {
                ShowTutorialDealStep();
                return;
            }

            ShowTutorialSlotStep();
        }

        private void ShowTutorialSlotStep()
        {
            var slot = board.GetSlot(TutorialSlotSequence[_tutorialStepIndex]);
            HighlightTutorialTarget(slot.transform);
            ShowTutorialGuidance(
                slot.transform,
                _tutorialStepIndex % 2 == 0 ? "Tap To Select" : "Tap To Move");
        }

        private void ShowTutorialDealStep()
        {
            HighlightTutorialTarget(dealButton.transform);
            ShowTutorialGuidance(dealButton.transform, "Tap To Deal");
        }

        private void HighlightTutorialTarget(Transform target)
        {
            _highlightedTutorialTarget = target;
            _highlightedTutorialTargetParent = target.parent;
            _highlightedTutorialTargetSiblingIndex = target.GetSiblingIndex();
            target.SetParent(panel, true);
            target.SetAsLastSibling();
        }

        private void RestoreTutorialTarget()
        {
            _highlightedTutorialTarget.SetParent(_highlightedTutorialTargetParent, true);
            _highlightedTutorialTarget.SetSiblingIndex(_highlightedTutorialTargetSiblingIndex);
            _highlightedTutorialTarget = null;
        }

        private void ShowTutorialGuidance(Transform target, string message)
        {
            SetTutorialMaskAlpha(_tutorialMaskDefaultAlpha);
            tutorialMaskImage.SetActive(true);
            tutorialInfoText.gameObject.SetActive(true);
            handImage.SetParent(panel, true);
            handImage.SetAsLastSibling();
            tutorialInfoText.SetText(message);

            if (handImage.gameObject.activeSelf)
                FadeOutTutorialHand(ShowAtTarget);
            else
                ShowAtTarget();

            void ShowAtTarget()
            {
                handImage.position = target.position + tutorialHandOffset;
                handImage.localScale = Vector3.one;
                var color = _tutorialHandImage.color;
                color.a = 0f;
                _tutorialHandImage.color = color;
                handImage.gameObject.SetActive(true);
                _tutorialHandImage.DOFade(1f, 0.2f)
                    .SetEase(Ease.OutQuad)
                    .SetLink(gameObject)
                    .OnComplete(() => handImage.DOScale(1.12f, 0.45f)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetLink(gameObject));
            }
        }

        private void FadeOutTutorialHand(TweenCallback onComplete)
        {
            handImage.DOKill();
            _tutorialHandImage.DOKill();
            _tutorialHandImage.DOFade(0f, 0.15f)
                .SetEase(Ease.InQuad)
                .SetLink(gameObject)
                .OnComplete(onComplete);
        }

        private void SetTutorialMaskAlpha(float alpha)
        {
            var color = _tutorialMask.color;
            color.a = alpha;
            _tutorialMask.color = color;
        }

        private bool IsTutorialMergeStep()
        {
            return _tutorialStepIndex == 3 || _tutorialStepIndex == 7 || _tutorialStepIndex == 11;
        }

        public void SetDailyChallengeBoard(DailyChallengePuzzleData puzzle)
        {
            _isDailyChallenge = true;
            boardImage.sprite = puzzle.BoardSize == DailyChallengeBoardSize.Small ? boardSpriteSmall : boardSpriteNormal;
            board.SetDailyChallengeMode(true);
            SetTopbarChildrenActive(false);
            normalLevelInfo.SetActive(false);
            dailyChallengeLevelInfo.SetActive(true);
            hardTextDc.SetActive(puzzle.Difficulty == DailyChallengeDifficulty.Hard);
            normalTextDc.SetActive(puzzle.Difficulty == DailyChallengeDifficulty.Normal);
            difficultyImageDc.sprite = puzzle.Difficulty == DailyChallengeDifficulty.Hard ? hardSpriteDc : normalSpriteDc;
            dealButton.interactable = false;
            dealButton.image.enabled = false;
            dealText.SetActive(false);
            dcIndicatorText.SetActive(true);
            shuffleBoosterButton.gameObject.SetActive(false);
            hammerBoosterButton.gameObject.SetActive(false);
            handBoosterButton.gameObject.SetActive(true);
            swapBoosterButton.gameObject.SetActive(true);
            autoPlayButton.gameObject.SetActive(true);
            stopAutoPlayButton.gameObject.SetActive(true);
            dailyChallengeButton.gameObject.SetActive(false);
            dcBackButton.gameObject.SetActive(true);
            dcHomeButton.gameObject.SetActive(true);
            progressiveOfferButton.gameObject.SetActive(false);
            tournamentButton.gameObject.SetActive(false);
            livesButton.gameObject.SetActive(false);
            SetBoard(puzzle.CreateBoardState());
        }

        public void SetNormalGameplayMode()
        {
            _isDailyChallenge = false;
            boardImage.sprite = boardSpriteNormal;
            board.SetDailyChallengeMode(false);
            SetTopbarChildrenActive(true);
            normalLevelInfo.SetActive(true);
            dailyChallengeLevelInfo.SetActive(false);
            dealButton.interactable = true;
            dealButton.image.enabled = true;
            dealText.SetActive(true);
            dcIndicatorText.SetActive(false);
            shuffleBoosterButton.gameObject.SetActive(true);
            hammerBoosterButton.gameObject.SetActive(true);
            handBoosterButton.gameObject.SetActive(true);
            swapBoosterButton.gameObject.SetActive(false);
            autoPlayButton.gameObject.SetActive(true);
            dailyChallengeButton.gameObject.SetActive(true);
            dcBackButton.gameObject.SetActive(false);
            dcHomeButton.gameObject.SetActive(false);
            livesButton.gameObject.SetActive(true);
        }

        private void SetTopbarChildrenActive(bool isActive)
        {
            topbar2.SetActive(true);

            for (var childIndex = 0; childIndex < topbar2.transform.childCount; childIndex++)
                topbar2.transform.GetChild(childIndex).gameObject.SetActive(isActive);
        }

        public void SetDailyChallengeAvailability(int currentLevel, int unlockLevel)
        {
            var isUnlocked = currentLevel >= unlockLevel;
            dailyChallengeButton.interactable = isUnlocked;
            dailyImage.sprite = isUnlocked ? dailyActiveSprite : dailyPassiveSprite;
            dailyIconImage.gameObject.SetActive(isUnlocked);
            dailyText.gameObject.SetActive(isUnlocked);
            dailyChallengeLockImage.SetActive(!isUnlocked);
            dcUnlockLevelText.gameObject.SetActive(!isUnlocked);
            dcUnlockLevelText.SetText("Level " + unlockLevel);
        }

        public void SetDailyChallengeProgress(
            string dateText,
            DailyChallengeFailCondition failCondition,
            int currentMoveCount,
            int moveLimit,
            int remainingSeconds)
        {
            this.dateText.SetText(dateText);
            var hasMoveLimit = failCondition == DailyChallengeFailCondition.MoveLimit;
            remainingMovesText.gameObject.SetActive(hasMoveLimit);
            remainingTimeObject.SetActive(!hasMoveLimit);

            if (hasMoveLimit)
            {
                remainingMovesText.SetText($"Moves {moveLimit - currentMoveCount}");
                return;
            }

            remainingTimeText.SetText(TimeSpan.FromSeconds(remainingSeconds).ToString(@"mm\:ss"));
        }

        public void SetRewardedCoinLevel(int level)
        {
            board.SetRewardedCoinLevel(level);
        }

        public void ClaimRewardedCoin()
        {
            board.ClaimRewardedCoin();
        }

        public void CancelRewardedCoinClaim()
        {
            board.CancelRewardedCoinClaim();
        }

        private void OnRewardedCoinClicked()
        {
            RewardedCoinClicked?.Invoke();
        }

        public void UnlockSlot(Slot slot)
        {
            board.UnlockSlot(slot);
        }

        public void RentSlot(Slot slot)
        {
            board.RentSlot(slot);
        }

        private void OnLockedSlotClicked(SlotState slotState, Slot slot)
        {
            LockedSlotClicked?.Invoke(slotState, slot);
        }

        public int GetHighestBoardTier()
        {
            return board.HighestTier;
        }

        public BoardState GetCurrentBoardState()
        {
            return board.GetCurrentBoardState();
        }

        public bool HasAvailableMoves()
        {
            return board.HasAvailableMoves();
        }

        public bool CanContinuePlaying()
        {
            return board.CanContinuePlaying();
        }

        public void UnlockSlotsForLevel(int level)
        {
            board.UnlockSlotsForLevel(level);
        }

        public void StartAutoPlay()
        {
            board.StartAutoPlay();
        }

        public void StopAutoPlay()
        {
            board.StopAutoPlay();
        }

        public void ShuffleBoard()
        {
            board.ShuffleBoard(fanImage.rectTransform, fanRotateImage.rectTransform, fanParticle);
        }

        public void ActivateHammerBooster()
        {
            board.ActivateHammerBooster();
        }

        public void ActivateHandBooster()
        {
            board.ActivateHandBooster();
        }

        public void ActivateSwapBooster()
        {
            board.ActivateSwapBooster();
        }

        public void CancelActiveBooster()
        {
            board.CancelActiveBooster();
        }

        public void SetUsesEasyDeal(bool usesEasyDeal)
        {
            board.SetUsesEasyDeal(usesEasyDeal);
        }

        public void SetLevel(int level, float progress)
        {
            levelText.SetText(level.ToString());

            if (!_hasXpFlightLevelUpdate)
            {
                _levelProgressFillTween?.Kill();
                _levelProgressFillTween = null;
                levelProgressFillImage.fillAmount = progress;
                progressText.SetText((int)(progress * 100f) + "%");
                return;
            }

            _pendingLevelProgress = progress;
            _hasPendingLevelProgress = true;
            TryAnimateLevelProgress();
        }

        public void CompleteLevelProgress()
        {
            _pendingLevelProgress = 1f;
            _hasPendingLevelProgress = true;
            _isCompletingLevel = true;
            TryAnimateLevelProgress();
        }

        public void SetLevelNumber(int level)
        {
            levelText.SetText(level.ToString());
        }

        private void OnXpFlightStarted()
        {
            if (_hasXpFlightLevelUpdate)
            {
                return;
            }

            _hasXpFlightLevelUpdate = true;
            _hasFirstXpIconReachedTarget = false;
        }

        private void OnFirstXpIconReachedTarget()
        {
            if (!_hasXpFlightLevelUpdate)
            {
                return;
            }

            _hasFirstXpIconReachedTarget = true;
            TryAnimateLevelProgress();
        }

        private void TryAnimateLevelProgress()
        {
            if (!_hasFirstXpIconReachedTarget || !_hasPendingLevelProgress)
            {
                return;
            }

            _hasXpFlightLevelUpdate = false;
            _hasFirstXpIconReachedTarget = false;
            _hasPendingLevelProgress = false;
            _levelProgressFillTween?.Kill();
            var targetProgress = _pendingLevelProgress;
            var completesLevel = _isCompletingLevel;
            _isCompletingLevel = false;
            _levelProgressFillTween = levelProgressFillImage
                .DOFillAmount(targetProgress, LevelProgressFillDuration)
                .SetEase(Ease.OutSine)
                .SetLink(gameObject)
                .OnUpdate(() => progressText.SetText("%" + (int)(levelProgressFillImage.fillAmount * 100f)))
                .OnComplete(() =>
                {
                    progressText.SetText("%" + (int)(targetProgress * 100f));
                    _levelProgressFillTween = null;

                    if (completesLevel)
                    {
                        LevelProgressFillCompleted?.Invoke();
                    }
                });
        }

        public void SetBoosterStates(int currentLevel, int shuffleUnlockLevel, int shuffleAmount, int hammerUnlockLevel,
            int hammerAmount, int handUnlockLevel, int handAmount, int swapAmount)
        {
            shuffleBoosterButton.Refresh(shuffleUnlockLevel, currentLevel, shuffleAmount);
            hammerBoosterButton.Refresh(hammerUnlockLevel, currentLevel, hammerAmount);
            handBoosterButton.Refresh(handUnlockLevel, currentLevel, handAmount);
            swapBoosterButton.Refresh(0, currentLevel, swapAmount);
        }

        public void PlayBoosterUnlockAnimation(BoosterType boosterType)
        {
            var boosterButton = boosterType switch
            {
                BoosterType.Shuffle => shuffleBoosterButton,
                BoosterType.Hammer => hammerBoosterButton,
                BoosterType.Hand => handBoosterButton,
                _ => throw new ArgumentOutOfRangeException(nameof(boosterType), boosterType, null)
            };
            boosterButton.PlayUnlockAnimation();
        }

        private void OnNextBoardButtonClicked()
        {
            NextBoardButtonClicked?.Invoke();
        }

        private void OnPreviousBoardButtonClicked()
        {
            PreviousBoardButtonClicked?.Invoke();
        }

        private void SyncDealTextPosition()
        {
            const float pressedOffset = 6f;
            var isPressed = dealButton.image.overrideSprite == dealButton.spriteState.pressedSprite;
            _dealTextRect.anchoredPosition = isPressed
                ? _dealTextRestPosition + Vector2.down * pressedOffset
                : _dealTextRestPosition;
        }

        protected override void OnDestroy()
        {
            dealButton.image.UnregisterDirtyVerticesCallback(SyncDealTextPosition);
            base.OnDestroy();
        }

        private void OnDealButtonClicked()
        {
            board.Deal();
            if (_isTutorialActive && _tutorialStepIndex == TutorialSlotSequence.Length)
            {
                CompleteTutorial();
            }
        }

        private void CompleteTutorial()
        {
            RestoreTutorialTarget();
            _isTutorialActive = false;
            tutorialMaskImage.SetActive(false);
            handImage.DOKill();
            _tutorialHandImage.DOKill();
            handImage.gameObject.SetActive(false);
            handImage.SetParent(_tutorialHandParent, true);
            handImage.SetSiblingIndex(_tutorialHandSiblingIndex);
            tutorialInfoText.gameObject.SetActive(false);
            boardGridLayoutGroup.enabled = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(boardGridLayoutGroup.GetComponent<RectTransform>());
            RefreshBoardLayout();
            TutorialCompleted?.Invoke();
        }

        private void OnDebugEasyDealButtonClicked()
        {
            board.DealEasy();
        }

        private void OnDebugBasicDealButtonClicked()
        {
            board.DealBasic();
        }

        private void OnDebugHardDealButtonClicked()
        {
            board.DealHard();
        }

        private void OnDebugAutoMergeDealButtonClicked()
        {
            board.DealAutoMerge();
        }

        private void OnDebugSmartDealButtonClicked()
        {
            board.DealSmart();
        }

        private void OnAutoPlayButtonClicked()
        {
            AutoPlayButtonClicked?.Invoke();
        }

        private void OnStopAutoPlayButtonClicked()
        {
            StopAutoPlayButtonClicked?.Invoke();
        }

        private void OnBoosterButtonClicked(BoosterType boosterType)
        {
            BoosterButtonClicked?.Invoke(boosterType);
        }

        private void OnBoosterApplied(BoosterType boosterType)
        {
            BoosterApplied?.Invoke(boosterType);
        }

        private void OnCoinsCreated(IReadOnlyList<int> tiers)
        {
            CoinsCreated?.Invoke(tiers);
        }

        private void OnHighestTierCoinsDestroyed(int tier, int count)
        {
            HighestTierCoinsDestroyed?.Invoke(tier, count);
        }

        private void OnBoardStateChanged(BoardState boardState)
        {
            BoardStateChanged?.Invoke(boardState);
        }

        private void OnDealExecuted(DealStrategyType dealStrategyType)
        {
            _soundService.PlaySound(ClipName.DealButton);
            debugDealtTypeText.SetText(dealStrategyType.ToString());
        }

        private void OnCoinStackSelectionChanged(bool isSelected)
        {
            dealButton.interactable = !isSelected && !_isDailyChallenge;
        }

        private void OnDailyChallengeMoveCompleted(bool solved)
        {
            DailyChallengeMoveCompleted?.Invoke(solved);
        }

        private void PlayHammerAnimation(Slot targetSlot)
        {
            hammerIconImage.transform.DOKill();
            hammerIconImage.transform.position = targetSlot.transform.position + Vector3.right * 10f;
            hammerIconImage.transform.localScale = Vector3.zero;
            hammerIconImage.transform.localRotation = Quaternion.identity;

            var sequence = DOTween.Sequence();
            sequence.Append(hammerIconImage.transform.DOScale(Vector3.one, 0.5f));
            sequence.Join(hammerIconImage.transform.DOLocalRotate(new Vector3(0f, 0f, -35f), 0.5f));
            sequence.Append(hammerIconImage.transform.DOLocalRotate(new Vector3(0f, 0f, 50f), 0.2f));
            sequence.AppendCallback(() =>
            {
                hammerHitParticle.transform.position = targetSlot.transform.position;
                hammerHitParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                hammerHitParticle.Play(true);
                _hapticService.HapticLow();
                _soundService.PlaySound(ClipName.Hammer);
                board.DestroySlotCoinsWithHammer(targetSlot);
            });
            sequence.Append(hammerIconImage.transform.DOLocalRotate(new Vector3(0f, 0f, -35f), 0.3f));
            sequence.Append(hammerIconImage.transform.DOScale(Vector3.zero, 0.2f));
            sequence.OnComplete(() =>
            {
                hammerIconImage.transform.localRotation = Quaternion.identity;
                board.CompleteHammerAnimation();
            });
        }

        public void PlayConfetti()
        {
            levelCompleteConfettiParticle.Play();
        }

        public void SetDcDifficultyAnimation(DailyChallengeDifficulty difficulty, bool isTimer, int timerValue)
        {
            dailyChallengeAnimationManager.SetSpineAnimation(difficulty, isTimer, timerValue);
        }

        public void DisableDcAnimations()
        {
            dailyChallengeAnimationManager.DisableAll();
        }
    }
}