using System;
using UnityEngine;

[Serializable]
public class BuildingLevelData
{
    public GameObject modelPrefab;
    public ResourceCost[] upgradeCost;
    public float upgradeTime;
    public int maxHealth;
}

public abstract class BuildingData : ScriptableObject
{
    [Header("Base")]
    public string displayName;
    public Sprite icon;
    public Building prefab;

    [Header("Placement")]
    public Vector2Int size = Vector2Int.one;
    [Min(0.1f)] public float health = 2f;
    public ResourceCost[] buildCost;
}

public abstract class BuildingData<TLevel> : BuildingData where TLevel : BuildingLevelData
{
    public TLevel[] levels;
}
