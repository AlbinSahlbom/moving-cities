using Godot;

namespace MovingCities;

/// <summary>
/// The only place that stores scrap and fuel. Put it as a child of the city.
/// Everything else calls the methods here and listens to the signals.
/// </summary>
[GlobalClass]
public partial class Cargo : Node
{
    [Signal] public delegate void ChangedEventHandler();

    /// <summary>Something did not fit. The text is ready to show to the player.</summary>
    [Signal] public delegate void RefusedEventHandler(string reason);

    [Export] public CargoSettings Settings { get; set; } = new();

    public int Scrap { get; private set; }
    public float Fuel { get; private set; }

    // Copied from Settings, so upgrades can raise them without changing the saved file.
    public int HoldCapacity { get; private set; }
    public float FuelTankSize { get; private set; }

    public bool IsFuelOut => Fuel <= 0f;

    /// <summary>Multiply the city's top speed by this: 1 with fuel, 0.2 without.</summary>
    public float TopSpeedFactor => IsFuelOut ? Settings.EmptyFuelSpeedFactor : 1f;

    public int HoldUsed => Scrap + (Settings.FuelUsesHold ? Mathf.CeilToInt(Fuel) : 0);
    public int HoldFree => Mathf.Max(0, HoldCapacity - HoldUsed);

    public override void _Ready()
    {
        HoldCapacity = Settings.HoldCapacity;
        FuelTankSize = Settings.FuelTankSize;
        Scrap = Mathf.Clamp(Settings.StartScrap, 0, HoldCapacity);
        Fuel = Mathf.Clamp(Settings.StartFuel, 0f, FuelLimit());
        EmitSignal(SignalName.Changed);
    }

    /// <summary>Loads as much scrap as fits and returns how much was loaded.</summary>
    public int AddScrap(int amount)
    {
        if (amount <= 0) return 0;
        int loaded = Mathf.Min(amount, HoldFree);
        if (loaded > 0)
        {
            Scrap += loaded;
            EmitSignal(SignalName.Changed);
        }
        if (loaded < amount)
            EmitSignal(SignalName.Refused,
                $"Hold full ({HoldUsed} / {HoldCapacity}). {amount - loaded} scrap left on the ground.");
        return loaded;
    }

    /// <summary>Takes as much fuel as fits and returns how much was taken.</summary>
    public float AddFuel(float amount)
    {
        if (amount <= 0f) return 0f;
        float taken = Mathf.Min(amount, Mathf.Max(0f, FuelLimit() - Fuel));
        if (taken > 0f)
        {
            Fuel += taken;
            EmitSignal(SignalName.Changed);
        }
        if (taken < amount)
        {
            string why = Fuel >= FuelTankSize ? "Fuel tank full" : $"Hold full ({HoldUsed} / {HoldCapacity})";
            EmitSignal(SignalName.Refused, $"{why}. {Mathf.CeilToInt(amount - taken)} fuel left on the ground.");
        }
        return taken;
    }

    /// <summary>Removes scrap (dropping cargo, buying things) and returns how much was removed.</summary>
    public int RemoveScrap(int amount)
    {
        int removed = Mathf.Clamp(amount, 0, Scrap);
        if (removed > 0)
        {
            Scrap -= removed;
            EmitSignal(SignalName.Changed);
        }
        return removed;
    }

    public void BurnFuel(float amount)
    {
        if (amount <= 0f || IsFuelOut) return;
        Fuel = Mathf.Max(0f, Fuel - amount);
        EmitSignal(SignalName.Changed);
    }

    /// <summary>For hold upgrades.</summary>
    public void SetHoldCapacity(int capacity)
    {
        HoldCapacity = Mathf.Max(0, capacity);
        EmitSignal(SignalName.Changed);
    }

    /// <summary>Finds the cargo that belongs to a city, or null for anything without one.</summary>
    public static Cargo? FindOn(Node owner)
    {
        foreach (Node child in owner.GetChildren())
            if (child is Cargo cargo) return cargo;
        return null;
    }

    private float FuelLimit() =>
        Settings.FuelUsesHold ? Mathf.Min(FuelTankSize, Mathf.Max(0, HoldCapacity - Scrap)) : FuelTankSize;
}
