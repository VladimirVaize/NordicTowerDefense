using System;
using UnityEngine;

[Serializable]
public class ArrowTowerLevel : BuildingLevelData
{
    public float damage;
    public float range;
    public float fireRate;
}

[CreateAssetMenu(menuName = "Building/Arrow Tower Data", fileName = "ArrowTowerData")]
public class ArrowTowerData : BuildingData<ArrowTowerLevel> { }
