using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class ResultController : MonoBehaviour
{
    private const string MainSceneName = "Main";
    private const string TitleSceneName = "Title";
    private const string StageSelectSceneName = "StageSelect";
    private const string StageDatabaseResourcePath = "StageDatabase";
    private const string StageFormat = "おしごと {0}";
    private const string EndlessLabel = "ENDLESS";
    private const string DailyLabel = "デイリー";
    private const string ScoreFormat = "{0:N0}";
    private const string GameClearLabel = "クリア!";
    private const string GameOverLabel = "ゲームオーバー...";
    private const string EndlessGameOverMessage = "ONE MISS GAME OVER";
    private const float ScoreCountDuration = 0.65f;
    private const float StarRevealInterval = 0.18f;
    private const float ResultPresentationMinimumDuration = 1.6f;
    private const float ResultInterstitialDelay = 1f;
    private const float ResultStarSize = 100f;
    private const float ResultStarRowHeight = 112f;
    private const float ScoreCardHeightWithStars = 440f;
    private const float ScoreCardHeightWithoutStars = 250f;
    private const float BreakdownCardHeight = 500f;
    private const float BreakdownRowHeight = 82f;
    private const float MissRowHeight = 94f;
    private const float MissLabelFontSize = 38f;
    private const float MissCountFontSize = 46f;
    private const string GeneratedButtonLabelName = "GeneratedLabel";

    private static readonly Color SuccessColor = new(1f, 0.968f, 0.918f, 1f);
    private static readonly Color FailureColor = new(1f, 0.867f, 0.843f, 1f);
    private static readonly Color NeutralButtonColor = new(1f, 0.992f, 0.965f, 1f);
    private static readonly Color PrimaryButtonColor = new(1f, 0.796f, 0.224f, 1f);
    private static readonly Color NeutralTextColor = new(0.137f, 0.184f, 0.275f, 1f);
    private static readonly Color PanelTextColor = new(0.169f, 0.145f, 0.188f, 1f);
    private static readonly Color MutedTextColor = new(0.169f, 0.145f, 0.188f, 0.5f);
    private static readonly Color DisabledButtonColor = new(1f, 1f, 1f, 0.78f);
    private static readonly Color DisabledTextColor = new(0.56f, 0.61f, 0.69f, 1f);
    private static readonly Color ClearTintColor = new(0.70f, 0.90f, 0.78f, 0.22f);
    private static readonly Color GameOverTintColor = new(0.98f, 0.74f, 0.74f, 0.22f);
    private static readonly Color RowBackgroundColor = new(1f, 1f, 1f, 0f);
    private static readonly Color MissTextColor = new(1f, 0.867f, 0.843f, 1f);
    private static readonly Color ClearMissRowColor = new(1f, 0.55f, 0.50f, 0.16f);
    private static readonly Color GameOverMissRowColor = new(1f, 0.45f, 0.45f, 0.24f);
    private static readonly Color StarBaseColor = new(0.933f, 0.949f, 0.98f, 1f);
    private static readonly Color StarFilledBackground = new(1f, 0.949f, 0.8f, 1f);
    private static Sprite s_RuntimeButtonSprite;
    private static Texture2D s_RuntimeButtonTexture;

    private static readonly string[] ScorePanelTextPaths =
    {
        "SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/TotalScoreValue",
        "SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/BestScoreRow/BestScoreValue"
    };

    private static readonly string[] DetailPanelTextPaths =
    {
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_LightTruck/Value",
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_CompactCar/Value",
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_SportsCar/Value",
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_LightTruck/Label",
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_CompactCar/Label",
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_SportsCar/Label"
    };

    private static readonly string[] MutedPanelTextPaths =
    {
        "SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/HeaderRow/ScoreLabel",
        "SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/BestScoreRow/BestScoreLabel",
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/DetailsTitle"
    };

    private static readonly string[] StatRowPaths =
    {
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_LightTruck",
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_CompactCar",
        "SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_SportsCar"
    };

    private enum ResultButtonAction
    {
        None,
        Retry,
        Title,
        StageSelect,
        NextStage
    }

    private readonly struct BestUpdateInfo
    {
        public BestUpdateInfo(int bestScore, bool isNewBest)
        {
            BestScore = bestScore;
            IsNewBest = isNewBest;
        }

        public int BestScore { get; }
        public bool IsNewBest { get; }
    }

    private readonly struct NextStageNavigation
    {
        public NextStageNavigation(StageDefinition stageDefinition, bool loadsMainScene)
        {
            StageDefinition = stageDefinition;
            LoadsMainScene = loadsMainScene;
        }

        public StageDefinition StageDefinition { get; }
        public bool LoadsMainScene { get; }
        public bool HasDestination => StageDefinition != null;
    }

    [SerializeField, FormerlySerializedAs("scoreText")]
    private TMP_Text _scoreText;

    [SerializeField, FormerlySerializedAs("bestScoreText")]
    private TMP_Text _bestScoreText;

    [SerializeField, FormerlySerializedAs("stageText")]
    private TMP_Text _stageText;

    [SerializeField, FormerlySerializedAs("resultText")]
    private TMP_Text _resultText;

    [SerializeField]
    private TMP_Text _subMessageText;

    [SerializeField, FormerlySerializedAs("countAText")]
    private TMP_Text _countAText;

    [SerializeField, FormerlySerializedAs("countBText")]
    private TMP_Text _countBText;

    [SerializeField, FormerlySerializedAs("countCText")]
    private TMP_Text _countCText;

    [SerializeField]
    private TMP_Text _missLabelText;

    [SerializeField, FormerlySerializedAs("missCountText")]
    private TMP_Text _missCountText;

    [SerializeField]
    private CarVisualDatabase _visualDatabase;

    [SerializeField, FormerlySerializedAs("clearPanel")]
    private GameObject _clearPanel;

    [SerializeField, FormerlySerializedAs("gameOverPanel")]
    private GameObject _gameOverPanel;

    [SerializeField, FormerlySerializedAs("playerAnimationController")]
    private PlayerAnimationController _playerAnimationController;

    [SerializeField]
    private Image[] _starImages;

    [SerializeField]
    private Image[] _starGlowImages;

    [SerializeField]
    private TMP_Text[] _starLabels;

    [SerializeField]
    private GameObject _newBestBadge;

    [SerializeField]
    private Button _primaryActionButton;

    [SerializeField]
    private Button _secondaryLeftButton;

    [SerializeField]
    private Button _secondaryRightButton;

    [SerializeField]
    private TMP_Text _primaryActionLabel;

    [SerializeField]
    private TMP_Text _secondaryLeftLabel;

    [SerializeField]
    private TMP_Text _secondaryRightLabel;

    [SerializeField]
    private Image _primaryActionIcon;

    [SerializeField]
    private Image _secondaryLeftActionIcon;

    [SerializeField]
    private Image _secondaryRightActionIcon;

    [SerializeField]
    private Image _stateTintImage;

    [SerializeField]
    private Image _stageBadgeBackground;

    [SerializeField]
    private Image _headerAccentImage;

    [SerializeField]
    private Image _scoreAccentImage;

    [SerializeField]
    private Image _detailAccentImage;

    [SerializeField]
    private Image _missRowBackground;

    [SerializeField]
    private Image _lightTruckIcon;

    [SerializeField]
    private Image _compactCarIcon;

    [SerializeField]
    private Image _sportsCarIcon;

    [SerializeField]
    private Image[] _missOrbImages;

    [SerializeField]
    private Sprite _filledMissOrbSprite;

    [SerializeField]
    private Sprite _emptyMissOrbSprite;

    [SerializeField]
    private GameObject _starRowRoot;

    [SerializeField]
    private Sprite _filledStarSprite;

    [SerializeField]
    private Sprite _emptyStarSprite;

    [SerializeField]
    private Sprite _retryButtonSprite;

    [SerializeField]
    private Sprite _titleButtonSprite;

    [SerializeField]
    private Sprite _nextStageButtonSprite;

    [SerializeField]
    private Sprite _stageSelectButtonSprite;

    [SerializeField]
    private Sprite _buttonBackgroundSprite;

    [SerializeField]
    private Sprite _retryIconSprite;

    [SerializeField]
    private Sprite _stageSelectIconSprite;

    private StageDatabase _stageDatabase;
    private Coroutine _resultPresentationCoroutine;
    private Coroutine _scoreCountCoroutine;
    private Coroutine _starRevealCoroutine;
    private GameMode _resultGameMode = GameMode.Stage;
    private int _resultStageNumber = 1;
    private bool _areResultActionsUnlocked;
    private bool _isNavigating;
    private UnityEngine.UI.HorizontalLayoutGroup _secondaryActionLayout;
    private float _preferredActionWidth;

    private void Awake()
    {
        _stageDatabase = Resources.Load<StageDatabase>(StageDatabaseResourcePath);
        _visualDatabase ??= CarVisualDatabase.LoadDefault();
        BindDynamicReferences();
        ApplyStarSizing();
        ApplyBreakdownSizing();
        ApplyCarIcons();
    }

    private void Start()
    {
        ApplyResult();
    }

    private void LateUpdate()
    {
        RefreshActionDockLayout();
    }

    public void RefreshActionDockLayout()
    {
        if (_primaryActionButton == null || _secondaryLeftButton == null || _secondaryRightButton == null)
        {
            return;
        }

        if (_secondaryActionLayout == null)
        {
            _secondaryActionLayout = FindComponent<UnityEngine.UI.HorizontalLayoutGroup>("SafeAreaRoot/ActionDock/SecondaryRow");
            if (_secondaryActionLayout == null)
            {
                return;
            }

            _preferredActionWidth = ((RectTransform)_secondaryActionLayout.transform).rect.width;
        }

        RectTransform secondaryRow = (RectTransform)_secondaryActionLayout.transform;
        RectTransform actionDock = (RectTransform)secondaryRow.parent;
        float width = Mathf.Min(_preferredActionWidth, actionDock.rect.width);
        if (Mathf.Approximately(secondaryRow.rect.width, width))
        {
            return;
        }

        float secondaryWidth = Mathf.Max(0f, (width - _secondaryActionLayout.padding.horizontal - _secondaryActionLayout.spacing) / 2f);
        ((RectTransform)_primaryActionButton.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        secondaryRow.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        ((RectTransform)_secondaryLeftButton.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, secondaryWidth);
        ((RectTransform)_secondaryRightButton.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, secondaryWidth);
    }

    private void OnDestroy()
    {
        StopRunningCoroutines();
        ClearButtonListeners(_primaryActionButton);
        ClearButtonListeners(_secondaryLeftButton);
        ClearButtonListeners(_secondaryRightButton);
    }

    public void OnRetryPressed()
    {
        LocalTelemetryService.RecordRetry(SessionState.LastResult);
        Navigate(() =>
        {
            SelectPlayableStage(_resultGameMode, _resultStageNumber);
            SceneManager.LoadScene(MainSceneName);
        });
    }

    public void OnTitlePressed()
    {
        Navigate(() => SceneManager.LoadScene(TitleSceneName));
    }

    public void OnStageSelectPressed()
    {
        NavigateToStageSelect(_resultGameMode, _resultStageNumber);
    }

    public void OnNextStagePressed()
    {
        NextStageNavigation navigation = GetNextStageNavigation(_resultStageNumber);
        if (!navigation.HasDestination)
        {
            NavigateToStageSelect(_resultGameMode, _resultStageNumber);
            return;
        }

        int nextStageNumber = StageNumberUtility.Normalize(navigation.StageDefinition.StageNumber);
        if (!navigation.LoadsMainScene)
        {
            NavigateToStageSelect(GameMode.Stage, nextStageNumber);
            return;
        }

        Navigate(() =>
        {
            SelectPlayableStage(GameMode.Stage, nextStageNumber);
            SceneManager.LoadScene(MainSceneName);
        });
    }

    private void BindDynamicReferences()
    {
        _scoreText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/TotalScoreValue");
        _bestScoreText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/BestScoreRow/BestScoreValue");
        _stageText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/HeroCard/Card/Body/StageBadge/StageText");
        _resultText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/HeroCard/Card/Body/ResultTitle");
        _subMessageText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/HeroCard/Card/Body/SubMessage");
        _countAText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_LightTruck/Value");
        _countBText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_CompactCar/Value");
        _countCText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_SportsCar/Value");
        _lightTruckIcon ??= FindComponent<Image>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_LightTruck/Icon");
        _compactCarIcon ??= FindComponent<Image>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_CompactCar/Icon");
        _sportsCarIcon ??= FindComponent<Image>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_SportsCar/Icon");
        _missLabelText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_Misses/Label");
        _missCountText ??= FindComponent<TMP_Text>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_Misses/Value");
        _newBestBadge ??= FindChild("SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/NewBestBadge")?.gameObject;
        _primaryActionButton ??= FindComponent<Button>("SafeAreaRoot/ActionDock/RetryButton") ?? FindComponent<Button>("SafeAreaRoot/ActionDock/PrimaryButton");
        _secondaryLeftButton ??= FindComponent<Button>("SafeAreaRoot/ActionDock/TitleButton") ?? FindComponent<Button>("SafeAreaRoot/ActionDock/SecondaryRow/RetryButton");
        _secondaryRightButton ??= FindComponent<Button>("SafeAreaRoot/ActionDock/StageSelectButton") ?? FindComponent<Button>("SafeAreaRoot/ActionDock/SecondaryRow/StageSelectButton");
        _primaryActionLabel ??= FindComponent<TMP_Text>("SafeAreaRoot/ActionDock/RetryButton/Content/Label") ?? FindComponent<TMP_Text>("SafeAreaRoot/ActionDock/PrimaryButton/Content/Label");
        _secondaryLeftLabel ??= FindComponent<TMP_Text>("SafeAreaRoot/ActionDock/TitleButton/Content/Label") ?? FindComponent<TMP_Text>("SafeAreaRoot/ActionDock/SecondaryRow/RetryButton/Content/Label");
        _secondaryRightLabel ??= FindComponent<TMP_Text>("SafeAreaRoot/ActionDock/StageSelectButton/Content/Label") ?? FindComponent<TMP_Text>("SafeAreaRoot/ActionDock/SecondaryRow/StageSelectButton/Content/Label");
        _primaryActionIcon ??= FindComponent<Image>("SafeAreaRoot/ActionDock/RetryButton/Content/Icon") ?? FindComponent<Image>("SafeAreaRoot/ActionDock/PrimaryButton/Content/Icon");
        _secondaryLeftActionIcon ??= FindComponent<Image>("SafeAreaRoot/ActionDock/TitleButton/Content/Icon") ?? FindComponent<Image>("SafeAreaRoot/ActionDock/SecondaryRow/RetryButton/Content/Icon");
        _secondaryRightActionIcon ??= FindComponent<Image>("SafeAreaRoot/ActionDock/StageSelectButton/Content/Icon") ?? FindComponent<Image>("SafeAreaRoot/ActionDock/SecondaryRow/StageSelectButton/Content/Icon");
        _stateTintImage ??= FindComponent<Image>("Background/StateTint");
        _stageBadgeBackground ??= FindComponent<Image>("SafeAreaRoot/ContentRoot/HeroCard/Card/Body/StageBadge/BadgeBackground");
        _headerAccentImage ??= FindComponent<Image>("SafeAreaRoot/ContentRoot/HeroCard/Card/AccentBar");
        _scoreAccentImage ??= FindComponent<Image>("SafeAreaRoot/ContentRoot/ScoreCard/Card/AccentBar");
        _detailAccentImage ??= FindComponent<Image>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/AccentBar");
        _missRowBackground ??= FindComponent<Image>("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_Misses");
        _starRowRoot ??= FindChild("SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/StarRow")?.gameObject;
        _clearPanel ??= FindChild("Background/FX_Back/ClearPanel")?.gameObject;
        _gameOverPanel ??= FindChild("Background/FX_Back/GameOverPanel")?.gameObject;

        if (_starImages == null || _starImages.Length == 0 || _starLabels == null || _starLabels.Length == 0)
        {
            Transform starRow = FindChild("SafeAreaRoot/ContentRoot/ScoreCard/Card/Body/StarRow");
            if (starRow != null)
            {
                _starImages = new Image[Mathf.Min(starRow.childCount, StarRatingUtility.MaxStars)];
                _starGlowImages = new Image[_starImages.Length];
                _starLabels = new TMP_Text[_starImages.Length];
                for (int i = 0; i < _starImages.Length; i += 1)
                {
                    Transform star = starRow.GetChild(i);
                    _starImages[i] = star.GetComponent<Image>();
                    _starGlowImages[i] = star.Find("Glow")?.GetComponent<Image>();
                    _starLabels[i] = star.GetComponentInChildren<TMP_Text>(true);
                }
            }
        }
    }

    private T FindComponent<T>(string path) where T : Component
    {
        Transform target = FindChild(path);
        return target != null ? target.GetComponent<T>() : null;
    }

    private Transform FindChild(string path)
    {
        return transform.Find(path);
    }

    private void ApplyCarIcons()
    {
        GameResultData result = SessionState.LastResult;
        _visualDatabase = result != null ? CarVisualDatabase.LoadForStage(result.StageNumber, result.Mode) : CarVisualDatabase.LoadSelected();
        ApplyCarIcon(_lightTruckIcon, CarType.LightTruck);
        ApplyCarIcon(_compactCarIcon, CarType.CompactCar);
        ApplyCarIcon(_sportsCarIcon, CarType.SportsCar);
        foreach (CarType type in new[] { CarType.LightTruck, CarType.CompactCar, CarType.SportsCar })
        {
            SetText(FindComponent<TMP_Text>($"SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_{type}/Label"), _visualDatabase.GetDisplayName(type));
        }
    }

    private void ApplyCarIcon(Image targetImage, CarType carType)
    {
        if (targetImage == null)
        {
            return;
        }

        _visualDatabase ??= CarVisualDatabase.LoadDefault();
        Sprite sprite = _visualDatabase != null ? _visualDatabase.GetIconSprite(carType) : null;
        if (sprite == null)
        {
            targetImage.sprite = null;
            targetImage.enabled = false;
            return;
        }

        targetImage.sprite = sprite;
        targetImage.enabled = true;
        targetImage.color = Color.white;
        targetImage.preserveAspect = true;
    }

    private void ApplyResult()
    {
        GameResultData result = SessionState.LastResult ?? GameResultData.Empty(SessionState.SelectedGameMode, SessionState.SelectedStageNumber);
        int stageNumber = StageNumberUtility.Normalize(result.StageNumber);
        _resultGameMode = result.Mode;
        _resultStageNumber = stageNumber;
        StageDefinition stageDefinition = _stageDatabase != null
            ? (result.IsEndless
                ? _stageDatabase.GetEndlessStageDefinition(stageNumber)
                : result.IsDaily
                    ? DailyChallengeService.Create(result.DailyDateKey, result.DailyTier, stageNumber)
                    : _stageDatabase.GetStageDefinition(stageNumber))
            : null;
        int starRating = result.IsDaily || result.IsEndless ? 0 : StarRatingUtility.CalculateForResult(result, stageDefinition);
        BestUpdateInfo bestUpdate = UpdateBestResults(result, stageDefinition, starRating);

        ApplyCarIcons();
        SetText(_stageText, result.IsEndless ? EndlessLabel : result.IsDaily ? DailyLabel : string.Format(StageFormat, stageNumber));
        SetText(_scoreText, string.Format(ScoreFormat, 0));
        SetText(_bestScoreText, string.Format(ScoreFormat, bestUpdate.BestScore));
        SetText(_countAText, string.Format(ScoreFormat, result.LightTruckCount));
        SetText(_countBText, string.Format(ScoreFormat, result.CompactCarCount));
        SetText(_countCText, string.Format(ScoreFormat, result.SportsCarCount));
        SetText(_missLabelText, "ミス");
        SetText(_missCountText, FormatMissCount(result, stageDefinition));
        UpdateMissOrbs(result.MissCount, stageDefinition != null ? stageDefinition.MissLimit : 3);
        SetText(_resultText, result.IsClear ? GameClearLabel : GameOverLabel);
        SetText(_subMessageText, GetSubMessage(result, stageDefinition));

        if (_newBestBadge != null)
        {
            _newBestBadge.SetActive(bestUpdate.IsNewBest);
        }

        ApplyVisualState(result.IsClear, !result.IsEndless && !result.IsDaily);
        ConfigureButtons(result);
        ResetStarDisplay();
        StartAnimations(result.Score, starRating, result.IsClear);

        if (_playerAnimationController != null)
        {
            if (result.IsClear)
            {
                _playerAnimationController.PlayWin();
            }
            else
            {
                _playerAnimationController.PlayCry();
            }
        }
    }

    private void ApplyVisualState(bool isClear, bool showStars)
    {
        Color stateColor = isClear ? SuccessColor : FailureColor;
        Color missLabelColor = MissTextColor;
        Color missValueColor = MissTextColor;

        ApplyPanelPalette();
        SetAccentBarsVisible(false);
        SetPanelActive(_clearPanel, isClear);
        SetPanelActive(_gameOverPanel, !isClear);
        SetImageColor(_stateTintImage, isClear ? ClearTintColor : GameOverTintColor);
        SetImageColor(_missRowBackground, isClear ? ClearMissRowColor : GameOverMissRowColor);
        SetPanelActive(_starRowRoot, showStars);
        SetPreferredHeight(
            FindChild("SafeAreaRoot/ContentRoot/ScoreCard"),
            showStars ? ScoreCardHeightWithStars : ScoreCardHeightWithoutStars);

        if (_stageBadgeBackground != null)
        {
            _stageBadgeBackground.color = isClear
                ? new Color(0.36f, 0.20f, 0.10f, 1f)
                : new Color(0.28f, 0.16f, 0.11f, 1f);
        }

        if (_stageText != null)
        {
            _stageText.color = new Color(1f, 0.925f, 0.788f, 1f);
        }

        if (_resultText != null)
        {
            _resultText.color = stateColor;
        }

        if (_subMessageText != null)
        {
            _subMessageText.color = isClear
                ? new Color(1f, 0.925f, 0.788f, 0.72f)
                : new Color(1f, 0.72f, 0.72f, 0.76f);
        }

        if (_missLabelText != null)
        {
            _missLabelText.color = missLabelColor;
        }

        if (_missCountText != null)
        {
            _missCountText.color = missValueColor;
        }
    }

    private void SetAccentBarsVisible(bool isVisible)
    {
        SetImageObjectActive(_headerAccentImage, isVisible);
        SetImageObjectActive(_scoreAccentImage, isVisible);
        SetImageObjectActive(_detailAccentImage, isVisible);
    }

    private void ApplyPanelPalette()
    {
        if (_stageText != null)
        {
            _stageText.color = NeutralTextColor;
        }

        foreach (string path in ScorePanelTextPaths)
        {
            SetTextColor(path, PanelTextColor);
        }

        foreach (string path in DetailPanelTextPaths)
        {
            SetTextColor(path, new Color(1f, 0.968f, 0.918f, 1f));
        }

        foreach (string path in MutedPanelTextPaths)
        {
            SetTextColor(path, MutedTextColor);
        }

        foreach (string path in StatRowPaths)
        {
            SetImageColor(FindComponent<Image>(path), RowBackgroundColor);
        }
    }

    private void ApplyStarSizing()
    {
        if (_starRowRoot != null)
        {
            LayoutElement rowLayout = _starRowRoot.GetComponent<LayoutElement>();
            if (rowLayout != null)
            {
                rowLayout.preferredHeight = ResultStarRowHeight;
            }

            RectTransform rowRect = _starRowRoot.GetComponent<RectTransform>();
            if (rowRect != null)
            {
                rowRect.sizeDelta = new Vector2(rowRect.sizeDelta.x, ResultStarRowHeight);
            }
        }

        if (_starImages == null)
        {
            return;
        }

        foreach (Image starImage in _starImages)
        {
            if (starImage == null)
            {
                continue;
            }

            RectTransform starRect = starImage.rectTransform;
            starRect.sizeDelta = new Vector2(ResultStarSize, ResultStarSize);

            LayoutElement starLayout = starImage.GetComponent<LayoutElement>();
            if (starLayout != null)
            {
                starLayout.preferredWidth = ResultStarSize;
                starLayout.preferredHeight = ResultStarSize;
            }
        }
    }

    private void ApplyBreakdownSizing()
    {
        Transform breakdownCard = FindChild("SafeAreaRoot/ContentRoot/BreakdownCard");
        SetPreferredHeight(breakdownCard, BreakdownCardHeight + 10f);

        foreach (string path in StatRowPaths)
        {
            SetPreferredHeight(FindChild(path), BreakdownRowHeight);
        }

        Transform missRow = FindChild("SafeAreaRoot/ContentRoot/BreakdownCard/Card/Body/StatList/Row_Misses");
        SetPreferredHeight(missRow, MissRowHeight);

        if (_missLabelText != null)
        {
            _missLabelText.fontSize = MissLabelFontSize;
            _missLabelText.fontStyle = FontStyles.Normal;
        }

        if (_missCountText != null)
        {
            _missCountText.fontSize = MissCountFontSize;
            _missCountText.fontStyle = FontStyles.Normal;
        }

        if (missRow != null)
        {
            LayoutRebuilder.MarkLayoutForRebuild(missRow as RectTransform);
        }

        if (breakdownCard?.parent is RectTransform contentRoot)
        {
            LayoutRebuilder.MarkLayoutForRebuild(contentRoot);
        }
    }

    private static void SetPreferredHeight(Transform target, float preferredHeight)
    {
        LayoutElement layoutElement = target != null ? target.GetComponent<LayoutElement>() : null;
        if (layoutElement != null)
        {
            layoutElement.preferredHeight = preferredHeight;
        }
    }

    private void ConfigureButtons(GameResultData result)
    {
        if (result != null && result.IsClear && !result.IsEndless && !result.IsDaily)
        {
            NextStageNavigation navigation = GetNextStageNavigation(_resultStageNumber);
            if (navigation.HasDestination)
            {
                ConfigureButton(_primaryActionButton, _primaryActionLabel, _primaryActionIcon, "つぎのステージへ\nNEXT STAGE", ResultButtonAction.NextStage, true, NeutralTextColor);
                ConfigureButton(_secondaryLeftButton, _secondaryLeftLabel, _secondaryLeftActionIcon, "もういちど", ResultButtonAction.Retry, true, NeutralTextColor);
                ConfigureButton(_secondaryRightButton, _secondaryRightLabel, _secondaryRightActionIcon, "ステージ選択", ResultButtonAction.StageSelect, true, NeutralTextColor);
                return;
            }

            ConfigureButton(_primaryActionButton, _primaryActionLabel, _primaryActionIcon, "ステージ選択", ResultButtonAction.StageSelect, true, NeutralTextColor);
            ConfigureButton(_secondaryLeftButton, _secondaryLeftLabel, _secondaryLeftActionIcon, "もういちど", ResultButtonAction.Retry, true, NeutralTextColor);
            ConfigureButton(_secondaryRightButton, _secondaryRightLabel, _secondaryRightActionIcon, "タイトル", ResultButtonAction.Title, true, NeutralTextColor);
            return;
        }

        ConfigureButton(_primaryActionButton, _primaryActionLabel, _primaryActionIcon, "もういちど\nRETRY", ResultButtonAction.Retry, true, NeutralTextColor);
        ConfigureButton(_secondaryLeftButton, _secondaryLeftLabel, _secondaryLeftActionIcon, "タイトル", ResultButtonAction.Title, true, NeutralTextColor);
        ConfigureButton(_secondaryRightButton, _secondaryRightLabel, _secondaryRightActionIcon, "ステージ選択", ResultButtonAction.StageSelect, true, NeutralTextColor);
    }

    private void ConfigureButton(Button button, TMP_Text label, Image icon, string text, ResultButtonAction action, bool interactable, Color textColor)
    {
        if (button == null)
        {
            return;
        }

        button.gameObject.SetActive(true);
        Image buttonImage = button.targetGraphic as Image ?? button.GetComponent<Image>();
        Color resolvedBackground = button == _primaryActionButton ? PrimaryButtonColor : NeutralButtonColor;
        Color resolvedText = interactable ? textColor : DisabledTextColor;
        Sprite resolvedSprite = ResolveButtonSprite(action);
        bool usesCompositeSprite = resolvedSprite != null;
        Sprite visualSprite = usesCompositeSprite
            ? resolvedSprite
            : _buttonBackgroundSprite != null ? _buttonBackgroundSprite : GetRuntimeButtonSprite();

        ApplyButtonLabel(button, label, !usesCompositeSprite, text, resolvedText);

        ApplyButtonIcon(icon, action, interactable, usesCompositeSprite);

        if (buttonImage != null)
        {
            buttonImage.sprite = visualSprite;
            buttonImage.type = usesCompositeSprite ? Image.Type.Simple : Image.Type.Sliced;
            buttonImage.preserveAspect = usesCompositeSprite;
            buttonImage.color = usesCompositeSprite
                ? new Color(1f, 1f, 1f, interactable ? 1f : 0.5f)
                : resolvedBackground;
        }

        button.interactable = interactable;
        ClearButtonListeners(button);
        if (interactable)
        {
            button.onClick.AddListener(() => ExecuteAction(action));
        }

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.selectedColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.96f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.92f);
        colors.disabledColor = DisabledButtonColor;
        colors.colorMultiplier = 1f;
        button.colors = colors;
    }

    private Sprite ResolveButtonSprite(ResultButtonAction action)
    {
        return action switch
        {
            ResultButtonAction.Retry => _retryButtonSprite,
            ResultButtonAction.Title => _titleButtonSprite,
            ResultButtonAction.StageSelect => _stageSelectButtonSprite,
            ResultButtonAction.NextStage => _nextStageButtonSprite,
            _ => null
        };
    }

    private Sprite ResolveButtonIconSprite(ResultButtonAction action)
    {
        return action switch
        {
            ResultButtonAction.Retry => _retryIconSprite,
            ResultButtonAction.StageSelect => _stageSelectIconSprite,
            _ => null
        };
    }

    private void ApplyButtonIcon(Image icon, ResultButtonAction action, bool interactable, bool hideForCompositeSprite)
    {
        if (icon == null)
        {
            return;
        }

        if (hideForCompositeSprite)
        {
            icon.enabled = false;
            icon.gameObject.SetActive(false);
            return;
        }

        icon.gameObject.SetActive(true);
        Sprite iconSprite = ResolveButtonIconSprite(action);
        if (iconSprite == null)
        {
            icon.sprite = null;
            icon.enabled = false;
            icon.gameObject.SetActive(false);
            return;
        }

        icon.sprite = iconSprite;
        icon.enabled = true;
        icon.color = new Color(1f, 1f, 1f, interactable ? 1f : 0.5f);
        icon.preserveAspect = true;
    }

    private static void ApplyButtonLabel(Button button, TMP_Text serializedLabel, bool isVisible, string text, Color color)
    {
        SetButtonLabel(serializedLabel, false, text, color);

        TMP_Text generatedLabel = FindGeneratedButtonLabel(button);
        if (!isVisible)
        {
            SetButtonLabel(generatedLabel, false, text, color);
            return;
        }

        TMP_Text targetLabel = serializedLabel != null ? serializedLabel : generatedLabel ?? CreateGeneratedButtonLabel(button);
        if (serializedLabel != null)
        {
            SetButtonLabel(generatedLabel, false, text, color);
        }

        SetButtonLabel(targetLabel, true, text, color);
    }

    private static void SetButtonLabel(TMP_Text label, bool isVisible, string text, Color color)
    {
        if (label == null)
        {
            return;
        }

        label.gameObject.SetActive(isVisible);
        if (!isVisible)
        {
            return;
        }

        label.text = text;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMax = 42f;
        label.fontSizeMin = 22f;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;

        RectTransform rectTransform = label.rectTransform;
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = new Vector2(18f, 10f);
        rectTransform.offsetMax = new Vector2(-18f, -10f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
    }

    private static TMP_Text FindGeneratedButtonLabel(Button button)
    {
        if (button == null)
        {
            return null;
        }

        Transform labelTransform = button.transform.Find(GeneratedButtonLabelName);
        return labelTransform != null ? labelTransform.GetComponent<TMP_Text>() : null;
    }

    private static TMP_Text CreateGeneratedButtonLabel(Button button)
    {
        if (button == null)
        {
            return null;
        }

        GameObject labelObject = new(GeneratedButtonLabelName, typeof(RectTransform));
        RectTransform rectTransform = labelObject.GetComponent<RectTransform>();
        rectTransform.SetParent(button.transform, false);
        rectTransform.SetAsLastSibling();

        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont != null)
        {
            label.font = defaultFont;
        }

        return label;
    }

    private static Sprite GetRuntimeButtonSprite()
    {
        if (s_RuntimeButtonSprite != null)
        {
            return s_RuntimeButtonSprite;
        }

        s_RuntimeButtonTexture = new Texture2D(8, 8, TextureFormat.RGBA32, false)
        {
            name = "ResultRuntimeButtonTexture",
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[8 * 8];
        for (int i = 0; i < pixels.Length; i += 1)
        {
            pixels[i] = new Color32(255, 255, 255, 255);
        }

        s_RuntimeButtonTexture.SetPixels32(pixels);
        s_RuntimeButtonTexture.Apply(false, true);

        s_RuntimeButtonSprite = Sprite.Create(
            s_RuntimeButtonTexture,
            new Rect(0f, 0f, 8f, 8f),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(3f, 3f, 3f, 3f));

        s_RuntimeButtonSprite.name = "ResultRuntimeButtonSprite";
        s_RuntimeButtonSprite.hideFlags = HideFlags.HideAndDontSave;
        return s_RuntimeButtonSprite;
    }

    private void ExecuteAction(ResultButtonAction action)
    {
        switch (action)
        {
            case ResultButtonAction.Retry:
                OnRetryPressed();
                break;
            case ResultButtonAction.Title:
                OnTitlePressed();
                break;
            case ResultButtonAction.StageSelect:
                OnStageSelectPressed();
                break;
            case ResultButtonAction.NextStage:
                OnNextStagePressed();
                break;
        }
    }

    private void NavigateToStageSelect(GameMode mode, int stageNumber)
    {
        Navigate(() => LoadStageSelectFocused(mode, stageNumber));
    }

    private void Navigate(Action loadSceneAction)
    {
        if (!_areResultActionsUnlocked || _isNavigating || loadSceneAction == null)
        {
            return;
        }

        _isNavigating = true;
        SetActionButtonsInteractable(false);
        loadSceneAction();
    }

    private void SetActionButtonsInteractable(bool isInteractable)
    {
        if (_primaryActionButton != null)
        {
            _primaryActionButton.interactable = isInteractable;
        }

        if (_secondaryLeftButton != null)
        {
            _secondaryLeftButton.interactable = isInteractable;
        }

        if (_secondaryRightButton != null)
        {
            _secondaryRightButton.interactable = isInteractable;
        }
    }

    private void StartAnimations(int finalScore, int starRating, bool isClear)
    {
        StopRunningCoroutines();
        _areResultActionsUnlocked = false;
        SetActionButtonsInteractable(false);
        _resultPresentationCoroutine = StartCoroutine(PlayResultPresentation(finalScore, starRating, isClear));
    }

    private IEnumerator PlayResultPresentation(int finalScore, int starRating, bool isClear)
    {
        if (_scoreText != null)
        {
            _scoreCountCoroutine = StartCoroutine(CountScore(finalScore));
        }
        else
        {
            SetText(_scoreText, string.Format(ScoreFormat, finalScore));
        }

        if (isClear && starRating > 0)
        {
            _starRevealCoroutine = StartCoroutine(RevealStars(starRating));
        }

        yield return new WaitForSecondsRealtime(ResultPresentationMinimumDuration);
        while (_scoreCountCoroutine != null || _starRevealCoroutine != null)
        {
            yield return null;
        }

        _resultPresentationCoroutine = null;
        // Cleared and failed campaign results share the same advertisement limits.
        if (!InterstitialGate.CanShow(_resultGameMode, DateTime.UtcNow))
        {
            UnlockResultActions();
            yield break;
        }

        yield return new WaitForSecondsRealtime(ResultInterstitialDelay);
        InterstitialGate.RecordShown(DateTime.UtcNow);
        AdMobManager.Instance.ShowInterstitialThenContinue(UnlockResultActions);
    }

    private void UnlockResultActions()
    {
        if (this == null)
        {
            return;
        }

        _areResultActionsUnlocked = true;
        SetActionButtonsInteractable(true);
    }

    private void StopRunningCoroutines()
    {
        if (_resultPresentationCoroutine != null)
        {
            StopCoroutine(_resultPresentationCoroutine);
            _resultPresentationCoroutine = null;
        }

        if (_scoreCountCoroutine != null)
        {
            StopCoroutine(_scoreCountCoroutine);
            _scoreCountCoroutine = null;
        }

        if (_starRevealCoroutine != null)
        {
            StopCoroutine(_starRevealCoroutine);
            _starRevealCoroutine = null;
        }
    }

    private IEnumerator CountScore(int finalScore)
    {
        float elapsed = 0f;
        while (elapsed < ScoreCountDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / ScoreCountDuration);
            int displayScore = Mathf.RoundToInt(Mathf.Lerp(0f, finalScore, t));
            SetText(_scoreText, string.Format(ScoreFormat, displayScore));
            yield return null;
        }

        SetText(_scoreText, string.Format(ScoreFormat, finalScore));
        _scoreCountCoroutine = null;
    }

    private IEnumerator RevealStars(int starRating)
    {
        int clampedStars = StarRatingUtility.Clamp(starRating);
        for (int i = 0; i < clampedStars; i += 1)
        {
            SetStarFilled(i);
            yield return new WaitForSecondsRealtime(StarRevealInterval);
        }

        _starRevealCoroutine = null;
    }

    private void ResetStarDisplay()
    {
        if (_starLabels == null || _starImages == null)
        {
            return;
        }

        int count = Mathf.Min(_starLabels.Length, _starImages.Length);
        for (int i = 0; i < count; i += 1)
        {
            if (_starLabels[i] != null)
            {
                _starLabels[i].text = string.Empty;
                _starLabels[i].color = new Color(1f, 1f, 1f, 0f);
            }

            if (_starImages[i] != null)
            {
                _starImages[i].sprite = _emptyStarSprite != null ? _emptyStarSprite : _starImages[i].sprite;
                _starImages[i].color = _emptyStarSprite != null ? Color.white : StarBaseColor;
                _starImages[i].type = Image.Type.Simple;
                _starImages[i].preserveAspect = true;
                _starImages[i].gameObject.SetActive(true);
            }

            if (_starGlowImages != null && i < _starGlowImages.Length && _starGlowImages[i] != null)
            {
                _starGlowImages[i].color = new Color(1f, 1f, 1f, 0f);
                _starGlowImages[i].enabled = false;
            }
        }
    }

    private void SetStarFilled(int index)
    {
        if (_starLabels == null || _starImages == null || index < 0 || index >= _starLabels.Length || index >= _starImages.Length)
        {
            return;
        }

        if (_starLabels[index] != null)
        {
            _starLabels[index].text = string.Empty;
            _starLabels[index].color = new Color(1f, 1f, 1f, 0f);
        }

        if (_starImages[index] != null)
        {
            if (_filledStarSprite != null)
            {
                _starImages[index].sprite = _filledStarSprite;
                _starImages[index].color = Color.white;
                _starImages[index].type = Image.Type.Simple;
                _starImages[index].preserveAspect = true;
            }
            else
            {
                _starImages[index].color = StarFilledBackground;
            }
        }

        if (_starGlowImages != null && index < _starGlowImages.Length && _starGlowImages[index] != null)
        {
            _starGlowImages[index].enabled = true;
            _starGlowImages[index].color = new Color(1f, 1f, 1f, 0.78f);
        }
    }

    private BestUpdateInfo UpdateBestResults(GameResultData result, StageDefinition stageDefinition, int starRating)
    {
        int stageNumber = StageNumberUtility.Normalize(result.StageNumber);
        if (result.Mode == GameMode.Endless)
        {
            int endlessBestScore = SaveService.GetBestEndlessScore();
            bool isEndlessScoreUpdated = result.Score > endlessBestScore;
            if (isEndlessScoreUpdated)
            {
                SaveService.SetBestEndlessScore(result.Score);
                SaveService.Save();
                endlessBestScore = result.Score;
            }

            return new BestUpdateInfo(endlessBestScore, isEndlessScoreUpdated);
        }

        if (result.Mode == GameMode.Daily)
        {
            DailyChallengeSaveData before = DailyChallengeService.LoadForDate(result.DailyDateKey);
            bool isDailyBestUpdated = result.Score > before.BestScore
                || result.MaxCombo > before.BestMaxCombo
                || (result.IsClear && !before.CompletedToday);
            DailyChallengeSaveData daily = DailyChallengeService.RecordResult(result);
            return new BestUpdateInfo(daily.BestScore, isDailyBestUpdated);
        }

        int currentBestScore = SaveService.GetBestScore(stageNumber);
        int currentBestStars = SaveService.GetStarRating(stageNumber);
        bool wasCleared = SaveService.GetStageCleared(stageNumber);
        bool isScoreUpdated = result.Score > currentBestScore;
        bool isStarUpdated = starRating > currentBestStars;
        SaveService.RecordStageResult(result, stageDefinition, starRating);
        currentBestScore = SaveService.GetBestScore(stageNumber);
        return new BestUpdateInfo(currentBestScore, isScoreUpdated || isStarUpdated || (result.IsClear && !wasCleared));
    }

    private NextStageNavigation GetNextStageNavigation(int stageNumber)
    {
        if (_stageDatabase == null)
        {
            return default;
        }

        StageDefinition nextStage = _stageDatabase.GetNextStageDefinition(stageNumber);
        if (nextStage == null)
        {
            return default;
        }

        return new NextStageNavigation(nextStage, nextStage.IsImplemented);
    }

    private static void SelectPlayableStage(GameMode mode, int stageNumber)
    {
        if (mode == GameMode.Endless)
        {
            StageSelectionService.SelectEndless(stageNumber);
            return;
        }

        if (mode == GameMode.Daily)
        {
            StageSelectionService.SelectDaily(stageNumber);
            return;
        }

        StageSelectionService.SelectStage(stageNumber);
    }

    private static void LoadStageSelectFocused(GameMode mode, int stageNumber)
    {
        if (mode == GameMode.Endless)
        {
            StageSelectionService.RememberLastEndless(stageNumber);
        }
        else
        {
            StageSelectionService.RememberLastStage(stageNumber);
        }

        SceneManager.LoadScene(StageSelectSceneName);
    }

    private static string GetSubMessage(GameResultData result, StageDefinition stageDefinition)
    {
        if (result == null)
        {
            return "GAME OVER";
        }

        if (result.IsEndless)
        {
            return $"自己ベストへ挑戦  {result.TotalCorrect:N0}{CarVisualDatabase.LoadForStage(result.StageNumber, result.Mode).CountUnit}";
        }

        if (result.IsDaily)
        {
            return result.IsClear
                ? $"60秒完走  MAX {result.MaxCombo:N0} COMBO"
                : $"3ミスで終了  SCORE {result.Score:N0}";
        }

        if (result.IsClear)
        {
            return stageDefinition != null ? $"MISSION COMPLETE  {stageDefinition.MissionText}" : "MISSION COMPLETE";
        }

        if (stageDefinition != null && stageDefinition.MissLimit > 0 && result.MissCount >= stageDefinition.MissLimit)
        {
            return "GAME OVER";
        }

        return "GAME OVER";
    }

    private void UpdateMissOrbs(int missCount, int missLimit)
    {
        if (_missOrbImages == null)
        {
            return;
        }

        int visibleCount = Mathf.Clamp(missLimit, 1, _missOrbImages.Length);
        int filledCount = Mathf.Clamp(missCount, 0, visibleCount);
        for (int i = 0; i < _missOrbImages.Length; i += 1)
        {
            Image orb = _missOrbImages[i];
            if (orb == null)
            {
                continue;
            }

            bool visible = i < visibleCount;
            orb.gameObject.SetActive(visible);
            if (!visible)
            {
                continue;
            }

            orb.color = i < filledCount
                ? Color.white
                : Color.white;
            Sprite sprite = i < filledCount ? _filledMissOrbSprite : _emptyMissOrbSprite;
            if (sprite != null)
            {
                orb.sprite = sprite;
            }
        }
    }

    private static string FormatMissCount(GameResultData result, StageDefinition stageDefinition)
    {
        if (result == null)
        {
            return string.Format(ScoreFormat, 0);
        }

        return stageDefinition != null && stageDefinition.MissLimit > 0
            ? $"{result.MissCount:N0} / {stageDefinition.MissLimit:N0}"
            : string.Format(ScoreFormat, result.MissCount);
    }

    private static void ClearButtonListeners(Button button)
    {
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
        }
    }

    private void SetTextColor(string path, Color color)
    {
        TMP_Text text = FindComponent<TMP_Text>(path);
        if (text != null)
        {
            text.color = color;
        }
    }

    private static void SetText(TMP_Text textElement, string value)
    {
        if (textElement != null)
        {
            textElement.text = value;
        }
    }

    private static void SetPanelActive(GameObject panel, bool isActive)
    {
        if (panel != null)
        {
            panel.SetActive(isActive);
        }
    }

    private static void SetImageColor(Image image, Color color)
    {
        if (image != null)
        {
            image.color = color;
        }
    }

    private static void SetImageObjectActive(Image image, bool isActive)
    {
        if (image != null)
        {
            image.gameObject.SetActive(isActive);
        }
    }
}
