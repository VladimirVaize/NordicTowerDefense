using System;
using System.Collections.Generic;
using UnityEngine;

public class PlacementSystem : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private PlacementInput _input;
    [SerializeField] private PlacementGrid _grid;
    [SerializeField] private PlacementPreview _preview;
    [SerializeField] private BuildingPool _pool;
    [SerializeField] private ResourceManager _resources;
    [SerializeField] private GameObject _gridVisualization;

    [Header("Layers")]
    [SerializeField] private LayerMask _terrainMask;
    [SerializeField] private LayerMask _obstacleMask;

    [Header("Surface rules")]
    [SerializeField, Range(0, 45)] private float _maxSlopeAngle = 15f;
    [SerializeField, Min(0)] private float _maxHeightDifference = 0.3f;
    [SerializeField, Min(0.1f)] private float _sampleStep = 0.5f;
    [SerializeField, Min(1)] private float _rayHeight = 30f;
    [SerializeField, Min(0.01f)] private float _overlapSkin = 0.1f;

    [Header("Behaviour")]
    [SerializeField] private bool _continuousPlacement = true;

    private readonly PlacementValidator _validator = new();
    private readonly PlacementContext _context = new();
    private readonly Dictionary<Building, PlacedRecord> _placed = new();

    private BuildingData _current;
    private Vector2Int _lastCell;
    private bool _hasLastCell;
    private bool _dirty;
    private Vector3 _placePosition;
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
        if(_input == null || _grid == null || _preview == null || _pool == null || _resources == null)
        {
            Debug.LogError("PlacementSystem: No assigned links in the inspector.", this);
            enabled = false;
            return;
        }

        _validator.AddRule(new GridOccupancyRule());
        _validator.AddRule(new TerrainSurfaceRule(_terrainMask, _maxSlopeAngle, _maxHeightDifference, _sampleStep, _rayHeight));
        _validator.AddRule(new ObstacleOverlapRule(_terrainMask.value | _obstacleMask.value, _overlapSkin));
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
        _preview.Hide();
        SetGridVisible(false);
    }

    public void AddRule(IPlacementRule rule) => _validator.AddRule(rule);

    public void StartPlacement(BuildingData data)
    {
        if (!enabled)
            return;

        if(data == null || data.data.prefab == null)
        {
            Debug.LogError("PlacementSystem: BuildingData don't have prefab");
            return;
        }

        _current = data;
        _hasLastCell = false;
        _dirty = true;
        SetGridVisible(true);
        PlacementStarted?.Invoke(data);
    }

    public void StopPlacement()
    {
        if (_current == null)
            return;

        _current = null;
        _preview.Hide();
        SetGridVisible(false);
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

    public void Update()
    {
        if (_current == null)
            return;

        if (_input.CancelPressed)
        {
            StopPlacement();
            return;
        }

        if (_input.IsPointerOverUI)
        {
            _preview.Hide();
            _hasLastCell = false;
            return;
        }

        if(!_input.TryGetCursorPoint(_terrainMask, out Vector3 cursor))
        {
            _preview.Hide();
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
        Vector2Int size = _current.size;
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

        _placePosition = new Vector3(_context.FootprintCenter.x, _context.Ground.Y, _context.FootprintCenter.z);

        _preview.Show(_placePosition + Vector3.up * 0.05f, _context.FootprintWorldSize, error == PlacementError.None);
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

        Building building = _pool.Get(_current, _placePosition);

        _grid.Occupy(_context.OriginCell, _context.Size);
        _placed[building] = new PlacedRecord(_context.OriginCell, _context.Size);
        _dirty = true;

        Placed?.Invoke(building);

        if (!_continuousPlacement)
            StopPlacement();
    }

    private void OnResourcesChanged(ResourceType type, int amount) => _dirty = true;

    private void SetStatus(PlacementError status)
    {
        if (_status == status)
            return;

        _status = status;
        StatusChanged?.Invoke(status);
    }

    private void SetGridVisible(bool visible)
    {
        if(_gridVisualization != null)
            _gridVisualization.SetActive(visible);
    }
}
