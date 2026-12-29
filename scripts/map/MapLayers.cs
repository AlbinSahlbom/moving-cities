namespace MovingCities;

/// <summary>Physics layers used by the map and the town, as bit masks.</summary>
public static class MapLayers
{
    public const uint Ground = 1;
    public const uint Rocks = 2;
    public const uint Towns = 16; // layer 5. The city uses layer 3, pickups layer 4.

    // Rocks sit on both layers, so a body with Godot's default mask (layer 1) is stopped too.
    public const uint SolidObstacle = Ground | Rocks;
}
