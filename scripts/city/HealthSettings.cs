using Godot;

namespace MovingCities;

/// <summary>All tunable numbers for city health and damage. Edit data/city_health.tres, not code.</summary>
[GlobalClass]
public partial class HealthSettings : Resource
{
    [Export] public float MaxHealth { get; set; } = 100f;

    /// <summary>Hitting a rock at this speed (m/s) or slower costs nothing.</summary>
    [Export(PropertyHint.Range, "0,40,0.5")] public float SafeImpactSpeed { get; set; } = 10f;

    /// <summary>Health lost for each m/s above the safe speed. 1.3 means a head-on hit at 40 m/s costs 39.</summary>
    [Export(PropertyHint.Range, "0,10,0.1")] public float DamagePerSpeed { get; set; } = 1.3f;

    /// <summary>The city must be clear of rocks this long (seconds) before the next touch counts as a new hit.</summary>
    [Export(PropertyHint.Range, "0,5,0.1")] public float NewHitDelay { get; set; } = 0.5f;
}
