using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class CTitleWindowFx : MonoBehaviour
{
    private const float _FADE_TIME = 0.2f;
    private const float _MOVE_TIME = 0.28f;

    [SerializeField] private RectTransform _panel;
    [SerializeField] private float _rise = 10f;

    private CanvasGroup _group;
    private Vector2 _panelPosition;
    private float _elapsed;

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (_panel != null) _panelPosition = _panel.anchoredPosition;

        _elapsed = 0f;
        Apply();
    }

    private void OnDisable()
    {
        if (_panel != null) _panel.anchoredPosition = _panelPosition;
    }

    private void Update()
    {
        if (_elapsed >= _MOVE_TIME) return;

        _elapsed = Mathf.Min(_elapsed + Time.unscaledDeltaTime, _MOVE_TIME);
        Apply();
    }

    private void Apply()
    {
        _group.alpha = Mathf.Clamp01(_elapsed / _FADE_TIME);
        if (_panel == null) return;

        float move = CHudEase.TitleEaseOut(_elapsed / _MOVE_TIME);
        _panel.anchoredPosition = _panelPosition + new Vector2(0f, -_rise * (1f - move));
    }
}
