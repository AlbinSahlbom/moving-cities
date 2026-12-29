using Godot;

namespace MovingCities;

/// <summary>
/// Ends the mission when the city is destroyed: stops the game, says what was lost and waits for a restart.
/// Restarting loads the scene again, so nothing from the lost run is kept.
/// </summary>
public partial class Mission : CanvasLayer
{
    [Export] public Node3D? City { get; set; }

    public bool IsLost { get; private set; }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; // Must hear the restart key while the game is stopped.
        Visible = false;
        CityHealth? health = City == null ? null : CityHealth.FindOn(City);
        if (health == null)
        {
            GD.PushError("Mission needs a City with a CityHealth child node.");
            return;
        }
        health.Destroyed += Lose;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsLost && @event.IsActionPressed("restart_mission")) Restart();
    }

    private void Lose()
    {
        IsLost = true;
        Cargo? cargo = Cargo.FindOn(City!);
        GetNode<Label>("%Lost").Text = cargo == null
            ? ""
            : $"Lost with the city: {cargo.Scrap} scrap and {Mathf.CeilToInt(cargo.Fuel)} fuel.";
        Visible = true;
        GetTree().Paused = true;
    }

    private void Restart()
    {
        IsLost = false; // A second key press must not start another reload.
        GetTree().Paused = false;
        GetTree().ReloadCurrentScene();
    }
}
