using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class CameraMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Range(10, 20)] private float _speed = 15f;
    [SerializeField, Range(25, 50)] private float _maxSpeed = 30f;
    [SerializeField] private bool _edgeScrollEnabled = true;
    [SerializeField, Min(1)] private float _edgeSize = 15f;

    [Header("Zoom")]
    [SerializeField, Range(1, 10)] private float _zoomStep = 3f;
    [SerializeField, Range(30, 60)] private float _maxCameraHeight = 50f;
    [SerializeField, Range(5, 25)] private float _minCameraHeight = 10f;
    [SerializeField, Min(0.1f)] private float _zoomSmoothing = 8f;

    [Header("Camera Angle")]
    [SerializeField] private float _angleStep = 0.2f;
    [SerializeField] private float _maxCameraAngle = 75f;
    [SerializeField] private float _minCameraAngle = 10f;

    [Header("Terrain")]
    [SerializeField] private LayerMask _terrainMask;

    private const float RayLength = 200f;

    private float _currentSpeed;
    private float _targetCameraHeight = 30f;
    private float _currentCameraAngle = 45f;

    private bool _isChangingAngle;
    private Vector2 _angleDragStartMousePos;
    private float _angleAtDragStart;

    private InputSystem_Actions _inputSystem;

    private void Awake()
    {
        _inputSystem = new InputSystem_Actions();

        _currentSpeed = _speed;
        _currentCameraAngle = Mathf.Clamp(NormalizePitch(transform.eulerAngles.x), _minCameraAngle, _maxCameraAngle);
        _targetCameraHeight = Mathf.Clamp(_targetCameraHeight, _minCameraHeight, _maxCameraHeight);

        if(_terrainMask.value == 0)
            _terrainMask = LayerMask.GetMask("Terrain");
    }

    private void OnValidate()
    {
        _maxSpeed = Mathf.Max(_maxSpeed, _speed);
        _maxCameraHeight = Mathf.Max(_maxCameraHeight, _minCameraHeight);
        _maxCameraAngle = Mathf.Max(_maxCameraAngle, _minCameraAngle);
    }

    private void OnEnable() => _inputSystem.Camera.Enable();
    private void OnDisable() => _inputSystem.Camera.Disable();
    private void OnDestroy() => _inputSystem.Dispose();

    private void Update()
    {
        HandleAngle();
        Move();
        CameraZoom();
    }

    private void Move()
    {
        Vector2 moveInput = _inputSystem.Camera.Move.ReadValue<Vector2>();
        moveInput += GetEdgeScrollInput();
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        bool boost = _inputSystem.Camera.SpeedBoost.ReadValue<float>() > 0.2f;
        _currentSpeed = boost ? _maxSpeed : _speed;

        Vector3 direction = new Vector3(moveInput.x, 0f, moveInput.y);
        transform.Translate(direction * (_currentSpeed * Time.deltaTime), Space.World);
    }

    private Vector2 GetEdgeScrollInput()
    {
        if(!_edgeScrollEnabled || _isChangingAngle || !Application.isFocused || Mouse.current == null)
            return Vector2.zero;

        Vector2 mouse = Mouse.current.position.ReadValue();
        float w = Screen.width;
        float h = Screen.height;

        if(mouse.x < 0 || mouse.y < 0 || mouse.x > w || mouse.y > h)
            return Vector2.zero;

        Vector2 result = Vector2.zero;

        if (mouse.x <= _edgeSize) result.x = -1f;
        else if (mouse.x >= w - _edgeSize) result.x = 1f;

        if(mouse.y <= _edgeSize) result.y = -1f;
        else if (mouse.y >= h - _edgeSize) result.y = 1f;

        return result;
    }
    private void CameraZoom()
    {
        float scroll = _inputSystem.Camera.Zoom.ReadValue<Vector2>().y;

        if (scroll < 0f) _targetCameraHeight += _zoomStep;
        else if (scroll > 0f) _targetCameraHeight -= _zoomStep;

        _targetCameraHeight = Mathf.Clamp(_targetCameraHeight, _minCameraHeight, _maxCameraHeight);

        if (!GetCameraHeight(out float currentHeight))
            return;

        float deltaY = _targetCameraHeight - currentHeight;
        float t = 1f - Mathf.Exp(-_zoomSmoothing * Time.deltaTime);

        Vector3 pos = transform.position;
        pos.y += deltaY * t;
        transform.position = pos;
    }

    private bool GetCameraHeight(out float height)
    {
        Vector3 origin = transform.position;

        if(Physics.Raycast(origin, Vector3.down, out RaycastHit hit, RayLength, _terrainMask))
        {
            Debug.DrawLine(origin, hit.point, Color.green);

            height = transform.position.y - hit.point.y;
            return true;
        }

        height = 0f;
        return false;
    }

    private void HandleAngle()
    {
        if(Mouse.current == null)
            return;

        bool pressed = _inputSystem.Camera.Angle.ReadValue<float>() > 0.5f;
        Vector2 mousePos = Mouse.current.position.ReadValue();

        if (pressed && !_isChangingAngle)
        {
            _isChangingAngle = true;
            _angleDragStartMousePos = mousePos;
            _angleAtDragStart = _currentCameraAngle;
        }
        else if (!pressed) _isChangingAngle = false;

        if (!_isChangingAngle) return;

        float deltaY = mousePos.y - _angleDragStartMousePos.y;
        _currentCameraAngle = Mathf.Clamp(_angleAtDragStart + deltaY * _angleStep, _minCameraAngle, _maxCameraAngle);

        transform.rotation = Quaternion.Euler(_currentCameraAngle, transform.eulerAngles.y, 0f);
    }

    private static float NormalizePitch(float angle) => angle > 180f ? angle - 360f : angle;
}
