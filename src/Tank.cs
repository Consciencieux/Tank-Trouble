using Godot;

public enum Power { None, Shield, Boost, Burst }
public partial class Tank : CharacterBody2D
{
    public static readonly Color[] Inks = [new("9dd847"),new("f49061"),new("56b6d3"),new("bf8cdc")];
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
        var ink=new Color("1d3232");
        var color=Inks[Mark];
        DrawCircle(new Vector2(2,3),21,new Color("52635180"),true,-1,true);
        foreach (int sign in new[]{-1,1})
        {
            float y=sign*13;
            DrawRect(new Rect2(-16,y-5,32,10),ink);
            for(int i=-13;i<16;i+=6) DrawRect(new Rect2(i,y-3,3,6),color.Darkened(.28f));
        }
        DrawColoredPolygon([new(-18,-10),new(10,-13),new(18,-8),new(18,8),new(10,13),new(-18,10)],color);
        DrawCircle(Vector2.Zero,11,ink,true,-1,true);
        DrawLine(new(4,0),new(Rules.Muzzle-3*recoil,0),ink,9,true);
        DrawLine(new(11,0),new(Rules.Muzzle-3*recoil,0),color,4,true);
        DrawSetTransform(Vector2.Zero,-Rotation);
        DrawString(ThemeDB.FallbackFont,new(-9,5),(Mark+1).ToString(),HorizontalAlignment.Center,18,14,Colors.White);
        if(Effect==Power.Shield) DrawArc(Vector2.Zero,26,0,Mathf.Tau,48,new Color("38b6bd"),3,true);
    }
}
