using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class BuildingPool : MonoBehaviour
{
    [SerializeField, Min(0)] private int _prewarmPerPrefab = 2;

    private readonly Dictionary<Building, Queue<Building>> _pools = new();

    // Использование: var tower = _pool.Get(_arrowTowerPrefab, position);
    public T Get<T>(T prefab, Vector3 position, Quaternion rotation = default) where T : Building
    {
        Queue<Building> queue = GetOrCreateQueue(prefab);
        Building building = queue.Count > 0 ? queue.Dequeue() : Create(prefab);

        if(rotation == default) rotation = Quaternion.identity;

        building.transform.SetPositionAndRotation(position, rotation);
        building.gameObject.SetActive(true);
        building.Initialize();

        return (T)building;
    }

    public void Return(Building building)
    {
        if(building.SourcePrefab == null || !_pools.TryGetValue(building.SourcePrefab, out var queue))
        {
            Debug.LogWarning($"{building.name} not from pool - destroing.");
            Destroy(building.gameObject);
            return;
        }

        building.ResetBuilding();
        building.gameObject.SetActive(false);
        building.transform.SetParent(transform);
        queue.Enqueue(building);
    }

    private Queue<Building> GetOrCreateQueue(Building prefab)
    {
        if(_pools.TryGetValue(prefab, out var queue)) return queue;

        queue = new Queue<Building>();
        _pools[prefab] = queue;

        for (int i = 0; i < _prewarmPerPrefab; i++)
            queue.Enqueue(Create(prefab));

        return queue;
    }

    private Building Create(Building prefab)
    {
        Building instance = Instantiate(prefab, transform);
        instance.SourcePrefab = prefab;
        instance.gameObject.SetActive(false);
        return instance;
    }
}
