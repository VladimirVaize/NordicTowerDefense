public interface IPlacementRule
{
    PlacementError Check(PlacementContext context);
}
