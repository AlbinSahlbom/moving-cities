using Godot;

namespace MovingCities;

/// <summary>Shows scrap, fuel and speed, and tells the player why something was left behind.</summary>
[GlobalClass]
public partial class ResourceHud : CanvasLayer
{
    [Export] public Node3D? City { get; set; }
    [Export] public float MessageSeconds { get; set; } = 4f;

    private Label _scrap = null!, _fuel = null!, _speed = null!, _message = null!;
    private Cargo? _cargo;
    private double _messageLeft;

    public override void _Ready()
    {
        _scrap = GetNode<Label>("%Scrap");
        _fuel = GetNode<Label>("%Fuel");
        _speed = GetNode<Label>("%Speed");
        _message = GetNode<Label>("%Message");
        _message.Text = "";

        _cargo = City == null ? null : Cargo.FindOn(City);
        DriveMeter? meter = City == null ? null : DriveMeter.FindOn(City);
        if (_cargo == null || meter == null)
        {
            GD.PushError("ResourceHud needs a City with Cargo and DriveMeter child nodes.");
            return;
        }
        _cargo.Changed += ShowCargo;
        _cargo.Refused += ShowMessage;
        meter.SpeedChanged += ShowSpeed;
        ShowCargo();
        ShowSpeed(meter.Speed);
    }

    public override void _Process(double delta)
    {
        if (_messageLeft <= 0) return;
        _messageLeft -= delta;
        if (_messageLeft <= 0) _message.Text = "";
    }

    private void ShowCargo()
    {
        if (_cargo == null) return;
        _scrap.Text = _cargo.Settings.FuelUsesHold
            ? $"Scrap  {_cargo.Scrap}   (hold {_cargo.HoldUsed} / {_cargo.HoldCapacity})"
            : $"Scrap  {_cargo.Scrap} / {_cargo.HoldCapacity}";
        // Rounded up, so 0 is shown only when the tank is really empty.
        _fuel.Text = _cargo.IsFuelOut
            ? "Fuel  0: out of fuel, crawling"
            : $"Fuel  {Mathf.CeilToInt(_cargo.Fuel)} / {Mathf.RoundToInt(_cargo.FuelTankSize)}";
        _fuel.Modulate = _cargo.IsFuelOut ? new Color(1f, 0.45f, 0.35f) : Colors.White;
    }

    private void ShowSpeed(float speed) => _speed.Text = $"Speed  {speed:0.0} m/s";

    private void ShowMessage(string text)
    {
        _message.Text = text;
        _messageLeft = MessageSeconds;
    }
}
