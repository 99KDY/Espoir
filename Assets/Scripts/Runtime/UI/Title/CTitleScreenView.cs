using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class CTitleScreenView : MonoBehaviour
{
    private const float _GATE_FADE = 0.5f;
    private const float _SCRIM_FADE = 0.7f;
    private const float _LOGO_TIME = 1f;
    private const float _ITEM_TIME = 0.6f;
    private const float _ITEM_DELAY = 0.28f;
    private const float _ITEM_STEP = 0.1f;
    private const float _ITEM_RISE = 16f;
    private const float _MENU_FADE = 0.2f;
    private const float _SIDE_FADE = 0.25f;
    private const float _HINT_FADE = 0.3f;
    private const float _PRESS_PERIOD = 2.4f;
    private const float _GLOW_PERIOD = 3.8f;

    [Header("시작 화면")]
    [SerializeField] private CanvasGroup _gate;
    [SerializeField] private Graphic _pressLabel;
    [SerializeField] private Graphic _logoGlow;

    [Header("메뉴 화면")]
    [SerializeField] private TMP_Text _versionLabel;
    [SerializeField] private CanvasGroup _scrim;
    [SerializeField] private CanvasGroup _logo;
    [SerializeField] private CanvasGroup[] _menuItems = new CanvasGroup[0];
    [SerializeField] private CanvasGroup _menu;
    [SerializeField] private CanvasGroup _recent;

    [Header("최근 저장 칸")]
    [SerializeField] private TMP_Text _recentSlot;
    [SerializeField] private TMP_Text _recentRegion;
    [SerializeField] private TMP_Text _recentProgress;
    [SerializeField] private RectTransform _recentGauge;

    [Header("조작 안내")]
    [SerializeField] private CanvasGroup _hints;
    [SerializeField] private GameObject _menuHints;
    [SerializeField] private GameObject _windowHints;
    [SerializeField] private GameObject _confirmHints;
    [SerializeField] private GameObject[] _windows = new GameObject[0];
    [SerializeField] private GameObject _confirm;

    private IDisposable _gateInput;
    private bool _enterRequested;
    private Action _onEnter;
    private bool _isGate;
    private bool _isMenuShown;
    private bool _hasRecent;
    private float _enterTime = -1f;
    private float _menuAlpha;
    private float _sideAlpha;
    private float _hintAlpha;
    private Vector2[] _itemPositions;

    /// <summary>시작 입력을 기다리는 중인지 확인합니다.</summary>
    public bool IsGate => _isGate;

    private void Awake()
    {
        if (_versionLabel != null) _versionLabel.text = $"VER {Application.version}";

        _itemPositions = new Vector2[_menuItems.Length];
        for (int i = 0; i < _menuItems.Length; i++)
        {
            if (_menuItems[i] != null && _menuItems[i].transform is RectTransform rect)
            {
                _itemPositions[i] = rect.anchoredPosition;
            }
        }
    }

    private void OnEnable()
    {
        _gateInput = InputSystem.onAnyButtonPress.Call(OnButtonPressed);
    }

    private void OnDisable()
    {
        _gateInput?.Dispose();
        _gateInput = null;
        _enterRequested = false;
    }

    private void OnButtonPressed(InputControl control)
    {
        if (_isGate) _enterRequested = true;
    }

    private void LateUpdate()
    {
        if (!_enterRequested) return;

        _enterRequested = false;
        Enter();
    }

    /// <summary>시작 화면을 열고 첫 입력에서 메뉴 진입 콜백을 호출합니다.</summary>
    public void BeginGate(Action onEnter)
    {
        _onEnter = onEnter;
        _isGate = true;
        _isMenuShown = false;
        _enterTime = -1f;
        _menuAlpha = 0f;
        _sideAlpha = 0f;
        _hintAlpha = 0f;
        _gate.gameObject.SetActive(true);
        _gate.alpha = 1f;
        _gate.blocksRaycasts = true;
        ApplyMenu();
    }

    /// <summary>메인 메뉴를 표시하거나 숨깁니다.</summary>
    public void ShowMenu(bool isVisible)
    {
        _isMenuShown = isVisible;
    }

    /// <summary>최근 저장 슬롯의 정보와 진행도를 갱신합니다.</summary>
    public void SetRecent(bool hasSlot, string slot, string region, string progress, float ratio)
    {
        _hasRecent = hasSlot;
        if (!hasSlot) return;

        if (_recentSlot != null) _recentSlot.text = slot;
        if (_recentRegion != null) _recentRegion.text = region;
        if (_recentProgress != null) _recentProgress.text = progress;
        if (_recentGauge != null) _recentGauge.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        if (_isGate)
        {
            if (_pressLabel != null) SetAlpha(_pressLabel, Mathf.Lerp(0.5f, 1f, Wave(now, _PRESS_PERIOD)));
            if (_logoGlow != null) SetAlpha(_logoGlow, 1f - Wave(now, _GLOW_PERIOD));
        }
        else if (_gate.gameObject.activeSelf)
        {
            _gate.alpha = Mathf.MoveTowards(_gate.alpha, 0f, dt / _GATE_FADE);
            if (_gate.alpha <= 0f) _gate.gameObject.SetActive(false);
        }

        float menuTarget = !_isGate && _isMenuShown ? 1f : 0f;
        _menuAlpha = Mathf.MoveTowards(_menuAlpha, menuTarget, dt / _MENU_FADE);
        _sideAlpha = Mathf.MoveTowards(_sideAlpha, menuTarget, dt / _SIDE_FADE);
        _hintAlpha = Mathf.MoveTowards(_hintAlpha, _isGate ? 0f : 1f, dt / _HINT_FADE);
        ApplyMenu();
        ApplyHints();
    }

    private void Enter()
    {
        _isGate = false;
        _isMenuShown = true;
        _enterTime = Time.unscaledTime;
        _gate.blocksRaycasts = false;
        Action action = _onEnter;
        _onEnter = null;
        action?.Invoke();
    }

    private void ApplyMenu()
    {
        float since = _enterTime < 0f ? float.MaxValue : Time.unscaledTime - _enterTime;
        if (_isGate) since = 0f;

        if (_scrim != null) _scrim.alpha = Mathf.Clamp01(since / _SCRIM_FADE);

        float logoT = CHudEase.TitleEaseOut(since / _LOGO_TIME);
        if (_logo != null)
        {
            _logo.alpha = logoT * _sideAlpha;
            float scale = Mathf.Lerp(1.05f, 1f, logoT);
            _logo.transform.localScale = new Vector3(scale, scale, 1f);
        }

        for (int i = 0; i < _menuItems.Length; i++)
        {
            CanvasGroup item = _menuItems[i];
            if (item == null) continue;

            float local = (since - _ITEM_DELAY - _ITEM_STEP * i) / _ITEM_TIME;
            float t = CHudEase.TitleEaseOut(local);
            item.alpha = t;
            if (item.transform is RectTransform rect)
                rect.anchoredPosition = _itemPositions[i] + new Vector2(0f, -_ITEM_RISE * (1f - t));
        }

        if (_menu != null) _menu.alpha = _menuAlpha;
        if (_recent != null) _recent.alpha = _hasRecent ? _sideAlpha : 0f;
    }

    private void ApplyHints()
    {
        if (_hints == null) return;

        _hints.alpha = _hintAlpha;
        bool isConfirm = _confirm != null && _confirm.activeSelf;
        bool isWindow = false;
        for (int i = 0; i < _windows.Length; i++)
        {
            if (_windows[i] != null && _windows[i].activeSelf) isWindow = true;
        }

        SetActive(_confirmHints, isConfirm);
        SetActive(_windowHints, !isConfirm && isWindow);
        SetActive(_menuHints, !isConfirm && !isWindow);
    }

    private static float Wave(float time, float period)
    {
        return 0.5f + 0.5f * Mathf.Cos(time / period * Mathf.PI * 2f);
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        if (Mathf.Approximately(color.a, alpha)) return;

        color.a = alpha;
        graphic.color = color;
    }

    private static void SetActive(GameObject target, bool isActive)
    {
        if (target != null && target.activeSelf != isActive) target.SetActive(isActive);
    }
}
