using System;
using UnityEngine;

public enum ResourceType
{
    Wood = 0,
    Stone = 1,
    Coal = 2,
    Iron = 3,
    Gold = 4,
    Food = 5
}

[Serializable]
public class ResourceCost
{
    public ResourceType type;
    public int amount;
}
