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
        Move();
        CameraZoom();

        float angleInput = _inputSystem.Camera.Angle.ReadValue<float>();

        //Добавить смену вертикального угла камеры
        //(float angleInput - Нажатие кнопки: 0-1,
        //float _maxCameraAngle, _minCameraAngle - Ограничение градуса камеры,
        //_angleSpep - Шаг смены градуса камеры,
        //_currentCameraAngle - Текущий градус камеры,
        //_startMousePosForChangeAngle - Точка с которой началось смена градуса для отслеживания направления - ПЕРЕИМЕНОВАТЬ!!!)
    }

    private void Move()
    {
        Vector2 moveInput = _inputSystem.Camera.Move.ReadValue<Vector2>();
        transform.Translate(new Vector3(moveInput.x, 0, moveInput.y) * Time.deltaTime * _currentSpeed, Space.World);

        float speedBoostInput = _inputSystem.Camera.SpeedBoost.ReadValue<float>();

        if (speedBoostInput > 0.2f)
            _currentSpeed = _maxSpeed;
        else
            _currentSpeed = _speed;

        //Добавить перемещение при косании курсора края экрана
        //(Vector2 _currentScreenResolution - Разрешение окна,
        //Vector2 _mousePosition - Текущяя позиция курсора)
    }

    private void CameraZoom()
    {
        Vector2 zoomInput = _inputSystem.Camera.Zoom.ReadValue<Vector2>();

        if (GetCameraHeight() < 0)
            return;

        if (_targetCameraHeight < _minCameraHeight)
            _targetCameraHeight = _minCameraHeight;

        if (_targetCameraHeight > _maxCameraHeight)
            _targetCameraHeight = _maxCameraHeight;

        float deltaY = _targetCameraHeight - GetCameraHeight();
        Vector3 cameraPosition = gameObject.transform.position;
        cameraPosition.y = Mathf.Lerp(cameraPosition.y, cameraPosition.y + deltaY, Time.deltaTime * 5);
        gameObject.transform.position = cameraPosition;

        if(zoomInput.y < 0)
        {
            _targetCameraHeight = Math.Min(_targetCameraHeight + _zoomStep, _maxCameraHeight);
        }
        else if(zoomInput.y > 0)
        {
            _targetCameraHeight = Math.Max(_targetCameraHeight - _zoomStep, _minCameraHeight); 
        }
    }

    private float GetCameraHeight()
    {
        Vector3 cameraPosition = gameObject.transform.position;
        Vector3 directionToBottom = Vector3.down.normalized;

        Ray ray = new Ray(cameraPosition, directionToBottom);
        RaycastHit hit;

        if(Physics.Raycast(ray, out hit, RayLength, _terrainMask))
        {
            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.green);

            float cameraHeight = cameraPosition.y - hit.point.y;
            return cameraHeight;
        }

        return -1;
    }

    private static float NormalizePitch(float angle) => angle > 180f ? angle - 360f : angle;
}
