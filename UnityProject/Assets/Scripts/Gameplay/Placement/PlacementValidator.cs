using System.Collections.Generic;

public class PlacementValidator
{
    private readonly List<IPlacementRule> _rules = new();

    public void AddRule(IPlacementRule rule) => _rules.Add(rule);

    public PlacementError Validate(PlacementContext context)
    {
        foreach(IPlacementRule rule in _rules)
        {
            PlacementError error = rule.Check(context);
            if(error != PlacementError.None)
                return error;
        }
        return PlacementError.None;
    }
}
