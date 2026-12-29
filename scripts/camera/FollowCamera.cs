using Godot;

namespace MovingCities;

/// <summary>
/// Raised camera that trails the target, turns with the mouse and zooms with the wheel.
/// It stays behind the target as it steers; the mouse sets an angle on top of that.
/// </summary>
public partial class FollowCamera : Node3D
{
    [Export] public Node3D Target { get; set; } = null!;
    /// <summary>Height above the target's origin that the camera looks at.</summary>
    [Export] public float FocusHeight { get; set; } = 12f;

    [ExportGroup("Smoothing (higher is snappier)")]
    [Export] public float FollowSharpness { get; set; } = 4f;
    [Export] public float TurnSharpness { get; set; } = 14f;
    [Export] public float ZoomSharpness { get; set; } = 8f;

    [ExportGroup("Mouse")]
    [Export] public float DegreesPerPixel { get; set; } = 0.15f;
    [Export] public float MinPitchDegrees { get; set; } = -75f;
    [Export] public float MaxPitchDegrees { get; set; } = -10f;

    [ExportGroup("Zoom (m)")]
    [Export] public float MinDistance { get; set; } = 35f;
    [Export] public float MaxDistance { get; set; } = 180f;
    /// <summary>Each wheel step changes the distance by this share.</summary>
    [Export] public float ZoomStep { get; set; } = 0.12f;

    private SpringArm3D _arm = null!;
    private float _yaw;          // wanted mouse angle, relative to the target's heading
    private float _smoothYaw;
    private float _pitch;
    private float _distance;

    public override void _Ready()
    {
        _arm = GetNode<SpringArm3D>("SpringArm3D");
        _pitch = _arm.Rotation.X;
        _distance = _arm.SpringLength;
        if (Target is CollisionObject3D body)
            _arm.AddExcludedObject(body.GetRid());
        GlobalPosition = FocusPoint();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        bool captured = Input.MouseMode == Input.MouseModeEnum.Captured;

        if (@event.IsActionPressed("release_mouse"))
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        else if (@event is InputEventMouseMotion motion && captured)
        {
            _yaw -= Mathf.DegToRad(motion.ScreenRelative.X * DegreesPerPixel);
            _pitch = Mathf.Clamp(
                _pitch - Mathf.DegToRad(motion.ScreenRelative.Y * DegreesPerPixel),
                Mathf.DegToRad(MinPitchDegrees),
                Mathf.DegToRad(MaxPitchDegrees));
        }
        else if (@event.IsActionPressed("zoom_in"))
        {
            Zoom(1f - ZoomStep);
        }
        else if (@event.IsActionPressed("zoom_out"))
        {
            Zoom(1f + ZoomStep);
        }
        else if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && !captured)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    // Runs in the physics step so it moves in lockstep with the city; physics
    // interpolation smooths both for display.
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        GlobalPosition = GlobalPosition.Lerp(FocusPoint(), Blend(FollowSharpness, dt));

        float turn = Blend(TurnSharpness, dt);
        _smoothYaw = Mathf.Lerp(_smoothYaw, _yaw, turn);
        Rotation = new Vector3(0f, Target.GlobalRotation.Y + _smoothYaw, 0f);
        _arm.Rotation = new Vector3(Mathf.Lerp(_arm.Rotation.X, _pitch, turn), 0f, 0f);
        _arm.SpringLength = Mathf.Lerp(_arm.SpringLength, _distance, Blend(ZoomSharpness, dt));
    }

    private void Zoom(float factor) =>
        _distance = Mathf.Clamp(_distance * factor, MinDistance, MaxDistance);

    private Vector3 FocusPoint() => Target.GlobalPosition + Vector3.Up * FocusHeight;

    private static float Blend(float sharpness, float dt) => 1f - Mathf.Exp(-sharpness * dt);
}
