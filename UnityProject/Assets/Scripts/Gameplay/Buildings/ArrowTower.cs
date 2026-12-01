using UnityEngine;

public class ArrowTower : Building<ArrowTowerLevel>
{
    private float _range;
    private float _damage;
    private float _fireRate;

    protected override void OnLevelApplied(int level)
    {
        _range = Stats.range;
        _damage = Stats.damage;
        _fireRate = Stats.fireRate;
    }

    // Ниже только поведение башни!!!
}
