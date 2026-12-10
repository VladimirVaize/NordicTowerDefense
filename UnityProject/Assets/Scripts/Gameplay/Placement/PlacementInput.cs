using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlacementInput : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField, Min(1)] private float _maxRayDistance = 500f;
    [SerializeField] private bool _cancelWithRightMouse = true;
    [SerializeField] private Key _rotateKey = Key.R;

    private void Awake()
    {
        if (_camera == null)
            _camera = Camera.main;
    }

    public bool ConfirmPressed => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

    public bool CancelPressed =>
        (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
        (_cancelWithRightMouse && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);

    public bool RotatePressed => Keyboard.current != null && Keyboard.current[_rotateKey].wasPressedThisFrame;

    public bool IsPointerOverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    public bool TryGetCursorPoint(LayerMask mask, out Vector3 point)
    {
        point = default;

        if (Mouse.current == null || _camera == null)
            return false;

        Ray ray = _camera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (Physics.Raycast(ray, out RaycastHit hit, _maxRayDistance, mask, QueryTriggerInteraction.Ignore))
        {
            point = hit.point;
            return true;
        }
        return false;
    }
}