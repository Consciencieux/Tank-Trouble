using Godot;

public enum Power { None, Shield, Boost, Burst, Laser }
public partial class Tank : CharacterBody2D
{
    public static readonly Color[] Inks = [new("008cea"),new("00a25f"),new("a462d8"),new("dd5ca5")];
    public int Id, Mark;
    public MatchRules Rules = null!;
    public IPlayerController Driver = null!;
    public Power Effect;
    public float EffectTime, FireWait, Speed;
    public int InFlight;
    public Vector2 Facing => Vector2.Right.Rotated(Rotation);
    private float recoil;
    public override void _Ready()
    {
        MotionMode=MotionModeEnum.Floating;
        CollisionLayer=2; CollisionMask=3;
        AddChild(new CollisionShape2D { Shape=new CircleShape2D { Radius=Rules.TankRadius } });
        ZIndex=3;
    }
    public void Move(PlayerCommand cmd,float dt)
    {
        FireWait-=dt; recoil=Mathf.Max(0,recoil-dt*7);
        if(Effect is Power.Shield or Power.Boost && (EffectTime-=dt)<=0) Effect=Power.None;
        Rotation += cmd.Turn*Mathf.DegToRad(Rules.TurnDegrees)*dt;
        float target=cmd.Throttle*(cmd.Throttle>=0?Rules.Forward:Rules.Reverse)*(Effect==Power.Boost?Rules.BoostFactor:1);
        Speed=Mathf.MoveToward(Speed,target,(target==0?Rules.Brake:Rules.Acceleration)*dt);
        Velocity=Facing*Speed;
        // The tracks only drive along the hull. Discard blocked travel at first contact.
        var motion = Velocity * dt;
        if (!motion.IsZeroApprox())
        {
            if (TestMove(GlobalTransform, motion))
            {
                Speed = 0;
                Velocity = Vector2.Zero;
            }
            else
            {
                MoveAndCollide(motion);
            }
        }
        QueueRedraw();
    }
    public void Equip(Power power)
    {
        Effect=power;
        EffectTime=power==Power.Shield?Rules.ShieldLife:Rules.BoostLife;
        QueueRedraw();
    }
    public void Fired() { FireWait=Rules.Cooldown; recoil=1; }
    public void Eliminate()
    {
        Hide(); CollisionLayer=0; CollisionMask=0;
    }
    public override void _Draw()
    {
        var ink=Skin.Ink;
        var color=Inks[Mark];
        DrawCircle(new Vector2(2,3),21,new Color(0,0,0,.12f),true,-1,true);
        foreach (int sign in new[]{-1,1})
        {
            float y=sign*13;
            DrawRect(new Rect2(-16,y-5,32,10),ink);
            for(int i=-13;i<16;i+=6) DrawRect(new Rect2(i,y-3,3,6),color);
        }
        DrawColoredPolygon([new(-18,-10),new(10,-13),new(18,-8),new(18,8),new(10,13),new(-18,10)],color);
        DrawCircle(Vector2.Zero,11,ink,true,-1,true);
        DrawLine(new(4,0),new(Rules.Muzzle-3*recoil,0),ink,9,true);
        DrawLine(new(11,0),new(Rules.Muzzle-3*recoil,0),color,4,true);
        if(Effect==Power.Laser) DrawAim(color);
        if(Effect==Power.Boost) foreach(int sign in new[]{-1,1})
        {
            float y=sign*7;
            DrawLine(new(-20,y),new(-36,y),Skin.Light,3,true);
        }
        if(Effect==Power.Burst) foreach(float angle in new[]{-.5f,0f,.5f})
        {
            var dir=Vector2.Right.Rotated(angle);
            DrawLine(dir*16,dir*30,Skin.Light,2,true);
        }
        DrawSetTransform(Vector2.Zero,-Rotation);
        DrawString(ThemeDB.FallbackFont,new(-9,5),(Mark+1).ToString(),HorizontalAlignment.Center,18,14,Skin.Light);
        if(Effect==Power.Shield) DrawArc(Vector2.Zero,26,0,Mathf.Tau,48,Skin.Light,3,true);
    }
    private void DrawAim(Color color)
    {
        var points=AimPath();
        for(int i=1;i<points.Count;i++)
        {
            DrawLine(ToLocal(points[i-1]),ToLocal(points[i]),color,2,true);
            if(i<points.Count-1) DrawCircle(ToLocal(points[i]),2.5f,color,true,-1,true);
        }
    }
    public System.Collections.Generic.List<Vector2> AimPath()
    {
        var space=GetWorld2D().DirectSpaceState;
        var dir=Facing;
        var from=GlobalPosition+dir*Rules.Muzzle;
        var points=new System.Collections.Generic.List<Vector2>{from};
        float remain=Rules.ShotSpeed*Rules.ShotLife;
        for(int bounce=0;bounce<12 && remain>2f;bounce++)
        {
            var hit=space.IntersectRay(PhysicsRayQueryParameters2D.Create(from,from+dir*remain,1));
            if(hit.Count==0)
            {
                points.Add(from+dir*remain);
                break;
            }
            var normal=hit["normal"].AsVector2().Normalized();
            var point=hit["position"].AsVector2();
            if(from.DistanceTo(point)<1f) break;
            var center=point-dir*Mathf.Min(Rules.ShotRadius,from.DistanceTo(point)*.9f);
            if(from.DistanceTo(center)<1f) break;
            points.Add(center);
            remain-=from.DistanceTo(center);
            dir=dir.Bounce(normal).Normalized();
            from=center+normal*1.5f;
        }
        return points;
    }
}
