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


}
