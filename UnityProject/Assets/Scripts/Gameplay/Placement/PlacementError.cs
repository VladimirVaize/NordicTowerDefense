public enum PlacementError
{
    None,
    NoTarget,
    CellOccupied,
    OutOfTerrain,
    TooSteep,
    Uneven,
    Blocked,
    InFog,
    NotEnoughResources
}

public static class PlacementErrorExtensions
{
    public static string ToMessage(this PlacementError error) => error switch
    {
        PlacementError.None => "",
        PlacementError.NoTarget => "",
        PlacementError.CellOccupied => "Место занято",
        PlacementError.OutOfTerrain => "Нужна поверхность под всей постройкой",
        PlacementError.TooSteep => "Слишком крутой склон",
        PlacementError.Uneven => "Поверхность неровная",
        PlacementError.Blocked => "Мешает другой объект",
        PlacementError.InFog => "Нельзя строить в тумане",
        PlacementError.NotEnoughResources => "Не хватает ресурсов",
        _ => ""
    };
}
