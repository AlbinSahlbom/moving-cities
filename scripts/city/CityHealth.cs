using Godot;

namespace MovingCities;

/// <summary>
/// Child of the city and the only place that stores its health. Rocks cost health by how fast
/// the city drives into them. Other sources of damage can call Damage.
/// </summary>
[GlobalClass]
public partial class CityHealth : Node
{
    [Signal] public delegate void ChangedEventHandler();
    [Signal] public delegate void DamagedEventHandler(float amount);

    /// <summary>Health reached zero. Sent once.</summary>
    [Signal] public delegate void DestroyedEventHandler();

    [Export] public HealthSettings Settings { get; set; } = new();

    public float Health { get; private set; }
    public float MaxHealth => Settings.MaxHealth;
    public bool IsDestroyed => Health <= 0f;

    private float _sinceTouch = float.MaxValue;
    private float _costOfThisHit;

    public override void _Ready()
    {
        Health = MaxHealth;
        GetParent<City>().TouchedRock += OnTouchedRock;
        EmitSignal(SignalName.Changed);
    }

    public override void _PhysicsProcess(double delta) => _sinceTouch += (float)delta;

    public void Damage(float amount)
    {
        if (amount <= 0f || IsDestroyed) return;
        Health = Mathf.Max(0f, Health - amount);
        EmitSignal(SignalName.Changed);
        EmitSignal(SignalName.Damaged, amount);
        if (IsDestroyed) EmitSignal(SignalName.Destroyed);
    }

    public float DamageAt(float impactSpeed) =>
        Mathf.Max(0f, impactSpeed - Settings.SafeImpactSpeed) * Settings.DamagePerSpeed;

    // Scraping along a rock touches it on many frames. It is one hit, and costs as much as its hardest touch.
    private void OnTouchedRock(float impactSpeed)
    {
        if (_sinceTouch > Settings.NewHitDelay) _costOfThisHit = 0f;
        _sinceTouch = 0f;

        float cost = DamageAt(impactSpeed);
        if (cost <= _costOfThisHit) return;
        float extra = cost - _costOfThisHit;
        _costOfThisHit = cost;
        Damage(extra);
    }

    public static CityHealth? FindOn(Node owner)
    {
        foreach (Node child in owner.GetChildren())
            if (child is CityHealth health) return health;
        return null;
    }
}
