using Godot;

public partial class Projectile : CharacterBody2D
{
    private const float CollisionMargin = .001f;
    private const float BounceSeparation = .02f;
    public Tank OwnerTank = null!;
    public Vector2 Direction;
    public float Life;
    private MatchRules Rules => OwnerTank.Rules;
    public override void _Ready()
    {
        CollisionLayer=0; CollisionMask=3; ZIndex=4;
        AddChild(new CollisionShape2D { Shape=new CircleShape2D { Radius=Rules.ShotRadius } });
        OwnerTank.InFlight++;
    }
    public bool Tick(float dt,Action<Tank> hit)
    {
        if((Life-=dt)<=0) return false;
        float distance=Rules.ShotSpeed*dt;
        for (int i=0;i<5 && distance>.001f;i++)
        {
            var collision=MoveAndCollide(Direction*distance,false,CollisionMargin);
            if (collision==null) break;
            if(collision.GetCollider() is Tank tank) { hit(tank); return false; }
            var normal=collision.GetNormal();
            Direction=Direction.Bounce(normal).Normalized();
            distance=collision.GetRemainder().Length();
            Position+=normal*BounceSeparation;
        }
        QueueRedraw();
        return true;
    }

    public (float Time, Vector2 Direction, Vector2 Center)? PredictHit(Tank target, float horizon)
    {
        float remaining = Mathf.Min(Life, horizon) * Rules.ShotSpeed;
        float reach = remaining + Rules.ShotRadius + Rules.TankRadius;
        if (remaining <= 0 || GlobalPosition.DistanceSquaredTo(target.GlobalPosition) > reach * reach)
            return null;

        Vector2 position = GlobalPosition;
        Vector2 direction = Direction;
        float travelled = 0;
        using var collision = new KinematicCollision2D();
        for (int segment = 0; segment < 3 && remaining > .001f; segment++)
        {
            var start = new Transform2D(GlobalRotation, position);
            if (!TestMove(start, direction * remaining, collision, CollisionMargin)) return null;
            var travel = collision.GetTravel();
            position += travel;
            travelled += travel.Length();
            // A shot stops at the first tank it reaches.
            if (collision.GetCollider() is Tank tank)
                return tank == target ? (travelled / Rules.ShotSpeed, direction, position) : null;
            var normal = collision.GetNormal();
            direction = direction.Bounce(normal).Normalized();
            remaining = collision.GetRemainder().Length();
            position += normal * BounceSeparation;
        }
        return null;
    }
    public void Release()
    {
        OwnerTank.InFlight--;
        QueueFree();
    }
    public override void _Draw()
    {
        DrawLine(-Direction*9,Vector2.Zero,Skin.Ink,4,true);
        DrawCircle(Vector2.Zero,Rules.ShotRadius+1,Skin.Ink,true,-1,true);
    }
}
