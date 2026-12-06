using Godot;

[GlobalClass]
public partial class MatchRules : Resource
{
    [Export] public Godot.Collections.Array<Vector2I> Sizes { get; set; } = [new(7,5), new(9,7), new(11,9)];
    [Export] public float CellSize { get; set; } = 96;
    [Export] public float Wall { get; set; } = 8;
    [Export] public float TankRadius { get; set; } = 22;
    [Export] public float Forward { get; set; } = 145;
    [Export] public float Reverse { get; set; } = 110;
    [Export] public float TurnDegrees { get; set; } = 180;
    [Export] public float Acceleration { get; set; } = 900;
    [Export] public float Brake { get; set; } = 1100;
    [Export] public float ShotRadius { get; set; } = 4;
    [Export] public float ShotSpeed { get; set; } = 330;
    [Export] public float ShotLife { get; set; } = 7;
    [Export] public float Muzzle { get; set; } = 27;
    [Export] public float Cooldown { get; set; } = .28f;
    [Export] public int Capacity { get; set; } = 5;
    [Export] public int Goal { get; set; } = 5;
    [Export] public int Seconds { get; set; } = 90;
    [Export] public int Loops { get; set; } = 20;
    [Export] public float Countdown { get; set; } = 3;
    [Export] public float Settlement { get; set; } = 2;
    [Export] public float PickupInterval { get; set; } = 12;
    [Export] public float PickupLife { get; set; } = 10;
    [Export] public int PickupLimit { get; set; } = 2;
    [Export] public float ShieldLife { get; set; } = 8;
    [Export] public float BoostLife { get; set; } = 5;
    [Export] public float BoostFactor { get; set; } = 1.25f;
    [Export] public float[] ThinkInterval { get; set; } = [.25f,.15f,.1f];
}
