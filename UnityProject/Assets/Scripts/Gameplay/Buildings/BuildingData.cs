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
    [Header("Общее")]
    public string displayName;
    public Sprite icon;
    public Building prefab;

    [Header("Размещение")]
    public Vector2Int size = Vector2Int.one;
    [Min(0.1f)] public float height = 2f;
    public ResourceCost[] buildCost;

    public abstract GameObject PreviewModelPrefab { get; }
}

public abstract class BuildingData<TLevel> : BuildingData where TLevel : BuildingLevelData
{
    public TLevel[] levels;

    public override GameObject PreviewModelPrefab =>
        levels != null && levels.Length > 0 ? levels[0].modelPrefab : null;
}