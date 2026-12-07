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

    public BuildingData Data { get; private set; }

    public int CurrentLevel { get; private set; }
    public BuildingState CurrentState { get; private set; } = BuildingState.NotExist;
    public abstract int MaxLevel { get; }
    public bool CanUpgrade => CurrentState == BuildingState.Normal && CurrentLevel < MaxLevel;

    public BuildingLevelData NextLevelData => CurrentLevel < MaxLevel ? GetLevelData(CurrentLevel + 1) : null;

    public event Action<BuildingState> StateChanged;
    public event Action<int> LevelChanged;

    protected abstract BuildingLevelData GetLevelData(int level);
    protected virtual void OnDataBound(BuildingData data) { }
    protected virtual void OnLevelApplied(int level) { }

    public void Bind(BuildingData data)
    {
        Data = data;
        OnDataBound(data);
    }

    public void Initialize()
    {
        if (Data == null || MaxLevel == 0)
        {
            Debug.LogError($"{name}: нет данных или не заполнен список levels.", this);
            return;
        }

        CurrentLevel = 1;
        ApplyLevel(CurrentLevel);
        SetState(BuildingState.Normal);
    }

    public void Upgrade()
    {
        if (!CanUpgrade)
            return;

        _upgradeRoutine = StartCoroutine(UpgradeRoutine(NextLevelData.upgradeTime));
    }

    public void ResetBuilding()
    {
        if (_upgradeRoutine != null)
        {
            StopCoroutine(_upgradeRoutine);
            _upgradeRoutine = null;
        }
        SetState(BuildingState.NotExist);
    }

    private IEnumerator UpgradeRoutine(float time)
    {
        SetState(BuildingState.Upgrading);

        if (time > 0f)
            yield return new WaitForSeconds(time);

        CurrentLevel++;
        ApplyLevel(CurrentLevel);
        _upgradeRoutine = null;
        SetState(BuildingState.Normal);
    }

    private void ApplyLevel(int level)
    {
        if (_activeModel != null)
        {
            _activeModel.SetActive(false);
            _activeModel = null;
        }

        if (!_models.TryGetValue(level, out GameObject model))
        {
            GameObject prefab = GetLevelData(level).modelPrefab;

            if (prefab != null)
            {
                Transform parent = _modelRoot != null ? _modelRoot : transform;
                model = Instantiate(prefab, parent);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                _models[level] = model;

#if UNITY_EDITOR
                if (model.GetComponentInChildren<Collider>() != null)
                    Debug.LogWarning($"{name}: модель уровня {level} содержит коллайдер. " +
                                     "Коллайдер должен быть один, на корне здания.", model);
#endif
            }
            else
            {
                Debug.LogWarning($"{name}: у уровня {level} не задан modelPrefab.", this);
            }
        }

        if (model != null)
        {
            model.SetActive(true);
            _activeModel = model;
        }

        OnLevelApplied(level);
        LevelChanged?.Invoke(level);
    }

    private void SetState(BuildingState state)
    {
        CurrentState = state;
        StateChanged?.Invoke(state);
    }
}