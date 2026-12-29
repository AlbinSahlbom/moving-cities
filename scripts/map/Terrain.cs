using Godot;

namespace MovingCities;

/// <summary>
/// The ground of the test map. Height() is the only place that decides the shape of the ground:
/// the mesh, the collision, the rocks, the navigation and the vehicles all ask it.
/// Metres, Y up, the map is centred on the origin.
/// </summary>
public partial class Terrain : Node3D
{
    // Sized for the city top speed of 40 m/s in data/city_driving.tres: two minutes is 4800 m.
    // map_check fails if the city gets too fast for this.
    public const float PlayableRadius = 5080f;  // the rim starts to rise here
    public const float HalfSize = 5280f;        // the ground mesh ends here

    // GUESS: hill shape. Raise HillHeight for a slower, rougher map.
    private const float HillHeight = 60f;
    private const float HillWidth = 380f;
    private const float RimHeight = 130f;
    private const float FlatStartRadius = 90f;  // level ground around the start

    private const float CellSize = 16f;
    private const int CellsPerChunk = 22;

    /// <summary>The terrain in the running scene, or null in a scene with flat ground.</summary>
    public static Terrain? Current { get; private set; }

    public override void _EnterTree() => Current = this;

    public override void _ExitTree()
    {
        if (Current == this) Current = null;
    }

    public static float Height(float x, float z)
    {
        float hills = Noise(x / HillWidth, z / HillWidth) * HillHeight
                    + Noise(x / 80f + 41.3f, z / 80f - 17.9f) * 3f;

        float fromCentre = Mathf.Sqrt(x * x + z * z);
        hills *= Mathf.SmoothStep(FlatStartRadius, FlatStartRadius + 160f, fromCentre);

        float rim = Mathf.SmoothStep(PlayableRadius, HalfSize, fromCentre) * RimHeight;
        return hills + rim;
    }

    /// <summary>Up direction of the ground, averaged over e metres to each side.</summary>
    public static Vector3 Normal(float x, float z, float e = 2f)
    {
        return new Vector3(
            Height(x - e, z) - Height(x + e, z),
            2f * e,
            Height(x, z - e) - Height(x, z + e)).Normalized();
    }

    /// <summary>Metres climbed per metre travelled in this direction. Negative is downhill.</summary>
    public static float Slope(Vector3 position, Vector3 travelDirection)
    {
        var flat = new Vector3(travelDirection.X, 0f, travelDirection.Z);
        if (flat.LengthSquared() < 0.0001f) return 0f;
        flat = flat.Normalized() * 6f;
        return (Height(position.X + flat.X, position.Z + flat.Z)
              - Height(position.X - flat.X, position.Z - flat.Z)) / 12f;
    }

    /// <summary>
    /// Multiply top speed by this. 1 on level ground and downhill, less on a climb:
    /// a 20 % climb with a slowdown of 2.6 costs 52 % of the speed.
    /// </summary>
    public static float SpeedFactor(Vector3 position, Vector3 travelDirection, float slowdown, float slowest) =>
        Mathf.Clamp(1f - Slope(position, travelDirection) * slowdown, slowest, 1f);

    /// <summary>A basis that faces along yaw and leans with the ground under a body this size.</summary>
    public static Basis AlignToGround(Vector3 position, float yaw, float halfSize)
    {
        Vector3 up = Normal(position.X, position.Z, halfSize);
        Vector3 forward = new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw)).Slide(up).Normalized();
        return new Basis(forward.Cross(up), up, -forward);
    }

    public override void _Ready()
    {
        var material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1f };
        int chunks = Mathf.RoundToInt(2f * HalfSize / (CellSize * CellsPerChunk));
        for (int cz = 0; cz < chunks; cz++)
            for (int cx = 0; cx < chunks; cx++)
                AddChunk(cx, cz, material);
        AddEdgeWalls();
    }

    private static Vector3 GridPoint(int x, int z)
    {
        float wx = x * CellSize - HalfSize, wz = z * CellSize - HalfSize;
        return new Vector3(wx, Height(wx, wz), wz);
    }

    private void AddChunk(int cx, int cz, Material material)
    {
        const int side = CellsPerChunk + 1;
        var points = new Vector3[side * side];
        var normals = new Vector3[side * side];
        var colors = new Color[side * side];
        var indices = new int[CellsPerChunk * CellsPerChunk * 6];
        var faces = new Vector3[indices.Length];

        for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                Vector3 p = GridPoint(cx * CellsPerChunk + x, cz * CellsPerChunk + z);
                int k = z * side + x;
                points[k] = p;
                normals[k] = Normal(p.X, p.Z);
                colors[k] = GroundColor(p, normals[k]);
            }

        int i = 0;
        for (int z = 0; z < CellsPerChunk; z++)
            for (int x = 0; x < CellsPerChunk; x++)
            {
                int a = z * side + x, b = a + 1, c = a + side, d = c + 1;
                foreach (int index in new[] { a, b, c, b, d, c })
                {
                    faces[i] = points[index];
                    indices[i++] = index;
                }
            }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material);
        AddChild(new MeshInstance3D { Mesh = mesh });

        var body = new StaticBody3D { CollisionLayer = MapLayers.Ground, CollisionMask = 0 };
        body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = faces } });
        AddChild(body);
    }

    // Four invisible walls, so nothing can leave the map even if it climbs the rim.
    private void AddEdgeWalls()
    {
        const float inset = HalfSize - 20f;
        foreach (Vector3 inward in new[] { Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Back })
        {
            var body = new StaticBody3D { CollisionLayer = MapLayers.SolidObstacle, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D
            {
                Shape = new WorldBoundaryShape3D { Plane = new Plane(inward, -inset) },
            });
            AddChild(body);
        }
    }

    private static Color GroundColor(Vector3 p, Vector3 normal)
    {
        var low = new Color(0.42f, 0.36f, 0.24f);
        var high = new Color(0.72f, 0.62f, 0.42f);
        var steep = new Color(0.38f, 0.27f, 0.21f);
        Color ground = low.Lerp(high, Mathf.Clamp((p.Y + 50f) / 100f, 0f, 1f));
        // Patchy ground, so speed can be seen while driving.
        ground = ground.Darkened(0.1f + 0.1f * Lattice(Mathf.RoundToInt(p.X), Mathf.RoundToInt(p.Z)));
        return ground.Lerp(steep, Mathf.SmoothStep(0.97f, 0.88f, normal.Y));
    }

    // Smooth value noise in -1..1. Written here so the ground is the same on every machine.
    private static float Noise(float x, float z)
    {
        int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
        float fx = Fade(x - ix), fz = Fade(z - iz);
        return Mathf.Lerp(
            Mathf.Lerp(Lattice(ix, iz), Lattice(ix + 1, iz), fx),
            Mathf.Lerp(Lattice(ix, iz + 1), Lattice(ix + 1, iz + 1), fx), fz);
    }

    private static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

    private static float Lattice(int x, int z)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)z * 668265263u + 1274126177u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x7FFFFF - 1f;
        }
    }
}
