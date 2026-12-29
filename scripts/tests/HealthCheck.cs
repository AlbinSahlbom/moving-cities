using System;
using System.Threading.Tasks;
using Godot;

namespace MovingCities;

/// <summary>
/// Drives into rocks on flat ground and checks the damage, then loses and restarts a mission in the real main scene.
/// Run: godot --headless --fixed-fps 60 --path . res://scenes/tests/health_check.tscn
/// </summary>
public partial class HealthCheck : Node
{
    private int _failed;

    public override async void _Ready()
    {
        try
        {
            // Stay alive when the main scene is loaded and restarted.
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetTree().CurrentScene = null;
            // Skips drawing until a picture is needed. Safe only with --fixed-fps.
            RenderingServer.RenderLoopEnabled = false;
            await CheckDamage();
            await CheckMission();
        }
        catch (Exception e) { GD.PrintErr(e); _failed++; }
        GD.Print(_failed == 0 ? "ALL PASSED" : $"{_failed} FAILED");
        GetTree().Quit(_failed);
    }

    private async Task CheckDamage()
    {
        // Straight on, from far enough away to reach top speed.
        (CityHealth health, float speed) = await Ram(150f, 0f);
        float expected = health.DamageAt(speed);
        Check("head-on at top speed costs health by speed",
            speed > health.GetParent<City>().Driving.MaxForwardSpeed - 0.5f && Near(health.MaxHealth - health.Health, expected),
            $"{speed:0.0} m/s, lost {health.MaxHealth - health.Health:0.0}");
        Check("one head-on hit does not lose the mission", !health.IsDestroyed, health.Health);
        float fullHit = health.MaxHealth - health.Health;

        (health, speed) = await Ram(3f, 0f);
        Check("a light bump costs nothing", speed > 1f && health.Health == health.MaxHealth, $"{speed:0.0} m/s");

        // Off centre, so the city scrapes along the side of the rock on many frames.
        (health, speed) = await Ram(150f, 24f);
        float scrape = health.MaxHealth - health.Health;
        Check("scraping past a rock costs less than hitting it", scrape < fullHit * 0.8f, $"lost {scrape:0.0}, head-on {fullHit:0.0}");
    }

    // Drives at a rock of 15 m radius for 8 seconds. Gap is from the front of the city to the rock.
    private async Task<(CityHealth, float)> Ram(float gap, float sideways)
    {
        GetNodeOrNull("FlatGround")?.Free();
        var scene = GD.Load<PackedScene>("res://scenes/tests/flat_ground.tscn").Instantiate<Node3D>();
        scene.GetNode("Pickups").Free();
        var rock = new StaticBody3D
        {
            CollisionLayer = MapLayers.SolidObstacle,
            Position = new Vector3(sideways, 15f, -(18f + gap + 15f)),
        };
        rock.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 15f, Height = 30f } });
        rock.AddToGroup(RockField.Group);
        scene.AddChild(rock);
        AddChild(scene);

        var city = scene.GetNode<City>("City");
        float hardest = 0f;
        city.TouchedRock += speed => hardest = Mathf.Max(hardest, speed);
        Hold(Key.W, true);
        await Frames(480);
        Hold(Key.W, false);
        return (CityHealth.FindOn(city)!, hardest);
    }

    private async Task CheckMission()
    {
        GetNode("FlatGround").Free();
        GetTree().ChangeSceneToFile("res://scenes/main.tscn");
        await Until(() => GetTree().CurrentScene != null);
        Node main = GetTree().CurrentScene;
        var city = main.GetNode<City>("City");
        CityHealth health = CityHealth.FindOn(city)!;
        Cargo cargo = Cargo.FindOn(city)!;
        var mission = main.GetNode<Mission>("Mission");
        string Text(string path) => main.GetNode<Label>(path).Text;
        await Frames(2);
        Check("health is on screen", Text("Hud/%Health") == "Health  100 / 100", Text("Hud/%Health"));
        Check("no lost message at the start", !mission.Visible, mission.Visible);

        cargo.AddScrap(40);
        Rock rock = FindRockWithRunUp(130f);
        int hits = 0;
        health.Damaged += _ => hits++;
        Hold(Key.W, true);
        while (!mission.IsLost && hits < 20)
        {
            // Put the city back at the start of the run-up. The rock is straight ahead of it.
            city.GlobalPosition = new Vector3(rock.Position.X, 0f, rock.Position.Y + rock.Radius + 130f);
            DriveMeter.FindOn(city)!.ResetPosition();
            int before = hits;
            await Until(() => hits > before, 60 * 20);
            await Frames(30);
            GD.Print($"      hit {hits}: {Text("Hud/%Health")}, {Text("Hud/%Message")}");
            if (hits == 1) await Shot("rock_hit");
        }
        Check("the mission is lost after a few hard hits", mission.IsLost && hits is >= 3 and <= 5, $"{hits} hits");
        Check("the game stops and the message shows", GetTree().Paused && mission.Visible, Text("Mission/%Lost"));
        Check("the message says what was lost",
            Text("Mission/%Lost") == $"Lost with the city: 40 scrap and {Mathf.CeilToInt(cargo.Fuel)} fuel.", Text("Mission/%Lost"));
        await Shot("mission_lost");
        Hold(Key.W, false);

        Hold(Key.R, true);
        await Until(() => GetTree().CurrentScene != null && GetTree().CurrentScene != main);
        Hold(Key.R, false);
        await Frames(5);
        main = GetTree().CurrentScene;
        city = main.GetNode<City>("City");
        cargo = Cargo.FindOn(city)!;
        Check("R starts over with full health, no scrap and the starting fuel",
            CityHealth.FindOn(city)!.Health == 100f && cargo.Scrap == 0 && cargo.Fuel == cargo.Settings.StartFuel,
            $"{CityHealth.FindOn(city)!.Health}, {cargo.Scrap}, {cargo.Fuel}");
        Hold(Key.W, true);
        await Frames(120);
        Hold(Key.W, false);
        Check("the city drives again", !GetTree().Paused && city.Speed > 5f, city.Speed);
    }

    private static Rock FindRockWithRunUp(float distance)
    {
        foreach (Rock rock in RockField.Layout)
        {
            bool clear = true;
            for (float d = 60f; d <= distance; d += 10f)
                clear &= RockField.Clearance(rock.Position + new Vector2(0f, rock.Radius + d)) > 25f;
            if (clear && rock.Radius > 15f) return rock;
        }
        throw new InvalidOperationException("No rock with a clear run-up");
    }

    private static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.1f;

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
