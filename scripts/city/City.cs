using Godot;

namespace MovingCities;

/// <summary>The player's city. Forward is -Z and the origin is at ground level.</summary>
public partial class City : CharacterBody3D
{
    [Export] public CityDriving Driving { get; set; } = null!;

    /// <summary>Multiplies top speed in both directions, for example 0.2 when fuel is out.</summary>
    public float TopSpeedFactor { get; set; } = 1f;

    /// <summary>Speed along the city's heading in m/s. Negative in reverse.</summary>
    public float Speed { get; private set; }

    /// <summary>Current turn in degrees per second. Positive is to the left.</summary>
    public float TurnRate { get; private set; }

    private readonly float _gravity =
        (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        UpdateSpeed(Input.GetAxis("drive_back", "drive_forward"), dt);
        UpdateTurn(Input.GetAxis("steer_right", "steer_left"), dt);
        RotateY(Mathf.DegToRad(TurnRate) * dt);

        Vector3 forward = -GlobalBasis.Z;
        float fall = IsOnFloor() ? 0f : Velocity.Y - _gravity * dt;
        Velocity = forward * Speed + Vector3.Up * fall;
        MoveAndSlide();

        // Hitting a wall costs the speed it blocked, so the city does not push on at full speed.
        if (IsOnWall())
        {
            float moved = GetRealVelocity().Dot(forward);
            Speed = Speed >= 0f ? Mathf.Clamp(moved, 0f, Speed) : Mathf.Clamp(moved, Speed, 0f);
        }
    }

    private void UpdateSpeed(float drive, float dt)
    {
        float topSpeed = drive >= 0f ? Driving.MaxForwardSpeed : Driving.MaxReverseSpeed;
        float target = drive * topSpeed * TopSpeedFactor;

        bool braking = drive * Speed < 0f;
        bool speedingUp = !braking && Mathf.Abs(target) > Mathf.Abs(Speed);

        if (braking)
            Speed = Mathf.MoveToward(Speed, 0f, Driving.BrakeDeceleration * dt);
        else if (speedingUp)
            Speed = Mathf.MoveToward(Speed, target, Driving.Acceleration * dt);
        else
            Speed = Mathf.MoveToward(Speed, target, Driving.CoastDeceleration * dt);
    }

    private void UpdateTurn(float steer, float dt)
    {
        float speed = Mathf.Abs(Speed);
        float topSpeedShare = Mathf.Clamp(speed / Mathf.Max(Driving.MaxForwardSpeed, 0.01f), 0f, 1f);
        float rate = Mathf.Lerp(Driving.TurnRateAtLowSpeed, Driving.TurnRateAtTopSpeed, topSpeedShare);
        float grip = Mathf.Clamp(speed / Driving.FullTurnSpeed, 0f, 1f);

        TurnRate = Mathf.MoveToward(TurnRate, steer * rate * grip, Driving.TurnAcceleration * dt);
        // A stopped city must not keep turning on what is left of the last turn.
        TurnRate = Mathf.Clamp(TurnRate, -rate * grip, rate * grip);
    }
}
