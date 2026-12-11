using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlacementMessageDisplay : MonoBehaviour
{
    [SerializeField] private PlacementSystem _placementSystem;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private Vector2 _offset = new Vector2(24f, -24f);
    [SerializeField] private bool _keepOnScreen = true;
    [SerializeField] private PlacementError[] _ignoredErrors;

    private readonly Vector3[] _corners = new Vector3[4];

    private RectTransform _rect;
    private RectTransform _parentRect;
    private Canvas _canvas;
    private CanvasGroup _group;
    private bool _visible;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _parentRect = _rect.parent as RectTransform;

        if (_parentRect == null || _text == null || _placementSystem == null)
        {
            Debug.LogError("PlacementMessageDisplay: нужен родительский Canvas, Text и PlacementSystem.", this);
            enabled = false;
            return;
        }

        _canvas = GetComponentInParent<Canvas>().rootCanvas;

        _group = GetComponent<CanvasGroup>();
        if (_group == null)
            _group = gameObject.AddComponent<CanvasGroup>();

        _group.interactable = false;
        _group.blocksRaycasts = false;

        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        _rect.SetAsLastSibling();
        Hide();
    }

    private void OnEnable()
    {
        if (_placementSystem == null)
            return;

        _placementSystem.StatusChanged += OnStatusChanged;
        _placementSystem.PlacementStopped += Hide;
    }

    private void OnDisable()
    {
        if (_placementSystem == null)
            return;

        _placementSystem.StatusChanged -= OnStatusChanged;
        _placementSystem.PlacementStopped -= Hide;
    }

    private void Update()
    {
        if (_visible)
            Follow();
    }

    private void OnStatusChanged(PlacementError error)
    {
        string message = IsIgnored(error) ? string.Empty : error.ToMessage();

        if (string.IsNullOrEmpty(message))
        {
            Hide();
            return;
        }

        _text.text = message;
        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
        Show();
    }

    private bool IsIgnored(PlacementError error)
    {
        if (_ignoredErrors == null)
            return false;

        foreach (PlacementError ignored in _ignoredErrors)
        {
            if (ignored == error)
                return true;
        }
        return false;
    }

    private void Show()
    {
        _visible = true;
        _group.alpha = 1f;
        Follow();
    }

    private void Hide()
    {
        _visible = false;

        if (_group != null)
            _group.alpha = 0f;
    }

    private void Follow()
    {
        if (Mouse.current == null)
            return;

        Vector2 screen = Mouse.current.position.ReadValue() + _offset;
        SetScreenPosition(screen);

        if (!_keepOnScreen)
            return;

        Vector2 shift = GetScreenOverflow();
        if (shift != Vector2.zero)
            SetScreenPosition(screen + shift);
    }

    private void SetScreenPosition(Vector2 screen)
    {
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_parentRect, screen, GetCanvasCamera(), out Vector3 world))
            _rect.position = world;
    }

    private Camera GetCanvasCamera()
    {
        return _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? _canvas.worldCamera
            : null;
    }

    private Vector2 GetScreenOverflow()
    {
        Camera cam = GetCanvasCamera();
        _rect.GetWorldCorners(_corners);

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for (int i = 0; i < _corners.Length; i++)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, _corners[i]);
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minY = Mathf.Min(minY, point.y);
            maxY = Mathf.Max(maxY, point.y);
        }

        Vector2 shift = Vector2.zero;

        if (minX < 0f) shift.x = -minX;
        else if (maxX > Screen.width) shift.x = Screen.width - maxX;

        if (minY < 0f) shift.y = -minY;
        else if (maxY > Screen.height) shift.y = Screen.height - maxY;

        return shift;
    }
}