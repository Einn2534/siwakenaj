using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LaneButtonPointerDownForwarder : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ICancelHandler
{
    private const float PressedScale = 0.94f;
    private const float WrongLaneFeedbackSeconds = 0.32f;
    private const float CorrectLaneFeedbackSeconds = 0.28f;
    private const float WrongLaneShakePixels = 16f;
    private const float CorrectLanePulseScale = 1.12f;

    private static readonly Color WrongLaneColor = new(1f, 0.42f, 0.42f, 1f);
    private static readonly Color CorrectLaneColor = new(1f, 0.88f, 0.28f, 1f);

    private LaneInputController _controller;
    private Button _button;
    private RectTransform _rectTransform;
    private Vector3 _baseScale = Vector3.one;
    private int _activePointerId;
    private bool _hasActivePointer;
    private Coroutine _feedbackRoutine;
    private Graphic _feedbackGraphic;
    private Vector3 _feedbackBasePosition;
    private Color _feedbackBaseColor;
    private bool _isShaking;
    private float _pulseScale = 1f;

    public CarType LaneType { get; private set; }
    public int LaneButtonIndex { get; private set; } = -1;

    public void Configure(LaneInputController controller, CarType laneType, int laneButtonIndex, Button button)
    {
        _controller = controller;
        LaneType = laneType;
        LaneButtonIndex = laneButtonIndex;
        _button = button;
        RectTransform buttonRect = button != null ? button.transform as RectTransform : transform as RectTransform;
        if (_rectTransform != buttonRect)
        {
            _rectTransform = buttonRect;
            _baseScale = buttonRect != null ? buttonRect.localScale : Vector3.one;
        }
    }

    internal void PlayFeedback(bool isCorrectLane)
    {
        if (!isActiveAndEnabled || _button == null || _rectTransform == null)
        {
            return;
        }

        StopFeedback();
        _feedbackGraphic = _button.targetGraphic != null ? _button.targetGraphic : _button.GetComponent<Graphic>();
        _feedbackBaseColor = _feedbackGraphic != null ? _feedbackGraphic.color : Color.white;
        _feedbackBasePosition = _rectTransform.localPosition;
        _isShaking = !isCorrectLane;
        _feedbackRoutine = StartCoroutine(AnimateFeedback(isCorrectLane));
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (_controller == null || _button == null || !_button.isActiveAndEnabled || !_button.IsInteractable())
        {
            return;
        }

        _controller.PressLanePointerDown(LaneType, this);
        _activePointerId = eventData != null ? eventData.pointerId : 0;
        _hasActivePointer = true;
        ApplyScale();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        int pointerId = eventData != null ? eventData.pointerId : 0;
        if (!_hasActivePointer || pointerId != _activePointerId)
        {
            return;
        }

        _hasActivePointer = false;
        ApplyScale();
        _controller?.SuppressNextLaneClick(this);
    }

    public void OnCancel(BaseEventData eventData)
    {
        _hasActivePointer = false;
        ApplyScale();
    }

    private void OnDisable()
    {
        _hasActivePointer = false;
        StopFeedback();
        ApplyScale();
    }

    private void ApplyScale()
    {
        if (_rectTransform != null)
        {
            float pressScale = _hasActivePointer ? PressedScale : 1f;
            _rectTransform.localScale = _baseScale * (pressScale * _pulseScale);
        }
    }

    private IEnumerator AnimateFeedback(bool isCorrectLane)
    {
        float duration = isCorrectLane ? CorrectLaneFeedbackSeconds : WrongLaneFeedbackSeconds;
        float elapsed = 0f;
        while (elapsed < duration && _rectTransform != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            if (isCorrectLane)
            {
                float wave = Mathf.Sin(progress * Mathf.PI);
                _pulseScale = Mathf.Lerp(1f, CorrectLanePulseScale, wave);
                ApplyScale();
                if (_feedbackGraphic != null)
                {
                    _feedbackGraphic.color = Color.Lerp(_feedbackBaseColor, CorrectLaneColor, wave);
                }
            }
            else
            {
                float wave = Mathf.Sin(progress * Mathf.PI * 8f) * (1f - progress);
                _rectTransform.localPosition = _feedbackBasePosition + Vector3.right * (wave * WrongLaneShakePixels);
                if (_feedbackGraphic != null)
                {
                    _feedbackGraphic.color = Color.Lerp(WrongLaneColor, _feedbackBaseColor, progress);
                }
            }

            yield return null;
        }

        ResetFeedback();
    }

    private void StopFeedback()
    {
        if (_feedbackRoutine == null)
        {
            return;
        }

        StopCoroutine(_feedbackRoutine);
        ResetFeedback();
    }

    private void ResetFeedback()
    {
        if (_isShaking)
        {
            if (_rectTransform != null)
            {
                _rectTransform.localPosition = _feedbackBasePosition;
            }
        }
        else
        {
            _pulseScale = 1f;
            ApplyScale();
        }

        if (_feedbackGraphic != null)
        {
            _feedbackGraphic.color = _feedbackBaseColor;
        }

        _feedbackRoutine = null;
    }
}
