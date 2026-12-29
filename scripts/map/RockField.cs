using System;
using System.Collections.Generic;
using Godot;

namespace MovingCities;

public readonly record struct Rock(Vector2 Position, float Radius, float Height);

/// <summary>Scatters rocks that stop the city. Same seed, same rocks, every run.</summary>
public partial class RockField : Node3D
{
    /// <summary>Every rock body is in this group. The invisible walls at the map edge are not, so they do no damage.</summary>
    public const string Group = "rocks";

    // GUESS: number, size and spacing. Gap leaves room for a city 24 m wide and 36 m long.
    private const int Count = 1700;
    private const int Seed = 7;
    private const float MinRadius = 9f, MaxRadius = 30f;
    private const float Gap = 70f;
    private const float ClearStart = 200f;
    // No rocks on the first stretch ahead of the start, where the starter pickups lie.
    private static readonly Rect2 ClearAhead = new(-100f, -500f, 200f, 500f);

    private static List<Rock>? _layout;
    public static IReadOnlyList<Rock> Layout => _layout ??= CreateLayout();

    /// <summary>Distance from a point to the nearest rock surface.</summary>
    public static float Clearance(Vector2 point)
    {
        float nearest = float.MaxValue;
        foreach (Rock rock in Layout)
            nearest = Mathf.Min(nearest, point.DistanceTo(rock.Position) - rock.Radius);
        return nearest;
    }

    private static List<Rock> CreateLayout()
    {
        var random = new Random(Seed);
        var rocks = new List<Rock>();
        float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

        for (int attempt = 0; attempt < Count * 30 && rocks.Count < Count; attempt++)
        {
            float reach = Terrain.PlayableRadius;
            var position = new Vector2(Range(-reach, reach), Range(-reach, reach));
            float radius = Mathf.Lerp(MinRadius, MaxRadius, Mathf.Pow(Range(0f, 1f), 2f));
            float fromCentre = position.Length();
            if (fromCentre < ClearStart || fromCentre > reach - 30f) continue;
            if (ClearAhead.Grow(radius).HasPoint(position)) continue;
            if (rocks.Exists(r => r.Position.DistanceTo(position) < r.Radius + radius + Gap)) continue;
            rocks.Add(new Rock(position, radius, radius * Range(1.1f, 2f)));
        }
        return rocks;
    }

    public override void _Ready()
    {
        var material = new StandardMaterial3D { AlbedoColor = new Color(0.33f, 0.31f, 0.32f), Roughness = 1f };
        foreach (Rock rock in Layout)
        {
            // Sink the base below the lowest ground around it, so slopes never show a gap.
            float x = rock.Position.X, z = rock.Position.Y, r = rock.Radius;
            float bottom = Mathf.Min(
                Mathf.Min(Terrain.Height(x - r, z), Terrain.Height(x + r, z)),
                Mathf.Min(Terrain.Height(x, z - r), Terrain.Height(x, z + r))) - 3f;
            float tall = Terrain.Height(x, z) + rock.Height - bottom;

            var body = new StaticBody3D
            {
                CollisionLayer = MapLayers.SolidObstacle,
                CollisionMask = 0,
                Position = new Vector3(x, bottom + tall / 2f, z),
                Rotation = new Vector3(0f, x, 0f),
            };
            body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = r, Height = tall } });
            body.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh
                {
                    BottomRadius = r * 1.05f, TopRadius = r * 0.7f, Height = tall,
                    RadialSegments = 8, Rings = 1, Material = material,
                },
            });
            body.AddToGroup(Group);
            AddChild(body);
        }
    }
}
