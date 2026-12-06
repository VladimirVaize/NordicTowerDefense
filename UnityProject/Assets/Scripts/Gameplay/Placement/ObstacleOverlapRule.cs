using UnityEngine;

public class ObstacleOverlapRule : IPlacementRule
{
    private const float HorizontalShrink = 0.2f;

    private readonly LayerMask _blockingMask;
    private readonly float _skin;

    public ObstacleOverlapRule(LayerMask blockingMask, float skin)
    {
        _blockingMask = blockingMask;
        _skin = Mathf.Max(0.01f, skin);
    }

    public PlacementError Check(PlacementContext context)
    {
        float boxHeight = Mathf.Max(0.01f, context.Data.height - _skin);

        Vector3 center = new Vector3(context.FootprintCenter.x, context.GroundY + _skin + boxHeight * 0.5f, context.FootprintCenter.z);

        Vector3 halfExtents = new Vector3(Mathf.Max(0.01f, context.FootprintWorldSize.x * 0.5f - HorizontalShrink), 
            boxHeight * 0.5f, 
            Mathf.Max(0.01f, context.FootprintWorldSize.y * 0.5f - HorizontalShrink));

        bool blocked = Physics.CheckBox(center, halfExtents, Quaternion.identity, _blockingMask, QueryTriggerInteraction.Ignore);

        return blocked ? PlacementError.Blocked : PlacementError.None;
    }
}
