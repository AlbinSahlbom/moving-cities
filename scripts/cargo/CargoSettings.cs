using Godot;

namespace MovingCities;

/// <summary>All tunable numbers for scrap, fuel and the hold. Edit data/cargo/*.tres, not code.</summary>
[GlobalClass]
public partial class CargoSettings : Resource
{
    [Export] public int HoldCapacity { get; set; } = 100;
    [Export] public float FuelTankSize { get; set; } = 100f;
    [Export] public int StartScrap { get; set; } = 0;
    [Export] public float StartFuel { get; set; } = 60f;

    /// <summary>Off: only scrap uses the hold. On: each unit of fuel also takes one unit of hold space.</summary>
    [Export] public bool FuelUsesHold { get; set; } = false;

    /// <summary>Fuel used per metre driven. 0.02 means a full tank of 100 lasts 5000 m.</summary>
    [Export] public float FuelPerMetre { get; set; } = 0.02f;

    /// <summary>Share of top speed that is left when fuel is out.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float EmptyFuelSpeedFactor { get; set; } = 0.2f;
}
