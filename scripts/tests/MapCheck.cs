using System.Collections.Generic;
using Godot;

namespace MovingCities;

/// <summary>
/// Plays the map without a player and prints PASS or FAIL for each "Done when".
/// godot --headless --fixed-fps 60 res://scenes/tests/map_check.tscn
/// </summary>
public partial class MapCheck : Node3D
{
    private const float DriveSeconds = 120f, TownSeconds = 1200f;
    private readonly CityDriving _driving = GD.Load<CityDriving>("res://data/city_driving.tres");
    private float TopSpeed => _driving.MaxForwardSpeed;
    private const int TownCount = 12;

    private sealed class Drive
    {
        public required City Body;
        public float Furthest, Travelled, SlowestClimb = 99f;
        public Vector3 Last;
    }

    private sealed class Wander
    {
        public required Town Body;
        public float Travelled, Still, LongestStill, Closest = 999f, Furthest;
        public Vector3 Last;
    }

    private readonly List<Drive> _drives = new();
    private readonly List<Wander> _towns = new();
    private City _rammer = null!;
    private Rock _target;
    private Vector2 _ramFrom;
    private float _time, _ramStop = -1f, _ramClosest = 999f, _ramBackedFrom = -1f, _ramBackedTo;
    private bool _navReady, _drivesDone, _failed;
    private ulong _started;

    public override void _Ready()
    {
        _started = Time.GetTicksMsec();
        var map = GD.Load<PackedScene>("res://scenes/map/test_map.tscn").Instantiate();
        map.GetNode<MapNavigation>("Navigation").Baked += () =>
        {
            _navReady = true;
            GD.Print($"navigation baked after {Time.GetTicksMsec() - _started} ms, "
                + $"{map.GetNode<MapNavigation>("Navigation").NavigationMesh.GetPolygonCount()} polygons");
        };
        AddChild(map);
        GD.Print($"map loaded in {Time.GetTicksMsec() - _started} ms, {RockField.Layout.Count} rocks");

        var vehicle = GD.Load<PackedScene>("res://scenes/city/city.tscn");
        for (int i = 0; i < 12; i++)
        {
            var body = vehicle.Instantiate<City>();
            AddChild(body);
            body.RotateY(Mathf.Tau * i / 12f);
            _drives.Add(new Drive { Body = body });
        }

        // Aim one vehicle straight at the first rock with a clear run-up of 80 m.
        foreach (Rock rock in RockField.Layout)
        {
            var from = rock.Position + new Vector2(0f, rock.Radius + 80f);
            if (RockField.Clearance(from) < 45f) continue;
            _target = rock;
            _ramFrom = from;
            break;
        }
        Input.ActionPress("drive_forward");
        _rammer = vehicle.Instantiate<City>();
        _rammer.Position = new Vector3(_ramFrom.X, 0f, _ramFrom.Y);
        AddChild(_rammer);

        var town = GD.Load<PackedScene>("res://scenes/town/town.tscn");
        for (int i = 0; i < TownCount; i++)
        {
            var body = town.Instantiate<Town>();
            body.Seed = (ulong)(i + 1);
            float a = Mathf.Tau * i / TownCount;
            body.Position = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 100f;
            AddChild(body);
            _towns.Add(new Wander { Body = body, Last = body.GlobalPosition });
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (!_drivesDone) StepDrives(dt);
        if (_navReady) StepTowns(dt);
        if (_time >= TownSeconds) Finish();
    }

    private void StepDrives(float dt)
    {
        foreach (Drive d in _drives)
        {
            if (_time >= DriveSeconds) break;
            Vector3 p = d.Body.GlobalPosition;
            Vector3 forward = -d.Body.GlobalBasis.Z;
            d.Travelled += p.DistanceTo(d.Last);
            d.Last = p;
            d.Furthest = Mathf.Max(d.Furthest, new Vector2(p.X, p.Z).Length());
            if (_time > 15f && Terrain.Slope(p, forward) > 0.12f)
                d.SlowestClimb = Mathf.Min(d.SlowestClimb, d.Body.Speed);
            // All cities hear the same keys, so steer each one here, at the turn rate it has at top speed.
            d.Body.RotateY(-SteerRoundRocks(p, forward) * Mathf.DegToRad(_driving.TurnRateAtTopSpeed) * dt);
        }

        foreach (Drive d in _drives) d.Body.TopSpeedFactor = 1f;
        Vector3 r = _rammer.GlobalPosition;
        float gap = new Vector2(r.X, r.Z).DistanceTo(_target.Position) - _target.Radius;
        _ramClosest = Mathf.Min(_ramClosest, gap);
        if (_ramStop < 0f && _time > 5f && _rammer.Speed < 0.2f) _ramStop = _time;
        if (_time < DriveSeconds) return;
        // The drives are over. Hold S for 20 seconds and see that the city gets away from the rock.
        Input.ActionRelease("drive_forward");
        Input.ActionPress("drive_back");
        if (_ramBackedFrom < 0f) _ramBackedFrom = gap;
        _ramBackedTo = gap;
        if (_time < DriveSeconds + 20f) return;
        Input.ActionRelease("drive_back");
        _drivesDone = true;
        float furthest = 0f, slowest = 99f, shortest = 9999f;
        foreach (Drive d in _drives)
        {
            furthest = Mathf.Max(furthest, d.Furthest);
            slowest = Mathf.Min(slowest, d.SlowestClimb);
            shortest = Mathf.Min(shortest, d.Travelled);
            d.Body.QueueFree();
        }
        _rammer.QueueFree();
        Report("3.1 two minutes at full throttle, 12 headings, stays off the edge",
            furthest < Terrain.PlayableRadius && shortest > 700f,
            $"furthest {furthest:0} m of {Terrain.PlayableRadius:0} m, least distance driven {shortest:0} m");
        Report("3.1 a straight run at top speed for two minutes fits",
            TopSpeed * 120f < Terrain.PlayableRadius,
            $"{TopSpeed * 120f:0} m of {Terrain.PlayableRadius:0} m");
        Report("3.2 hills slow the vehicle", slowest < TopSpeed * 0.75f,
            $"slowest on a climb {slowest:0.0} m/s, level {TopSpeed:0} m/s");
        Report("3.2 a rock stops the vehicle", _ramStop > 0f && _ramClosest > 10f,
            $"stopped at {_ramStop:0.0} s, centre never closer than {_ramClosest:0.0} m to the rock face");
        Report("3.2 it can back away from the rock", _ramBackedTo > _ramBackedFrom + 15f,
            $"from {_ramBackedFrom:0} m to {_ramBackedTo:0} m away in 20 s");
    }

    // Steer away from the nearest rock ahead.
    private static float SteerRoundRocks(Vector3 p, Vector3 forward)
    {
        var here = new Vector2(p.X, p.Z);
        var ahead = new Vector2(forward.X, forward.Z).Normalized();
        float nearest = 140f, steer = 0f;
        foreach (Rock rock in RockField.Layout)
        {
            Vector2 to = rock.Position - here;
            float along = to.Dot(ahead), side = ahead.Cross(to);
            if (along < 0f || along > nearest || Mathf.Abs(side) > rock.Radius + 24f) continue;
            nearest = along;
            steer = side > 0f ? -1f : 1f; // positive side is to the right
        }
        return steer;
    }

    private void StepTowns(float dt)
    {
        foreach (Wander w in _towns)
        {
            Vector3 p = w.Body.GlobalPosition;
            float step = p.DistanceTo(w.Last);
            w.Last = p;
            w.Travelled += step;
            w.Still = step < 0.2f * dt ? w.Still + dt : 0f;
            w.LongestStill = Mathf.Max(w.LongestStill, w.Still);
            var flat = new Vector2(p.X, p.Z);
            w.Closest = Mathf.Min(w.Closest, RockField.Clearance(flat));
            w.Furthest = Mathf.Max(w.Furthest, flat.Length());
        }
    }

    private void Finish()
    {
        Report("7.1 navigation was baked", _navReady, "");
        for (int i = 0; i < _towns.Count; i++)
        {
            Wander w = _towns[i];
            Report($"7.1 town {i + 1} wandered 20 minutes without getting stuck",
                w.Body.StuckCount == 0 && w.LongestStill < 15f && w.Travelled > 2000f
                    && w.Furthest < Terrain.HalfSize,
                $"{w.Travelled:0} m, {w.Body.SpotsReached} spots, gave up {w.Body.StuckCount}, longest stop "
                + $"{w.LongestStill:0.0} s, nearest rock face {w.Closest:0.0} m, furthest {w.Furthest:0} m out");
        }
        GD.Print(_failed ? "SOME CHECKS FAILED" : "ALL CHECKS PASSED");
        GetTree().Quit(_failed ? 1 : 0);
        SetPhysicsProcess(false);
    }

    private void Report(string what, bool ok, string detail)
    {
        _failed |= !ok;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {what}: {detail}");
    }
}
