using Godot;

public partial class WallContact : Node2D
{
    private Tank tank = null!;
    private int tick;
    private Vector2 contact;
    private Vector2 beforeTurn;

    public override void _Ready()
    {
        var wall = new StaticBody2D { Position = new Vector2(0, 300), CollisionLayer = 1 };
        wall.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(8, 1200) } });
        AddChild(wall);
        tank = new Tank {
            Rules = GD.Load<MatchRules>("res://resources/MatchRules.tres"),
            Position = new Vector2(60, 400),
            Rotation = Mathf.DegToRad(-135)
        };
        AddChild(tank);
    }

    public override void _PhysicsProcess(double delta)
    {
        tick++;
        if (tick <= 120)
        {
            tank.Move(new PlayerCommand(1, 0, false), (float)delta);
            if (tick == 50) contact = tank.Position;
            if (tick == 120)
            {
                float drift = tank.Position.DistanceTo(contact);
                GD.Print($"Diagonal wall contact: drift={drift:F3} over 70 physics ticks");
                if (Math.Abs(contact.X - 26) > .3f || drift > .1f) { Fail("Forward pressure moved the hull along the wall."); return; }
            }
        }
        else if (tick <= 144)
        {
            tank.Move(new PlayerCommand(-1, 0, false), (float)delta);
            if (tick == 144 && tank.Position.X <= contact.X + 10) Fail("Reverse did not clear the wall.");
        }
        else
        {
            tank.Move(new PlayerCommand(0, 1, false), (float)delta);
            if (tick == 155) beforeTurn = tank.Position;
            if (tick == 179)
            {
                if (tank.Position.DistanceTo(beforeTurn) > .1f || tank.Rotation <= -2) { Fail("Stationary steering failed."); return; }
                GD.Print("Reverse and stationary steering passed.");
                GetTree().Quit();
            }
        }
    }

    private void Fail(string message) { GD.PushError(message); GetTree().Quit(1); }
}
