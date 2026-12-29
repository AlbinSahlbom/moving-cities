using Godot;

namespace MovingCities;

/// <summary>
/// Child of the city. Measures how far the city really moved each physics frame,
/// burns fuel for that distance and reports the speed. Slows the city when fuel is out.
/// </summary>
[GlobalClass]
public partial class DriveMeter : Node
{
    [Signal] public delegate void SpeedChangedEventHandler(float metresPerSecond);

    // Below this the city counts as parked, so physics jitter burns nothing.
    private const float ParkedSpeed = 0.01f;

    public float Speed { get; private set; }

    private City _city = null!;
    private Cargo? _cargo;
    private Vector3 _lastPosition;

    public override void _Ready()
    {
        _city = GetParent<City>();
        _cargo = Cargo.FindOn(_city);
        _lastPosition = _city.GlobalPosition;
        if (_cargo == null)
        {
            GD.PushError("DriveMeter needs a Cargo node beside it.");
            return;
        }
        _cargo.Changed += LimitTopSpeed;
        LimitTopSpeed();
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector3 moved = _city.GlobalPosition - _lastPosition;
        _lastPosition = _city.GlobalPosition;
        moved.Y = 0f; // Settling onto the ground is not driving.

        float distance = moved.Length();
        float speed = distance / (float)delta;
        if (speed < ParkedSpeed) { distance = 0f; speed = 0f; }

        if (!Mathf.IsEqualApprox(speed, Speed))
        {
            Speed = speed;
            EmitSignal(SignalName.SpeedChanged, speed);
        }
        _cargo?.BurnFuel(distance * _cargo.Settings.FuelPerMetre);
    }

    private void LimitTopSpeed() => _city.TopSpeedFactor = _cargo!.TopSpeedFactor;

    /// <summary>Call after teleporting the city, so the jump does not burn fuel.</summary>
    public void ResetPosition() => _lastPosition = _city.GlobalPosition;

    public static DriveMeter? FindOn(Node owner)
    {
        foreach (Node child in owner.GetChildren())
            if (child is DriveMeter meter) return meter;
        return null;
    }
}
