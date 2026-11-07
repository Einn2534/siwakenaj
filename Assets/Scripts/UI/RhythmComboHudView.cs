using TMPro;
using UnityEngine;

/// <summary>Presentation only: score, combo and fever rules remain in ScoreState.</summary>
[DisallowMultipleComponent]
public sealed class RhythmComboHudView : MonoBehaviour
{
    private const float PopDuration = 0.18f;
    private const float BreakDuration = 0.18f;
    private const float StarDuration = 0.6f;
    private const int StarCount = 10;
    private static readonly Color Ink = new(0.16f, 0.1f, 0.23f, 1f);
    private static readonly Color Cyan = new(0.45f, 0.9f, 1f, 1f);
    private static readonly Color Gold = new(1f, 0.69f, 0.13f, 1f);
    private static readonly Color PaleGold = new(1f, 0.96f, 0.65f, 1f);
    private static readonly Vector2 NumberPosition = new(0f, 18f);

    private RectTransform _readout;
    private CanvasGroup _readoutGroup;
    private TMP_Text _label;
    private TMP_Text _number;
    private TMP_Text _feverLabel;
    private RectTransform _track;
    private UnityEngine.UI.Image _fill;
    private readonly UnityEngine.UI.Image[] _stars = new UnityEngine.UI.Image[StarCount];
    private int _threshold;
    private int _combo;
    private bool _fever;
    private bool _gameplayActive;
    private float _popTime = PopDuration;
    private float _breakTime = BreakDuration;
    private float _starTime = StarDuration;
    private bool _entryBurst;

    public void Initialize(int feverThreshold)
    {
        if (_number == null) Build();
        _threshold = Mathf.Max(0, feverThreshold);
        _combo = 0;
        _fever = false;
        _gameplayActive = false;
        _number.text = "0";
        _track.gameObject.SetActive(_threshold > 0);
        _feverLabel.gameObject.SetActive(_threshold > 0);
        SetState(null);
        StopEffects();
    }

    public void SetGameplayActive(bool active) => _gameplayActive = active;

    public void SetState(ScoreState state)
    {
        if (_number == null) return;
        int combo = state?.ComboCount ?? 0;
        bool fever = _threshold > 0 && state != null && state.IsFeverActive;
        bool success = combo > _combo;
        bool broke = combo == 0 && _combo > 0;
        bool enteredFever = fever && !_fever;
        _combo = combo;
        _fever = fever;

        _label.color = fever ? PaleGold : Cyan;
        bool comboBonusActive = state != null && state.ComboScoreBonus > 0;
        _label.text = comboBonusActive
            ? "COMBO  x" + state.ComboScoreMultiplier.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
            : "COMBO";
        _label.fontSize = _label.fontSizeMin = _label.fontSizeMax = comboBonusActive ? 23f : 27f;
        _label.characterSpacing = comboBonusActive ? 2f : 10f;
        _number.colorGradient = fever
            ? new VertexGradient(PaleGold, PaleGold, Gold, Gold)
            : new VertexGradient(Color.white, Color.white, Cyan, Cyan);
        _feverLabel.text = fever ? "FEVER  x2" : $"FEVER  {combo}/{_threshold}";
        _feverLabel.color = fever ? PaleGold : new Color(0.83f, 0.92f, 1f, 1f);
        float progress = _threshold > 0 ? Mathf.Clamp01(combo / (float)_threshold) : 0f;
        // Sprite-less Images ignore fillAmount, so resize the solid fill instead.
        _fill.rectTransform.anchorMax = new Vector2(progress, 1f);
        _fill.enabled = progress > 0f;
        _fill.color = fever ? Gold : Cyan;

        if (combo > 0)
        {
            _number.text = combo.ToString();
            _readoutGroup.alpha = 1f;
            _readout.anchoredPosition = Vector2.zero;
            _breakTime = BreakDuration;
            if (success)
            {
                _popTime = 0f;
                ApplyPop();
                if (fever) EmitStars(enteredFever);
            }
        }
        else if (broke)
        {
            // Keep the last number during its short exit; never flash a large zero.
            _breakTime = 0f;
            _popTime = PopDuration;
            ApplyPop();
            ClearStars();
        }
        else if (_breakTime >= BreakDuration)
        {
            _readoutGroup.alpha = 0f;
        }
        if (!fever) ClearStars();
    }

    private void Update()
    {
        if (!_gameplayActive || _number == null || Time.deltaTime <= 0f) return;
        if (_popTime < PopDuration)
        {
            _popTime = Mathf.Min(PopDuration, _popTime + Time.deltaTime);
            ApplyPop();
        }
        if (_breakTime < BreakDuration)
        {
            _breakTime = Mathf.Min(BreakDuration, _breakTime + Time.deltaTime);
            float t = _breakTime / BreakDuration;
            _readoutGroup.alpha = 1f - t;
            _readout.anchoredPosition = Vector2.down * (14f * t);
        }
        if (_starTime < StarDuration)
        {
            _starTime = Mathf.Min(StarDuration, _starTime + Time.deltaTime);
            ApplyStars();
        }
    }

    private void ApplyPop()
    {
        float t = Mathf.Clamp01(_popTime / PopDuration);
        // A fast rise followed by a soft landing; every hit restarts from this baseline.
        float lift = t < 0.25f ? Mathf.Sin(t / 0.25f * Mathf.PI * 0.5f)
            : Mathf.Pow(1f - (t - 0.25f) / 0.75f, 2f);
        _number.rectTransform.anchoredPosition = NumberPosition + Vector2.up * (12f * lift);
        _number.rectTransform.localScale = Vector3.one * (1f + 0.2f * lift);
    }

    private void EmitStars(bool enteredFever)
    {
        _entryBurst = enteredFever;
        _starTime = 0f;
        ApplyStars();
    }

    private void ApplyStars()
    {
        float t = _starTime / StarDuration;
        float travel = 1f - Mathf.Pow(1f - t, 3f);
        int count = _entryBurst ? StarCount : 6;
        for (int i = 0; i < _stars.Length; i++)
        {
            UnityEngine.UI.Image star = _stars[i];
            bool visible = i < count && t < 1f;
            star.gameObject.SetActive(visible);
            if (!visible) continue;
            float angle = (i * 360f / count + 18f) * Mathf.Deg2Rad;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            float distance = (_entryBurst ? 44f : 25f) * travel;
            star.rectTransform.anchoredPosition = NumberPosition
                + new Vector2(direction.x * (72f + distance), direction.y * (45f + distance))
                + Vector2.down * (18f * t * t);
            star.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 31f + t * (i % 2 == 0 ? 85f : -85f));
            float size = (_entryBurst ? 1f : 0.75f) * (i % 2 == 0 ? 1f : 0.7f);
            star.rectTransform.localScale = Vector3.one * (size * Mathf.Lerp(0.7f, 1.15f, travel));
            star.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - t) * 1.8f));
        }
    }

    public void StopEffects()
    {
        _popTime = PopDuration;
        _breakTime = BreakDuration;
        ClearStars();
        if (_number == null) return;
        ApplyPop();
        _readout.anchoredPosition = Vector2.zero;
        _readoutGroup.alpha = _combo > 0 ? 1f : 0f;
    }

    private void ClearStars()
    {
        _starTime = StarDuration;
        foreach (UnityEngine.UI.Image star in _stars)
            if (star != null) star.gameObject.SetActive(false);
    }

    private void OnDisable() => StopEffects();

    private void Build()
    {
        _readout = CreateRect("ComboReadout", transform, Vector2.zero, new Vector2(280f, 190f));
        _readoutGroup = _readout.gameObject.AddComponent<CanvasGroup>();
        _readoutGroup.interactable = false;
        _readoutGroup.blocksRaycasts = false;
        _label = CreateText("ComboLabel", _readout, "COMBO", new Vector2(0f, 94f), new Vector2(220f, 40f), 27f);
        _label.characterSpacing = 10f;
        _number = CreateText("ComboNumber", _readout, "0", NumberPosition, new Vector2(252f, 134f), 106f);
        _number.enableVertexGradient = true;
        _number.fontSizeMin = 64f;

        _feverLabel = CreateText("FeverLabel", transform, "", new Vector2(0f, -72f), new Vector2(250f, 34f), 23f);
        _track = CreateRect("ComboTrack", transform, new Vector2(0f, -99f), new Vector2(174f, 6f));
        UnityEngine.UI.Image trackImage = _track.gameObject.AddComponent<UnityEngine.UI.Image>();
        trackImage.color = new Color(0.08f, 0.05f, 0.14f, 0.8f);
        trackImage.raycastTarget = false;
        UnityEngine.UI.Outline trackOutline = _track.gameObject.AddComponent<UnityEngine.UI.Outline>();
        trackOutline.effectColor = Ink;
        trackOutline.effectDistance = new Vector2(2f, 2f);
        RectTransform fillRect = CreateRect("ComboFill", _track, Vector2.zero, Vector2.zero);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        _fill = fillRect.gameObject.AddComponent<UnityEngine.UI.Image>();
        _fill.raycastTarget = false;

        Sprite starSprite = Resources.Load<Sprite>("UI/Tutorial/star_filled");
        for (int i = 0; i < _stars.Length; i++)
        {
            RectTransform rect = CreateRect($"FeverStar{i:00}", transform, Vector2.zero, new Vector2(42f, 42f));
            UnityEngine.UI.Image star = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            star.sprite = starSprite;
            star.preserveAspect = true;
            star.raycastTarget = false;
            star.gameObject.SetActive(false);
            _stars[i] = star;
        }
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, Vector2 position, Vector2 size, float fontSize)
    {
        RectTransform rect = CreateRect(name, parent, position, size);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ?? TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = text.fontSizeMax = fontSize;
        text.fontSizeMin = fontSize;
        text.enableAutoSizing = true;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = Color.white;
        text.outlineColor = Ink;
        text.outlineWidth = 0.2f;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject obj = new(name, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
