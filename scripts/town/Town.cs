using Godot;

namespace MovingCities;

/// <summary>
/// A small town that wanders between random spots. Task 7.2 (flee) can add a second state here.
/// </summary>
public partial class Town : CharacterBody3D
{
    // GUESS: a fifth of the city top speed, so it can be caught.
    [Export] public float WanderSpeed = 8f;
    [Export] public float Acceleration = 3f;
    [Export] public float TurnRate = 0.7f;          // radians per second
    [Export] public float WanderDistance = 600f;    // how far the next spot may be
    [Export] public float PauseSeconds = 2f;
    [Export] public ulong Seed = 1;

    /// <summary>Times the town had to give up on a spot because it stopped getting closer.</summary>
    public int StuckCount { get; private set; }
    public int SpotsReached { get; private set; }

    private readonly RandomNumberGenerator _random = new();
    private NavigationAgent3D _agent = null!;
    private Node3D _visual = null!;
    private Node3D _navigator = null!; // the town's spot on the flat navigation area
    private bool _hasTarget;
    private float _pause, _speed, _yaw, _progressTimer;
    private Vector3 _progressFrom;

    public override void _Ready()
    {
        _random.Seed = Seed;
        _agent = GetNode<NavigationAgent3D>("Navigator/NavigationAgent3D");
        _navigator = GetNode<Node3D>("Navigator");
        _visual = GetNode<Node3D>("Visual");
        MotionMode = MotionModeEnum.Floating;
        CollisionLayer = MapLayers.Towns;
        CollisionMask = MapLayers.Rocks;
        _yaw = GlobalRotation.Y;
        PlaceOnGround();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _pause -= dt;
        if (!_hasTarget && _pause <= 0f) PickSpot();

        Vector3 wanted = Vector3.Zero;
        if (_hasTarget)
        {
            wanted = _agent.GetNextPathPosition() - GlobalPosition;
            wanted.Y = 0f;
            if (_agent.IsNavigationFinished())
            {
                SpotsReached++;
                StopFor(PauseSeconds);
                wanted = Vector3.Zero;
            }
            else CheckProgress(dt);
        }

        float targetSpeed = 0f;
        if (wanted.LengthSquared() > 0.01f)
        {
            float wantedYaw = Mathf.Atan2(-wanted.X, -wanted.Z);
            float off = Mathf.AngleDifference(_yaw, wantedYaw);
            _yaw += Mathf.Clamp(off, -TurnRate * dt, TurnRate * dt);
            // Slow down while turning, so it does not circle a waypoint it cannot reach.
            targetSpeed = WanderSpeed * Mathf.Max(0f, Mathf.Cos(off))
                        * Terrain.SpeedFactor(GlobalPosition, wanted, 2.6f, 0.3f);
        }
        _speed = Mathf.MoveToward(_speed, targetSpeed, Acceleration * dt);

        Velocity = new Vector3(-Mathf.Sin(_yaw), 0f, -Mathf.Cos(_yaw)) * _speed;
        MoveAndSlide();
        PlaceOnGround();
    }

    private void PickSpot()
    {
        Rid map = _agent.GetNavigationMap();
        if (NavigationServer3D.MapGetRegions(map).Count == 0
            || NavigationServer3D.MapGetIterationId(map) == 0) return;

        float angle = _random.RandfRange(0f, Mathf.Tau);
        float distance = _random.RandfRange(0.3f, 1f) * WanderDistance;
        Vector3 here = _navigator.GlobalPosition;
        Vector3 spot = here + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
        spot = NavigationServer3D.MapGetClosestPoint(map, spot);
        // An unbaked map answers with the origin; a spot at our feet is no use either.
        if (spot == Vector3.Zero || spot.DistanceTo(here) < 40f) return;

        _agent.TargetPosition = spot;
        _hasTarget = true;
        _progressTimer = 0f;
        _progressFrom = GlobalPosition;
    }

    // A full turn on the spot takes about 5 s, so look at 10 s. If it moved less than 3 m, give up on this spot and pick another.
    private void CheckProgress(float dt)
    {
        _progressTimer += dt;
        if (_progressTimer < 10f) return;
        if (GlobalPosition.DistanceTo(_progressFrom) < 3f)
        {
            StuckCount++;
            StopFor(0f);
        }
        _progressTimer = 0f;
        _progressFrom = GlobalPosition;
    }

    private void StopFor(float seconds)
    {
        _hasTarget = false;
        _pause = seconds;
    }

    private void PlaceOnGround()
    {
        Vector3 p = GlobalPosition;
        p.Y = Terrain.Height(p.X, p.Z);
        // Only the houses lean with the ground. A leaning collision shape gets caught on rocks.
        GlobalTransform = new Transform3D(new Basis(Vector3.Up, _yaw), p);
        _navigator.GlobalPosition = new Vector3(p.X, 0f, p.Z);
        _visual.GlobalBasis = Terrain.AlignToGround(p, _yaw, 7f);
    }
}
