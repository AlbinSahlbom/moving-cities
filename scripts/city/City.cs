using Godot;

namespace MovingCities;

/// <summary>The player's city. Forward is -Z and the origin is at ground level.</summary>
public partial class City : CharacterBody3D
{
    /// <summary>
    /// Sent on every physics frame that the city pushes against a rock, with the speed in m/s straight into it.
    /// </summary>
    [Signal] public delegate void TouchedRockEventHandler(float impactSpeed);

    [Export] public CityDriving Driving { get; set; } = null!;

    /// <summary>Multiplies top speed in both directions, for example 0.2 when fuel is out.</summary>
    public float TopSpeedFactor { get; set; } = 1f;

    /// <summary>Speed along the city's heading in m/s. Negative in reverse.</summary>
    public float Speed { get; private set; }

    /// <summary>Current turn in degrees per second. Positive is to the left.</summary>
    public float TurnRate { get; private set; }

    /// <summary>Share of top speed left by the slope under the city. 1 on level ground and downhill.</summary>
    public float HillFactor { get; private set; } = 1f;

    private Node3D _model = null!;

    private readonly float _gravity =
        (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

    public override void _Ready()
    {
        _model = GetNode<Node3D>("Model");
        if (Terrain.Current == null) return;
        // On the map the height function carries the city, so it must not also collide with the ground.
        SetCollisionMaskValue(1, false);
        SitOnTerrain();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        bool onTerrain = Terrain.Current != null;

        UpdateSpeed(Input.GetAxis("drive_back", "drive_forward"), dt);
        UpdateTurn(Input.GetAxis("steer_right", "steer_left"), dt);
        RotateY(Mathf.DegToRad(TurnRate) * dt);

        Vector3 forward = -GlobalBasis.Z;
        float fall = onTerrain || IsOnFloor() ? 0f : Velocity.Y - _gravity * dt;
        Velocity = forward * Speed + Vector3.Up * fall;
        Vector3 wanted = Velocity;
        MoveAndSlide();
        ReportRocks(wanted);

        // Hitting a wall costs the speed it blocked, so the city does not push on at full speed.
        if (IsOnWall())
        {
            float moved = GetRealVelocity().Dot(forward);
            Speed = Speed >= 0f ? Mathf.Clamp(moved, 0f, Speed) : Mathf.Clamp(moved, Speed, 0f);
        }

        if (onTerrain) SitOnTerrain();
    }

    // MoveAndSlide changes Velocity when it hits something, so this needs the velocity from before.
    private void ReportRocks(Vector3 velocity)
    {
        float hardest = -1f;
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            KinematicCollision3D hit = GetSlideCollision(i);
            if (hit.GetCollider() is Node node && node.IsInGroup(RockField.Group))
                hardest = Mathf.Max(hardest, -velocity.Dot(hit.GetNormal()));
        }
        if (hardest >= 0f) EmitSignal(SignalName.TouchedRock, hardest);
    }

    private void SitOnTerrain()
    {
        Vector3 p = GlobalPosition;
        p.Y = Terrain.Height(p.X, p.Z);
        GlobalPosition = p;
        // Only the model leans. A leaning collision shape gets caught on rocks.
        _model.GlobalBasis = Terrain.AlignToGround(p, GlobalRotation.Y, 14f);
    }

    private void UpdateSpeed(float drive, float dt)
    {
        HillFactor = Terrain.Current == null ? 1f : Terrain.SpeedFactor(
            GlobalPosition, GlobalBasis.Z * (drive < 0f ? 1f : -1f), Driving.HillSlowdown, Driving.SlowestClimb);

        float topSpeed = drive >= 0f ? Driving.MaxForwardSpeed : Driving.MaxReverseSpeed;
        float target = drive * topSpeed * TopSpeedFactor * HillFactor;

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
