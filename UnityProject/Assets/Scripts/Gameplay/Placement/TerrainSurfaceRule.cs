using UnityEngine;

public class TerrainSurfaceRule : IPlacementRule
{
    private readonly LayerMask _terrainMask;
    private readonly float _maxSlopeAangle;
    private readonly float _maxHeightDifference;
    private readonly float _sampleStep;
    private readonly float _rayHeight;

    public TerrainSurfaceRule(LayerMask terrainMask, float maxSlopeAngle, float maxHeightDifference, float sampleStep, float rayHeight)
    {
        _terrainMask = terrainMask;
        _maxSlopeAangle = maxSlopeAngle;
        _maxHeightDifference = maxHeightDifference;
        _sampleStep = Mathf.Max(0.1f, sampleStep);
        _rayHeight = rayHeight;
    }

    public PlacementError Check(PlacementContext context)
    {
        Vector2 size = context.FootprintWorldSize;
        Vector3 center = context.FootprintCenter;

        int stepsX = Mathf.Max(1, Mathf.CeilToInt(size.x / _sampleStep));
        int stepsZ = Mathf.Max(1, Mathf.CeilToInt(size.y / _sampleStep));

        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for(int ix = 0; ix <= stepsX; ix++)
        {
            for(int iz = 0; iz <= stepsZ; iz++)
            {
                float x = center.x - size.x * 0.5f + size.x * ix / stepsX;
                float z = center.z - size.y * 0.5f + size.y * iz / stepsZ;
                Vector3 origin = new Vector3(x, context.RayStartY + _rayHeight, z);

                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, _rayHeight * 2f, _terrainMask, QueryTriggerInteraction.Ignore))
                    return PlacementError.OutOfTerrain;

                if (Vector3.Angle(hit.normal, Vector3.up) > _maxSlopeAangle)
                    return PlacementError.TooSteep;

                minY = Mathf.Min(minY, hit.point.y);
                maxY = Mathf.Max(maxY, hit.point.y);
            }
        }

        if (maxY - minY > _maxHeightDifference)
            return PlacementError.Uneven;

        context.GroundY = maxY;
        return PlacementError.None;
    }
}
