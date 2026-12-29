using Godot;

namespace MovingCities;

public enum PickupKind { Scrap, Fuel }

/// <summary>Scrap or fuel on the ground. What does not fit in the city stays here.</summary>
[GlobalClass]
public partial class Pickup : Area3D
{
    [Export] public PickupKind Kind { get; set; } = PickupKind.Scrap;
    [Export] public float Amount { get; set; } = 20f;

    public override void _Ready() => BodyEntered += OnBodyEntered;

    private void OnBodyEntered(Node3D body)
    {
        if (IsQueuedForDeletion() || Cargo.FindOn(body) is not { } cargo) return;

        Amount -= Kind == PickupKind.Scrap
            ? cargo.AddScrap(Mathf.RoundToInt(Amount))
            : cargo.AddFuel(Amount);

        if (Amount <= 0.001f) QueueFree();
    }
}
