using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 씬 로딩 진행률과 목적지를 표시합니다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class CLoadingScreenView : MonoBehaviour
{
    private const string _LOADING_TEXT = "맵 불러오는 중";
    private const string _READY_TEXT = "씬 준비 중";
    private const float _FADE_TIME = 0.25f;
    private const float _DOT_TIME = 0.45f;

    [Header("글자")]
    [SerializeField] private GameObject _placeRoot;
    [SerializeField] private TMP_Text _placeText;
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private TMP_Text _percentText;

    [Header("글자 굵기")]
    [SerializeField] private TMP_Text[] _smallTexts = new TMP_Text[0];
    [SerializeField] private float[] _smallTextWeights = new float[0];

    [Header("진행 표시")]
    [SerializeField] private RectTransform _fill;
    [SerializeField] private RectTransform _runner;
    [SerializeField] private RawImage _runnerImage;
    [Tooltip("털복이가 화면 밖으로 나가지 않게 양끝에 두는 여백 (px)")]
    [SerializeField] private float _edgeMargin = 110f;
    [Tooltip("초당 표시 진행률 변화량 (0~1 기준)")]
    [SerializeField] private float _followSpeed = 1.6f;

    [Header("달리기 애니메이션")]
    [SerializeField, Min(1)] private int _columns = 5;
    [SerializeField, Min(1)] private int _rows = 3;
    [SerializeField, Min(1)] private int _frameCount = 15;
    [SerializeField, Min(0.01f)] private float _loopSeconds = 0.5f;

    private CanvasGroup _group;
    private float _targetProgress;
    private float _displayedProgress;
    private bool _isReady;
    private int _frame = -1;
    private int _percent = -1;
    private int _dots;
    private bool _showingReady;

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        for (int i = 0; i < _smallTexts.Length && i < _smallTextWeights.Length; i++)
        {
            if (_smallTexts[i] == null || _smallTextWeights[i] <= 0f) continue;
            _smallTexts[i].fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, _smallTextWeights[i]);
        }
    }

    /// <summary>
    /// 로딩 화면을 켭니다. 목적지가 없으면 이름을 숨깁니다.
    /// </summary>
    public void Show(string placeName)
    {
        if (_group == null) _group = GetComponent<CanvasGroup>();
        _targetProgress = 0f;
        _displayedProgress = 0f;
        _isReady = false;
        _frame = -1;
        _percent = -1;
        _dots = 0;
        _showingReady = false;
        _group.alpha = 0f;
        bool hasPlace = !string.IsNullOrEmpty(placeName);
        if (_placeRoot != null) _placeRoot.SetActive(hasPlace);
        if (_placeText != null && hasPlace) _placeText.text = placeName;
        gameObject.SetActive(true);
        UpdateBar();
        UpdateIndicators();
    }

    /// <summary>
    /// 목표 진행률을 0~1 범위로 설정합니다.
    /// </summary>
    public void SetProgress(float progress)
    {
        _targetProgress = Mathf.Clamp01(progress);
    }

    /// <summary>
    /// 목표 진행률을 100%로 설정합니다.
    /// </summary>
    public void SetReady()
    {
        _targetProgress = 1f;
        _isReady = true;
    }

    /// <summary>
    /// 로딩 화면을 끕니다.
    /// </summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        _group.alpha = Mathf.MoveTowards(_group.alpha, 1f, dt / _FADE_TIME);
        if (_displayedProgress != _targetProgress)
        {
            _displayedProgress = Mathf.MoveTowards(_displayedProgress, _targetProgress, _followSpeed * dt);
            UpdateBar();
        }
        UpdateIndicators();
    }

    private void UpdateBar()
    {
        float offset = Mathf.Lerp(_edgeMargin, -_edgeMargin, _displayedProgress);
        if (_runner != null)
        {
            _runner.anchorMin = new Vector2(_displayedProgress, _runner.anchorMin.y);
            _runner.anchorMax = new Vector2(_displayedProgress, _runner.anchorMax.y);
            _runner.anchoredPosition = new Vector2(offset, _runner.anchoredPosition.y);
        }

        if (_fill != null)
        {
            _fill.anchorMax = new Vector2(_displayedProgress, 1f);
            _fill.offsetMax = new Vector2(offset, 0f);
        }
    }

    private void UpdateIndicators()
    {
        int percent = Mathf.FloorToInt(_displayedProgress * 100f);
        if (percent != _percent && _percentText != null)
        {
            _percent = percent;
            _percentText.SetText("{0}", percent);
        }

        float now = Time.unscaledTime;
        bool isReadyShown = _isReady && _displayedProgress >= 1f;
        int dots = 1 + Mathf.FloorToInt(now / _DOT_TIME) % 3;
        if (_statusText != null && (dots != _dots || isReadyShown != _showingReady))
        {
            _dots = dots;
            _showingReady = isReadyShown;
            _statusText.text = (isReadyShown ? _READY_TEXT : _LOADING_TEXT) + new string('.', dots);
        }

        int frame = Mathf.FloorToInt(Mathf.Repeat(now, _loopSeconds) / _loopSeconds * _frameCount) % _frameCount;
        if (frame != _frame && _runnerImage != null)
        {
            _frame = frame;
            float frameWidth = 1f / _columns;
            float frameHeight = 1f / _rows;
            _runnerImage.uvRect = new Rect(
                frame % _columns * frameWidth, 1f - (frame / _columns + 1) * frameHeight, frameWidth, frameHeight);
        }
    }
}
