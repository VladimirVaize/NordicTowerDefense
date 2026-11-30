using UnityEngine;

public abstract class Building<TLevel> : Building where TLevel : BuildingLevelData
{
    [SerializeField] private BuildingData<TLevel> _data;

    protected TLevel Stats => _data.levels[CurrentLevel - 1];

    public string DisplayName => _data.displayName;
    public override int MaxLevel => _data.levels.Length;

    protected override BuildingLevelData GetLevelData(int level) => _data.levels[level - 1];
}
