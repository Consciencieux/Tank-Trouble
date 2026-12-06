using Godot;

public partial class Projectile : CharacterBody2D
{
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
            var collision=MoveAndCollide(Direction*distance,false,.001f);
            if (collision==null) break;
            if(collision.GetCollider() is Tank tank) { hit(tank); return false; }
            var normal=collision.GetNormal();
            Direction=Direction.Bounce(normal).Normalized();
            distance=collision.GetRemainder().Length();
            Position+=normal*.02f;
        }
        QueueRedraw();
        return true;
    }
    public void Release()
    {
        OwnerTank.InFlight--;
        QueueFree();
    }
    public override void _Draw()
    {
        DrawLine(-Direction*9,Vector2.Zero,new Color("78866e"),4,true);
        DrawCircle(Vector2.Zero,Rules.ShotRadius+1,new Color("243331"),true,-1,true);
        DrawCircle(Vector2.Zero,Rules.ShotRadius-1,new Color("fff6b7"),true,-1,true);
    }
}
