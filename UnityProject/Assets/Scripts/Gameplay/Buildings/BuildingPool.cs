using System.Collections.Generic;
using UnityEngine;

public class BuildingPool : MonoBehaviour
{
    [SerializeField, Min(0)] private int _prewarmPerType = 2;

    private readonly Dictionary<BuildingData, Queue<Building>> _pools = new();

    public Building Get(BuildingData data, Vector3 position) => Get(data, position, Quaternion.identity);

    public Building Get(BuildingData data, Vector3 position, Quaternion rotation)
    {
        if (data == null || data.prefab == null)
        {
            Debug.LogError("BuildingPool: у BuildingData не задан prefab.", this);
            return null;
        }

        Queue<Building> queue = GetOrCreateQueue(data);
        Building building = queue.Count > 0 ? queue.Dequeue() : Create(data);

        building.transform.SetPositionAndRotation(position, rotation);
        building.gameObject.SetActive(true);
        building.Initialize();

        return building;
    }

    public void Return(Building building)
    {
        if (building.Data == null || !_pools.TryGetValue(building.Data, out Queue<Building> queue))
        {
            Debug.LogWarning($"{building.name}: не из пула, уничтожаю.");
            Destroy(building.gameObject);
            return;
        }

        building.ResetBuilding();
        building.gameObject.SetActive(false);
        building.transform.SetParent(transform);
        queue.Enqueue(building);
    }

    private Queue<Building> GetOrCreateQueue(BuildingData data)
    {
        if (_pools.TryGetValue(data, out Queue<Building> queue))
            return queue;

        queue = new Queue<Building>();
        _pools[data] = queue;

        for (int i = 0; i < _prewarmPerType; i++)
            queue.Enqueue(Create(data));

        return queue;
    }

    private Building Create(BuildingData data)
    {
        Building instance = Instantiate(data.prefab, transform);
        instance.Bind(data);
        instance.gameObject.SetActive(false);
        return instance;
    }
}