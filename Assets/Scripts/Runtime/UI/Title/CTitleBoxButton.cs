using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public class CTitleBoxButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    private const float _COLOR_TIME = 0.15f;

    [SerializeField] private CHudBox _box;
    [SerializeField] private Graphic[] _labels = new Graphic[0];
    [SerializeField] private Color _fill = new Color(14f / 255f, 14f / 255f, 26f / 255f, 0.4f);
    [SerializeField] private Color _border = new Color(1f, 240f / 255f, 222f / 255f, 0.28f);
    [SerializeField] private Color _labelColor = new Color(1f, 228f / 255f, 196f / 255f, 1f);
    [SerializeField] private Color _selectedFill = new Color(120f / 255f, 126f / 255f, 170f / 255f, 0.34f);
    [SerializeField] private Color _selectedBorder = new Color(1f, 240f / 255f, 222f / 255f, 0.9f);
    [SerializeField] private Color _selectedLabelColor = new Color(1f, 228f / 255f, 196f / 255f, 1f);

    private Selectable _selectable;
    private bool _isSelected;
    private float _colorProgress;

    private void Awake()
    {
        _selectable = GetComponent<Selectable>();
        Apply();
    }

    private void OnDisable()
    {
        _isSelected = false;
        _colorProgress = 0f;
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
        if (Mathf.Approximately(_colorProgress, target)) return;

        _colorProgress = Mathf.MoveTowards(_colorProgress, target, Time.unscaledDeltaTime / _COLOR_TIME);
        Apply();
    }

    private void Apply()
    {
        if (_box != null)
        {
            _box.Fill = Color.Lerp(_fill, _selectedFill, _colorProgress);
            _box.BorderColor = Color.Lerp(_border, _selectedBorder, _colorProgress);
        }

        Color label = Color.Lerp(_labelColor, _selectedLabelColor, _colorProgress);
        for (int i = 0; i < _labels.Length; i++)
        {
            if (_labels[i] != null) _labels[i].color = label;
        }
    }
}
