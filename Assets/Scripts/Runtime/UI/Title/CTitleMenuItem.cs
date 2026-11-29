using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public class CTitleMenuItem : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    private const float _COLOR_TIME = 0.15f;
    private const float _SHIFT_TIME = 0.2f;
    private const float _LINE_TIME = 0.3f;

    [SerializeField] private RectTransform _content;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private TMP_Text _index;
    [SerializeField] private RectTransform _underline;
    [SerializeField] private float _shift = 10f;
    [SerializeField] private Color _labelColor = new Color(1f, 240f / 255f, 220f / 255f, 0.72f);
    [SerializeField] private Color _indexColor = new Color(1f, 228f / 255f, 196f / 255f, 0.6f);
    [SerializeField] private Color _selectedColor = new Color(1f, 192f / 255f, 112f / 255f, 1f);

    private Selectable _selectable;
    private bool _isSelected;
    private float _colorProgress;
    private float _shiftProgress;
    private float _lineProgress;

    private void Awake()
    {
        _selectable = GetComponent<Selectable>();
        Apply();
    }

    private void OnDisable()
    {
        _isSelected = false;
        _colorProgress = 0f;
        _shiftProgress = 0f;
        _lineProgress = 0f;
        Apply();
    }

    /// <inheritdoc/>
    public void OnSelect(BaseEventData eventData)
    {
        _isSelected = true;
    }

    /// <inheritdoc/>
    public void OnDeselect(BaseEventData eventData)
    {
        _isSelected = false;
    }

    /// <inheritdoc/>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_selectable != null && _selectable.IsActive() && _selectable.IsInteractable()) _selectable.Select();
    }

    private void Update()
    {
        float target = _isSelected ? 1f : 0f;
        if (Mathf.Approximately(_colorProgress, target) && Mathf.Approximately(_shiftProgress, target)
            && Mathf.Approximately(_lineProgress, target)) return;

        float dt = Time.unscaledDeltaTime;
        _colorProgress = Mathf.MoveTowards(_colorProgress, target, dt / _COLOR_TIME);
        _shiftProgress = Mathf.MoveTowards(_shiftProgress, target, dt / _SHIFT_TIME);
        _lineProgress = Mathf.MoveTowards(_lineProgress, target, dt / _LINE_TIME);
        Apply();
    }

    private void Apply()
    {
        if (_label != null) _label.color = Color.Lerp(_labelColor, _selectedColor, _colorProgress);
        if (_index != null) _index.color = Color.Lerp(_indexColor, _selectedColor, _colorProgress);
        if (_content != null)
        {
            float offset = _shift * CHudEase.TitleEaseOut(_shiftProgress);
            _content.anchoredPosition = new Vector2(offset, 0f);
        }

        if (_underline != null)
        {
            _underline.localScale = new Vector3(CHudEase.TitleEaseOut(_lineProgress), 1f, 1f);
        }
    }
}
