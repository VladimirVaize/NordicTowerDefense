using System;
using System.Collections.Generic;
using UnityEngine;

public class PlacementSystem : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PlacementInput _input;
    [SerializeField] private PlacementGrid _grid;
    [SerializeField] private PlacementPreview _preview;
    [SerializeField] private BuildingPool _pool;
    [SerializeField] private ResourceManager _resources;

    [Header("Превью (необязательно)")]
    [SerializeField] private BuildingPreviewPool _buildingPreviews;
    [SerializeField] private PlacementGridOverlay _gridOverlay;

    [Header("Слои")]
    [SerializeField] private LayerMask _terrainMask;
    [SerializeField] private LayerMask _obstacleMask;

    [Header("Правила поверхности")]
    [SerializeField, Range(0, 45)] private float _maxSlopeAngle = 15f;
    [SerializeField, Min(0)] private float _maxHeightDifference = 0.3f;
    [SerializeField, Min(0.1f)] private float _sampleStep = 0.5f;
    [SerializeField, Min(1)] private float _rayHeight = 30f;
    [SerializeField, Min(0.01f)] private float _overlapSkin = 0.1f;

    [Header("Поведение")]
    [SerializeField] private bool _continuousPlacement = true;

    private readonly PlacementValidator _validator = new();
    private readonly PlacementContext _context = new();
    private readonly Dictionary<Building, PlacedRecord> _placed = new();

    private BuildingData _current;
    private GameObject _ghost;
    private Vector2Int _lastCell;
    private bool _hasLastCell;
    private bool _dirty;
    private Vector3 _placePosition;
    private int _rotationSteps;
    private Quaternion _placeRotation = Quaternion.identity;
    private PlacementError _status = PlacementError.NoTarget;

    public bool IsPlacing => _current != null;
    public PlacementError Status => _status;

    public event Action<BuildingData> PlacementStarted;
    public event Action PlacementStopped;
    public event Action<PlacementError> StatusChanged;
    public event Action<Building> Placed;

    private readonly struct PlacedRecord
    {
        public readonly Vector2Int Origin;
        public readonly Vector2Int Size;

        public PlacedRecord(Vector2Int origin, Vector2Int size)
        {
            Origin = origin;
            Size = size;
        }
    }

    private void Awake()
    {
        if (_input == null || _grid == null || _preview == null || _pool == null || _resources == null)
        {
            Debug.LogError("PlacementSystem: не назначены ссылки в инспекторе.", this);
            enabled = false;
            return;
        }

        _validator.AddRule(new GridOccupancyRule());
        _validator.AddRule(new TerrainSurfaceRule(_terrainMask, _maxSlopeAngle, _maxHeightDifference,
                                                  _sampleStep, _rayHeight));
        _validator.AddRule(new ObstacleOverlapRule(_terrainMask.value | _obstacleMask.value, _overlapSkin));

        if (_gridOverlay != null)
            _gridOverlay.Configure(_grid, _terrainMask);
    }

    private void OnEnable()
    {
        if (_resources != null)
            _resources.Changed += OnResourcesChanged;
    }

    private void OnDisable()
    {
        if (_resources != null)
            _resources.Changed -= OnResourcesChanged;
    }

    private void Start()
    {
        HidePreviews();
    }

    public void AddRule(IPlacementRule rule) => _validator.AddRule(rule);

    public void Prepare(BuildingData data)
    {
        if (_buildingPreviews != null)
            _buildingPreviews.Prewarm(data);
    }

    public void StartPlacement(BuildingData data)
    {
        if (!enabled)
            return;

        if (data == null || data.prefab == null)
        {
            Debug.LogError("PlacementSystem: у BuildingData не задан prefab.");
            return;
        }

        HidePreviews();
        ReleaseGhost();

        _rotationSteps = 0;
        _current = data;
        _ghost = _buildingPreviews != null ? _buildingPreviews.Acquire(data) : null;
        _hasLastCell = false;
        _dirty = true;
        SetStatus(PlacementError.NoTarget);

        PlacementStarted?.Invoke(data);
    }

    public void RotateClockwise()
    {
        if (_current == null)
            return;

        _rotationSteps = (_rotationSteps + 1) % 4;
        _dirty = true;
    }

    public void StopPlacement()
    {
        if (_current == null)
            return;

        HidePreviews();
        ReleaseGhost();

        _current = null;
        SetStatus(PlacementError.NoTarget);
        PlacementStopped?.Invoke();
    }

    public void Remove(Building building)
    {
        if (!_placed.Remove(building, out PlacedRecord record))
            return;

        _grid.Release(record.Origin, record.Size);
        _pool.Return(building);
        _dirty = true;
    }

    private void Update()
    {
        if (_current == null)
            return;

        if (_input.CancelPressed)
        {
            StopPlacement();
            return;
        }

        if (_input.RotatePressed)
            RotateClockwise();

        if (_input.IsPointerOverUI)
        {
            HidePreviews();
            _hasLastCell = false;
            SetStatus(PlacementError.NoTarget);
            return;
        }

        if (!_input.TryGetCursorPoint(_terrainMask, out Vector3 cursor))
        {
            HidePreviews();
            _hasLastCell = false;
            SetStatus(PlacementError.NoTarget);
            return;
        }

        Evaluate(cursor, force: false);

        if (_input.ConfirmPressed)
            TryPlace(cursor);
    }

    private void Evaluate(Vector3 cursor, bool force)
    {
        Vector2Int size = _rotationSteps % 2 == 0
            ? _current.size
            : new Vector2Int(_current.size.y, _current.size.x);

        _placeRotation = Quaternion.Euler(0f, _rotationSteps * 90f, 0f);

        Vector2Int cell = _grid.GetOriginCell(cursor, size);

        if (!force && !_dirty && _hasLastCell && cell == _lastCell)
            return;

        _lastCell = cell;
        _hasLastCell = true;
        _dirty = false;

        _context.Data = _current;
        _context.Grid = _grid;
        _context.OriginCell = cell;
        _context.Size = size;
        _context.FootprintWorldSize = _grid.GetFootprintWorldSize(size);
        _context.FootprintCenter = _grid.GetFootprintCenter(cell, size);
        _context.RayStartY = cursor.y;
        _context.GroundY = cursor.y;

        PlacementError error = _validator.Validate(_context);

        if (error == PlacementError.None && !_resources.CanAfford(_current.buildCost))
            error = PlacementError.NotEnoughResources;

        _placePosition = new Vector3(_context.FootprintCenter.x, _context.GroundY, _context.FootprintCenter.z);

        _preview.Show(_placePosition + Vector3.up * 0.05f, _context.FootprintWorldSize, error == PlacementError.None);

        SetGhost(error == PlacementError.None || error == PlacementError.NotEnoughResources);

        if (_gridOverlay != null)
            _gridOverlay.Show(_context.FootprintCenter, cursor.y);

        SetStatus(error);
    }

    private void TryPlace(Vector3 cursor)
    {
        Evaluate(cursor, force: true);

        if (_status != PlacementError.None)
            return;

        if (!_resources.TrySpend(_current.buildCost))
        {
            SetStatus(PlacementError.NotEnoughResources);
            return;
        }

        Building building = _pool.Get(_current, _placePosition, _placeRotation);

        _grid.Occupy(_context.OriginCell, _context.Size);
        _placed[building] = new PlacedRecord(_context.OriginCell, _context.Size);
        _dirty = true;

        SetGhost(false);

        Placed?.Invoke(building);

        if (!_continuousPlacement)
            StopPlacement();
    }

    private void SetGhost(bool visible)
    {
        if (_ghost == null)
            return;

        if (visible)
            _ghost.transform.SetPositionAndRotation(_placePosition, _placeRotation);

        if (_ghost.activeSelf != visible)
            _ghost.SetActive(visible);
    }

    private void ReleaseGhost()
    {
        if (_ghost == null)
            return;

        _buildingPreviews.Release(_ghost);
        _ghost = null;
    }

    private void HidePreviews()
    {
        _preview.Hide();
        SetGhost(false);

        if (_gridOverlay != null)
            _gridOverlay.Hide();
    }

    private void OnResourcesChanged(ResourceType type, int amount) => _dirty = true;

    private void SetStatus(PlacementError status)
    {
        if (_status == status)
            return;

        _status = status;
        StatusChanged?.Invoke(status);
    }
}