using Godot;

namespace MovingCities;

/// <summary>Puts every child of Target on the ground at load, for things placed as if the map were flat.</summary>
public partial class GroundSnap : Node
{
    [Export] public Node Target { get; set; } = null!;

    public override void _Ready()
    {
        foreach (Node child in Target.GetChildren())
        {
            if (child is not Node3D node) continue;
            Vector3 p = node.GlobalPosition;
            node.GlobalPosition = new Vector3(p.X, Terrain.Height(p.X, p.Z), p.Z);
        }
    }
}
