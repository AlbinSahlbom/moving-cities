using Godot;

namespace MovingCities;

/// <summary>
/// Bakes the walkable area in the background when the map loads, with holes around the rocks.
/// The area is flat, at height 0: hills only slow a town, so they do not matter for finding a way.
/// </summary>
public partial class MapNavigation : NavigationRegion3D
{
    [Signal] public delegate void BakedEventHandler();

    public override void _Ready()
    {
        // The map and the mesh must agree on cell size. Coarse cells keep the bake short.
        const float cell = 4f, cellHeight = 1f;
        Rid map = GetWorld3D().NavigationMap;
        NavigationServer3D.MapSetCellSize(map, cell);
        NavigationServer3D.MapSetCellHeight(map, cellHeight);

        var mesh = new NavigationMesh
        {
            CellSize = cell,
            CellHeight = cellHeight,
            AgentRadius = 16f,   // the town's collision radius is 9, the rest is margin
            AgentHeight = 12f,
            AgentMaxClimb = 1f,
        };

        var source = new NavigationMeshSourceGeometryData3D();
        // A disc as wide as the playable area, so towns stay off the rim.
        const int sides = 64;
        var disc = new Vector3[sides * 3];
        for (int i = 0; i < sides; i++)
        {
            disc[i * 3] = Vector3.Zero;
            disc[i * 3 + 1] = OnCircle(Vector3.Zero, Terrain.PlayableRadius, i, sides);
            disc[i * 3 + 2] = OnCircle(Vector3.Zero, Terrain.PlayableRadius, i + 1, sides);
        }
        source.AddFaces(disc, Transform3D.Identity);

        foreach (Rock rock in RockField.Layout)
        {
            var outline = new Vector3[12];
            var centre = new Vector3(rock.Position.X, 0f, rock.Position.Y);
            for (int i = 0; i < outline.Length; i++)
                outline[i] = OnCircle(centre, rock.Radius * 1.05f, i, outline.Length);
            source.AddProjectedObstruction(outline, -10f, 20f, false);
        }

        NavigationServer3D.BakeFromSourceGeometryDataAsync(mesh, source, Callable.From(() =>
        {
            if (!IsInstanceValid(this)) return; // The mission was restarted before the bake finished.
            NavigationMesh = mesh;
            EmitSignal(SignalName.Baked);
        }));
    }

    private static Vector3 OnCircle(Vector3 centre, float radius, int i, int sides)
    {
        float angle = Mathf.Tau * i / sides;
        return centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
    }
}
