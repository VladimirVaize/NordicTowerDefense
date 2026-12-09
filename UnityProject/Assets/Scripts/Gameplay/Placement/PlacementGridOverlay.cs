using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PlacementGridOverlay : MonoBehaviour
{
    [Header("Область")]
    [SerializeField, Min(1f)] private float _radius = 10f;
    [SerializeField, Min(0f)] private float _fadeStartRadius = 5f;

    [Header("Линии")]
    [SerializeField] private Color _lineColor = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField, Min(0.005f)] private float _lineWidth = 0.06f;
    [SerializeField, Min(0f)] private float _heightOffset = 0.03f;
    [SerializeField, Range(1, 4)] private int _segmentsPerCell = 2;
    [SerializeField, Min(1f)] private float _rayHeight = 30f;

    private readonly List<Vector3> _vertices = new();
    private readonly List<Color> _colors = new();
    private readonly List<int> _triangles = new();

    private PlacementGrid _grid;
    private LayerMask _terrainMask;
    private Mesh _mesh;
    private MeshRenderer _renderer;
    private float[] _heights = new float[0];
    private Vector2 _lastCenter;
    private bool _built;

    public void Configure(PlacementGrid grid, LayerMask terrainMask)
    {
        _grid = grid;
        _terrainMask = terrainMask;
        _built = false;
        EnsureInit();
    }

    public void Show(Vector3 center, float referenceY)
    {
        if (_grid == null)
            return;

        EnsureInit();
        Rebuild(center, referenceY);
        _renderer.enabled = true;
    }

    public void Hide()
    {
        EnsureInit();
        _renderer.enabled = false;
    }

    private void OnValidate()
    {
        _fadeStartRadius = Mathf.Min(_fadeStartRadius, _radius);
        _built = false;
    }

    private void OnDestroy()
    {
        if (_mesh != null)
            Destroy(_mesh);
    }

    private void EnsureInit()
    {
        if (_mesh != null)
            return;

        _mesh = new Mesh { name = "PlacementGridOverlay", indexFormat = IndexFormat.UInt32 };
        _mesh.MarkDynamic();

        GetComponent<MeshFilter>().sharedMesh = _mesh;

        _renderer = GetComponent<MeshRenderer>();
        _renderer.shadowCastingMode = ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        _renderer.enabled = false;

        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;
    }

    private void Rebuild(Vector3 center, float referenceY)
    {
        Vector2 center2D = new Vector2(center.x, center.z);

        if (_built && (center2D - _lastCenter).sqrMagnitude < 0.0001f)
            return;

        _built = true;
        _lastCenter = center2D;

        float cell = _grid.CellSize;
        Vector3 origin = _grid.transform.position;

        int iMin = Mathf.FloorToInt((center.x - _radius - origin.x) / cell);
        int iMax = Mathf.CeilToInt((center.x + _radius - origin.x) / cell);
        int jMin = Mathf.FloorToInt((center.z - _radius - origin.z) / cell);
        int jMax = Mathf.CeilToInt((center.z + _radius - origin.z) / cell);

        int countI = iMax - iMin + 1;
        int countJ = jMax - jMin + 1;

        if (_heights.Length < countI * countJ)
            _heights = new float[countI * countJ];

        float reach = _radius + cell;
        for (int i = 0; i < countI; i++)
        {
            for (int j = 0; j < countJ; j++)
            {
                float x = origin.x + (iMin + i) * cell;
                float z = origin.z + (jMin + j) * cell;

                _heights[i * countJ + j] = Distance(x, z, center2D) <= reach
                    ? SampleHeight(x, z, referenceY)
                    : float.NaN;
            }
        }

        _vertices.Clear();
        _colors.Clear();
        _triangles.Clear();

        for (int i = 0; i < countI; i++)
        {
            float x = origin.x + (iMin + i) * cell;

            for (int j = 0; j < countJ - 1; j++)
            {
                float h0 = _heights[i * countJ + j];
                float h1 = _heights[i * countJ + j + 1];
                if (float.IsNaN(h0) || float.IsNaN(h1))
                    continue;

                float z0 = origin.z + (jMin + j) * cell;
                AddSegments(new Vector3(x, h0, z0), new Vector3(x, h1, z0 + cell), center2D);
            }
        }

        for (int j = 0; j < countJ; j++)
        {
            float z = origin.z + (jMin + j) * cell;

            for (int i = 0; i < countI - 1; i++)
            {
                float h0 = _heights[i * countJ + j];
                float h1 = _heights[(i + 1) * countJ + j];
                if (float.IsNaN(h0) || float.IsNaN(h1))
                    continue;

                float x0 = origin.x + (iMin + i) * cell;
                AddSegments(new Vector3(x0, h0, z), new Vector3(x0 + cell, h1, z), center2D);
            }
        }

        _mesh.Clear();
        _mesh.SetVertices(_vertices);
        _mesh.SetColors(_colors);
        _mesh.SetTriangles(_triangles, 0, true);
    }

    private float SampleHeight(float x, float z, float referenceY)
    {
        Vector3 start = new Vector3(x, referenceY + _rayHeight, z);

        if (Physics.Raycast(start, Vector3.down, out RaycastHit hit, _rayHeight * 2f,
                            _terrainMask, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        return float.NaN;
    }

    private void AddSegments(Vector3 start, Vector3 end, Vector2 center2D)
    {
        for (int s = 0; s < _segmentsPerCell; s++)
        {
            Vector3 p0 = Vector3.Lerp(start, end, (float)s / _segmentsPerCell);
            Vector3 p1 = Vector3.Lerp(start, end, (float)(s + 1) / _segmentsPerCell);

            float a0 = Fade(Distance(p0.x, p0.z, center2D));
            float a1 = Fade(Distance(p1.x, p1.z, center2D));

            if (a0 <= 0f && a1 <= 0f)
                continue;

            AddRibbon(p0, a0, p1, a1);
        }
    }

    private void AddRibbon(Vector3 p0, float a0, Vector3 p1, float a1)
    {
        Vector3 direction = new Vector3(p1.x - p0.x, 0f, p1.z - p0.z);
        if (direction.sqrMagnitude < 1e-8f)
            return;

        direction.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, direction) * (_lineWidth * 0.5f);
        Vector3 lift = Vector3.up * _heightOffset;

        int b = _vertices.Count;

        _vertices.Add(p0 - side + lift);
        _vertices.Add(p0 + side + lift);
        _vertices.Add(p1 - side + lift);
        _vertices.Add(p1 + side + lift);

        Color c0 = _lineColor;
        c0.a *= a0;
        Color c1 = _lineColor;
        c1.a *= a1;

        _colors.Add(c0);
        _colors.Add(c0);
        _colors.Add(c1);
        _colors.Add(c1);

        _triangles.Add(b);
        _triangles.Add(b + 2);
        _triangles.Add(b + 3);

        _triangles.Add(b);
        _triangles.Add(b + 3);
        _triangles.Add(b + 1);
    }

    private float Fade(float distance)
    {
        if (distance <= _fadeStartRadius)
            return 1f;

        if (distance >= _radius)
            return 0f;

        float t = (distance - _fadeStartRadius) / (_radius - _fadeStartRadius);
        return 1f - t * t * (3f - 2f * t);
    }

    private static float Distance(float x, float z, Vector2 center)
    {
        float dx = x - center.x;
        float dz = z - center.y;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}