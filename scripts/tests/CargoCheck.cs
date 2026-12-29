using System;
using System.Threading.Tasks;
using Godot;

namespace MovingCities;

/// <summary>
/// Drives on flat ground, so hills do not change the numbers, with simulated key presses and checks tasks 4.1, 4.2, 5.1, 6.1 and 6.2.
/// Run: godot --headless --fixed-fps 60 --path . res://scenes/tests/cargo_check.tscn
/// </summary>
public partial class CargoCheck : Node
{
    private int _failed;

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception e) { GD.PrintErr(e); _failed++; }
        GD.Print(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
        GetTree().Quit(_failed);
    }

    private async Task Run()
    {
        var scene = GD.Load<PackedScene>("res://scenes/tests/flat_ground.tscn").Instantiate<Node3D>();
        AddChild(scene);
        var city = scene.GetNode<City>("City");
        var cargo = Cargo.FindOn(city)!;
        var meter = DriveMeter.FindOn(city)!;
        float topSpeed = city.Driving.MaxForwardSpeed;
        float burnRate = cargo.Settings.FuelPerMetre;
        var hud = scene.GetNode<ResourceHud>("Hud");
        string Text(string name) => hud.GetNode<Label>("%" + name).Text;
        Node? Item(string name) => scene.GetNodeOrNull("Pickups/" + name);

        // Skips drawing until a picture is needed. Safe only with --fixed-fps.
        RenderingServer.RenderLoopEnabled = false;

        await Frames(60);
        Check("6.1 parked city burns nothing", cargo.Fuel == 60f, cargo.Fuel);
        Check("4.2 all three values shown at start",
            Text("Scrap") == "Scrap  0 / 100" && Text("Fuel") == "Fuel  60 / 100" && Text("Speed") == $"Speed  {0f:0.0} m/s",
            $"{Text("Scrap")} | {Text("Fuel")} | {Text("Speed")}");

        string message = "";
        cargo.Refused += text => message = text;

        Hold(Key.W, true);
        await Until(() => cargo.Scrap > 0);
        await Frames(2);
        Check("4.1 scrap pickup adds 20 and disappears", cargo.Scrap == 20 && Item("Scrap1") == null, cargo.Scrap);
        Check("4.2 scrap on screen is updated", Text("Scrap") == "Scrap  20 / 100", Text("Scrap"));

        float last = cargo.Fuel, gained = 0f;
        await Until(() =>
        {
            gained = Mathf.Max(gained, cargo.Fuel - last);
            last = cargo.Fuel;
            return Item("Fuel3") == null;
        });
        Check("4.1 fuel pickup adds 25 and disappears", Mathf.Abs(gained - 25f) < 0.02f, gained);

        await Until(() => message != "");
        await Frames(2);
        Check("5.1 full hold stops at 100", cargo.Scrap == 100, cargo.Scrap);
        Check("5.1 extra scrap stays on the ground", Item("Scrap7") is Pickup { Amount: 20f }, Item("Scrap7"));
        Check("5.1 player is told why", Text("Message") == "Hold full (100 / 100). 20 scrap left on the ground.", Text("Message"));
        await Shot("hold_full");

        await Until(() => Mathf.Abs(meter.Speed - topSpeed) < 0.02f);
        await Frames(2);
        Check("4.2 speed on screen matches top speed", Text("Speed") == $"Speed  {topSpeed:0.0} m/s", Text("Speed"));

        Vector3 from = city.GlobalPosition;
        float fuel = cargo.Fuel;
        await Frames(120);
        float metres = city.GlobalPosition.DistanceTo(from);
        Check("6.1 fuel falls by distance times rate", Mathf.Abs(fuel - cargo.Fuel - metres * burnRate) < 0.01f, $"{metres} m, {fuel - cargo.Fuel} fuel");

        Hold(Key.W, false);
        await Until(() => meter.Speed == 0f);
        fuel = cargo.Fuel;
        await Frames(120);
        Check("6.1 fuel stays still after stopping", cargo.Fuel == fuel, cargo.Fuel - fuel);

        Hold(Key.S, true);
        await Frames(60);
        Check("6.1 reversing burns fuel too", cargo.Fuel < fuel, cargo.Fuel - fuel);
        Hold(Key.S, false);
        await Until(() => meter.Speed == 0f);

        Hold(Key.W, true);
        cargo.BurnFuel(cargo.Fuel - 3f); // Skips a long drive; the last 3 units are really driven.
        await Until(() => cargo.IsFuelOut);
        await Frames(900);
        Check("6.2 crawls at a fifth of top speed", Mathf.Abs(meter.Speed - topSpeed / 5f) < 0.02f, meter.Speed);
        Check("6.2 player sees that fuel is out", Text("Fuel") == "Fuel  0: out of fuel, crawling", Text("Fuel"));
        await Shot("out_of_fuel");
        cargo.AddFuel(10f);
        await Frames(480);
        Check("6.2 full speed returns with fuel", Mathf.Abs(meter.Speed - topSpeed) < 0.02f, meter.Speed);
        Hold(Key.W, false);

        // Rules checked directly on the cargo class.
        Cargo c = Make(new CargoSettings { StartScrap = 90, StartFuel = 95f });
        Check("5.1 only the part that fits is loaded", c.AddScrap(25) == 10 && c.Scrap == 100, c.Scrap);
        Check("fuel stops at the tank size", c.AddFuel(25f) == 5f && c.Fuel == 100f, c.Fuel);
        Check("cannot remove more scrap than there is", c.RemoveScrap(500) == 100 && c.Scrap == 0, c.Scrap);
        c = Make(new CargoSettings { StartFuel = 60f, FuelUsesHold = true });
        Check("switch on: fuel takes hold space", c.AddScrap(100) == 40 && c.AddFuel(10f) == 0f, $"{c.Scrap}, {c.Fuel}");
    }

    private Cargo Make(CargoSettings settings)
    {
        var cargo = new Cargo { Settings = settings };
        AddChild(cargo);
        return cargo;
    }

    private void Check(string name, bool ok, object? got)
    {
        if (!ok) _failed++;
        GD.Print($"{(ok ? "ok  " : "FAIL")}  {name}  [{got}]");
    }

    private static void Hold(Key key, bool pressed) =>
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private async Task Until(Func<bool> done, int limit = 60 * 60)
    {
        for (int i = 0; i < limit; i++)
        {
            if (done()) return;
            await Frames(1);
        }
        throw new TimeoutException("Condition not reached in time");
    }

    /// <summary>Saves a picture when SHOT_DIR is set and there is a window.</summary>
    private async Task Shot(string name)
    {
        string dir = OS.GetEnvironment("SHOT_DIR");
        if (dir == "" || DisplayServer.GetName() == "headless") return;
        RenderingServer.RenderLoopEnabled = true;
        for (int i = 0; i < 5; i++)
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
        RenderingServer.RenderLoopEnabled = false;
    }
}
