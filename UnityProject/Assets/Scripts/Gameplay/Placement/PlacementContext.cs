using UnityEngine;

public class PlacementContext
{
    public BuildingData Data;
    public PlacementGrid Grid;

    public Vector2Int OriginCell;
    public Vector2Int Size;
    public Vector2 FootprintWorldSize;
    public Vector3 FootprintCenter;

    public float RayStartY;
    public float GroundY;
}
