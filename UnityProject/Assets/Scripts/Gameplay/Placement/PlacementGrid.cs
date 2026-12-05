using System.Collections.Generic;
using UnityEngine;

public class PlacementGrid : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float _cellSize = 1f;
    [SerializeField, Min(1)] private int _gizmoCells = 30;

    private readonly HashSet<Vector2Int> _occupied = new();

    public float CellSize => _cellSize;

    public Vector2Int WorldToCell(Vector3 world)
    {
        Vector3 local = world - transform.position;
        return new Vector2Int(Mathf.FloorToInt(local.x / _cellSize), Mathf.FloorToInt(local.z / _cellSize));
    }

    public Vector2Int GetOriginCell(Vector3 world, Vector2Int size)
    {
        Vector3 local = world - transform.position;
        return new Vector2Int(Mathf.RoundToInt(local.x / _cellSize - size.x * 0.5f), Mathf.RoundToInt(local.z / _cellSize - size.y * 0.5f));
    }

    public Vector2 GetFootprintWorldSize(Vector2Int size) => new Vector2(size.x, size.y) * _cellSize;

    public Vector3 GetFootprintCenter(Vector2Int origin, Vector2Int size)
    {
        Vector3 p = transform.position;
        return new Vector3(p.x + (origin.x + size.x * 0.5f) * _cellSize, 0f, p.z + (origin.y + size.y * 0.5f) * _cellSize);
    }

    public bool IsAreaFree(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
                if (_occupied.Contains(new Vector2Int(origin.x + x, origin.y + y)))
                    return false;

        return true;
    }

    public void Occupy(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
                _occupied.Add(new Vector2Int(origin.x + x, origin.y + y));
    }

    public void Release(Vector2Int origin, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
                _occupied.Remove(new Vector2Int(origin.x + x, origin.y + y));
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
        Vector3 p = transform.position;
        float lenght = _gizmoCells * _cellSize;

        for (int i = 0; i <= _gizmoCells; i++)
        {
            float offset = i * _cellSize;
            Gizmos.DrawLine(p + new Vector3(offset, 0, 0), p + new Vector3(offset, 0,lenght));
            Gizmos.DrawLine(p + new Vector3(0, 0, offset), p + new Vector3(lenght, 0, offset));
        }
    }
}