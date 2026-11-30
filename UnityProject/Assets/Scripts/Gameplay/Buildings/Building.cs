using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Building : MonoBehaviour, IUpgradable
{
    [SerializeField] private Transform _modelRoot;

    private readonly Dictionary<int, GameObject> _models = new();
    private GameObject _activeModel;
    private Coroutine _upgradeRoutine;

    public Building SourcePrefab {  get; internal set; }

    public int CurrentLevel { get; private set; }
    public BuildingState CurrentState { get; private set; } = BuildingState.NotExist;
    public abstract int MaxLevel { get; }
    public bool CanUpgrade => CurrentState == BuildingState.Normal && CurrentLevel < MaxLevel;

    public BuildingLevelData NextLevelData => CurrentLevel < MaxLevel ? GetLevelData(CurrentLevel + 1) : null;

    public event Action<BuildingState> StateChanged;
    public event Action<int> LevelChanged;

    protected abstract BuildingLevelData GetLevelData(int level);
    protected virtual void OnLevelApplied(int level) { }

    public void Initialize()
    {
        CurrentLevel = 1;
        ApplyLevel(CurrentLevel);
        SetState(BuildingState.Normal);
    }

    public void Upgrade()
    {
        if (!CanUpgrade) return;

        _upgradeRoutine = StartCoroutine(UpgradeRoutine(NextLevelData.upgradeTime));
    }

    public void ResetBuilding()
    {
        if(_upgradeRoutine != null)
        {
            StopCoroutine(_upgradeRoutine);
            _upgradeRoutine = null;
        }

        SetState(BuildingState.NotExist);
    }

    private IEnumerator UpgradeRoutine(float time)
    {
        SetState(BuildingState.Upgrading);

        if(time > 0f)
            yield return new WaitForSeconds(time);

        CurrentLevel++;
        ApplyLevel(CurrentLevel);
        _upgradeRoutine = null;
        SetState(BuildingState.Normal);
    }

    private void ApplyLevel(int level)
    {
        if(_activeModel != null) _activeModel.SetActive(false);

        if(!_models.TryGetValue(level, out GameObject model))
        {
            GameObject prefab = GetLevelData(level).modelPrefab;
            model = Instantiate(prefab, _modelRoot);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            _models[level] = model;
        }

        model.SetActive(true);
        _activeModel = model;

        OnLevelApplied(level);
        LevelChanged?.Invoke(level);
    }

    private void SetState(BuildingState state)
    {
        CurrentState = state;
        StateChanged?.Invoke(state);
    }
}
