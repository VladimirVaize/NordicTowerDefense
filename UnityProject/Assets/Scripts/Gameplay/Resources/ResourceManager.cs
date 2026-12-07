using System;
using System.Collections.Generic;
using UnityEngine;

public class ResourceManager : MonoBehaviour
{
    [SerializeField] private ResourceCost[] _startingResources;

    private readonly Dictionary<ResourceType, int> _amounts = new();

    public event Action<ResourceType, int> Changed;

    private void Awake()
    {
        if(_startingResources == null)
            return;

        foreach(ResourceCost start in _startingResources)
            _amounts[start.type] = Get(start.type) + start.amount;
    }

    public int Get(ResourceType type) => _amounts.TryGetValue(type, out int value) ? value : 0;

    public bool CanAfford(IReadOnlyList<ResourceCost> cost)
    {
        if (cost == null)
            return true;

        for (int i = 0; i < cost.Count; i++)
        {
            if (Get(cost[i].type) < cost[i].amount)
                return false;
        }
        return true;
    }

    public bool TrySpend(IReadOnlyList<ResourceCost> cost)
    {
        if (!CanAfford(cost))
            return false;

        if (cost != null)
        {
            for (int i = 0; i < cost.Count; i++)
                Set(cost[i].type, Get(cost[i].type) - cost[i].amount);
        }
        return true;
    }

    public void Add(ResourceType type, int amount) => Set(type, Get(type) + amount);

    public void Refund(IReadOnlyList<ResourceCost> cost)
    {
        if (cost == null)
            return;

        for (int i = 0; i < cost.Count; i++)
            Add(cost[i].type, cost[i].amount);
    }

    private void Set(ResourceType type, int value)
    {
        _amounts[type] = Mathf.Max(0, value);
        Changed?.Invoke(type, _amounts[type]);
    }
}
