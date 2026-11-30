public interface IUpgradable
{
    int CurrentLevel { get; }
    int MaxLevel { get; }
    bool CanUpgrade { get; }
    BuildingState CurrentState { get; }

    void Upgrade();
}