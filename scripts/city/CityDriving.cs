using Godot;

namespace MovingCities;

/// <summary>
/// Every number that decides how the city drives. Edit data/city_driving.tres in the
/// Godot inspector to tune it; no code changes are needed.
/// </summary>
[GlobalClass]
public partial class CityDriving : Resource
{
    [ExportGroup("Speed (m/s)")]
    [Export(PropertyHint.Range, "0,60,0.5")] public float MaxForwardSpeed { get; set; } = 40f;
    [Export(PropertyHint.Range, "0,30,0.5")] public float MaxReverseSpeed { get; set; } = 16f;

    [ExportGroup("Acceleration (m/s per second)")]
    [Export(PropertyHint.Range, "0.1,20,0.1")] public float Acceleration { get; set; } = 10f;
    /// <summary>Slowdown when no drive key is held.</summary>
    [Export(PropertyHint.Range, "0.1,20,0.1")] public float CoastDeceleration { get; set; } = 8f;
    /// <summary>Slowdown when the key against the current direction is held.</summary>
    [Export(PropertyHint.Range, "0.1,20,0.1")] public float BrakeDeceleration { get; set; } = 16f;

    [ExportGroup("Hills")]
    /// <summary>Share of top speed lost per unit of slope: 2.6 means a 20 % climb costs 52 %.</summary>
    [Export(PropertyHint.Range, "0,8,0.1")] public float HillSlowdown { get; set; } = 2.6f;
    /// <summary>A climb never takes the city below this share of top speed.</summary>
    [Export(PropertyHint.Range, "0.05,1,0.05")] public float SlowestClimb { get; set; } = 0.3f;

    [ExportGroup("Turning (degrees per second)")]
    [Export(PropertyHint.Range, "0,90,0.5")] public float TurnRateAtLowSpeed { get; set; } = 50f;
    [Export(PropertyHint.Range, "0,90,0.5")] public float TurnRateAtTopSpeed { get; set; } = 32f;
    /// <summary>How fast the turn itself builds up and dies away.</summary>
    [Export(PropertyHint.Range, "0.5,180,0.5")] public float TurnAcceleration { get; set; } = 80f;
    /// <summary>Below this speed (m/s) turning fades out, so a parked city cannot spin.</summary>
    [Export(PropertyHint.Range, "0.1,20,0.1")] public float FullTurnSpeed { get; set; } = 3f;
}
