using UnityEngine;

public abstract class Building<TLevel> : Building where TLevel : BuildingLevelData
{
    [SerializeField] private BuildingData<TLevel> _data;

    protected TLevel Stats => _data.levels[CurrentLevel - 1];

    public string DisplayName => _data != null ? _data.displayName : name;
    public override int MaxLevel => _data != null && _data.levels != null ? _data.levels.Length : 0;

    protected override BuildingLevelData GetLevelData(int level) => _data.levels[level - 1];

    protected override void OnDataBound(BuildingData data)
    {
        _data = data as BuildingData<TLevel>;

        if (_data == null)
            Debug.LogError($"{name}: данные '{data.name}' не подходят для {GetType().Name}.", this);
    }
}
