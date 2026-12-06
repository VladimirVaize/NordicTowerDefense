public class GridOccupancyRule : IPlacementRule
{
    public PlacementError Check(PlacementContext context)
    {
        return context.Grid.IsAreaFree(context.OriginCell, context.Size) ? PlacementError.None : PlacementError.CellOccupied;
    }
}
