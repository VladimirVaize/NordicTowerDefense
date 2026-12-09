using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class PlacementButton : MonoBehaviour
{
    [SerializeField] private BuildingData _building;
    [SerializeField] private PlacementSystem _placementSystem;
    [SerializeField] private Image _icon;

    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(OnClick);

        if (_icon != null && _building != null)
            _icon.sprite = _building.icon;
    }

    private void Start()
    {
        _placementSystem.Prepare(_building);
    }

    private void OnDestroy()
    {
        if (_button != null)
            _button.onClick.RemoveListener(OnClick);
    }

    private void OnClick() => _placementSystem.StartPlacement(_building);
}