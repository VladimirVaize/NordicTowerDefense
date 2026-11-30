using System;
using UnityEngine;

[Serializable]
public class BuildingLevelData
{
    public GameObject modelPrefab;
    public int upgradeCost;
    public float upgradeTime;
    public int maxHealth;
}

public abstract class BuildingData : ScriptableObject
{
    public string displayName;
    public Sprite icon;
}

public abstract class BuildingData<TLevel> : BuildingData where TLevel : BuildingLevelData
{
    public TLevel[] levels;
}
