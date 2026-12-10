using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class MatchController : Node2D
{
    public MatchRules Rules = null!;
    public MatchConfig Config = null!;
    public Bindings Inputs = null!;
    public Action<string> Sound = null!;
    public bool ReduceMotion;
    public List<Tank> Tanks { get; } = new();
    public List<Projectile> Shots { get; } = new();
    public RoundState State { get; private set; } = null!;
    public Arena Field { get; private set; } = null!;
    public float Clock { get; private set; }
    public float PhaseClock { get; private set; }
    public event Action? Changed;
    public event Action<Exception>? ModelFailed;
    private bool modelFailed;
    private int Decide(PolicyModel model,float[] board)
    {
        try { return PolicyDriver.Greedy(model.Predict(board)); }
        catch(Exception error)
        {
            if(!modelFailed)
            {
                modelFailed=true;
                Callable.From(()=>ModelFailed?.Invoke(error)).CallDeferred();
            }
            return 8;
        }
    }
    private Node2D world = null!;
    private Camera2D camera = null!;
    private Random sequence = null!, random = null!;
    private readonly List<PowerUp> pickups = new();
    public IReadOnlyList<PowerUp> Pickups => pickups;
    public event Action<Tank, Power>? PickedUp, PowerConsumed;
    private readonly Dictionary<string,PolicyModel> models=new();
    public void PrepareModels()
    {
        foreach(var seat in Config.Seats)
            if(seat.ModelPath is string path && !models.ContainsKey(path))
                models[path]=new PolicyModel(PolicyModel.Bytes(path));
    }
    public override void _Notification(int what)
    {
        if(what!=NotificationPredelete) return;
        foreach(var model in models.Values) model.Dispose();
        models.Clear();
    }
    private float untilPickup, shake;
    private readonly PackedScene TankScene = GD.Load<PackedScene>("res://scenes/Tank.tscn");
    private readonly PackedScene ShotScene = GD.Load<PackedScene>("res://scenes/Projectile.tscn");
    private readonly PackedScene ItemScene = GD.Load<PackedScene>("res://scenes/PowerUp.tscn");

    public override void _Ready()
    {
        ProcessMode=ProcessModeEnum.Pausable;
        sequence=new Random(Config.Seed);
        State=new RoundState(Config.Seats.Length);
        camera=new Camera2D();
        AddChild(camera);
        BeginRound();
    }
    private void BeginRound()
    {
        if(world!=null) { RemoveChild(world); world.QueueFree(); }
        world=new Node2D();
        AddChild(world);
        State.Begin();
        Clock=Config.Time; PhaseClock=Rules.Countdown;
        int seed=sequence.Next();
        random=new Random(seed);
        var size=Rules.Sizes[Config.Size];
        Field=new Arena { Layout=new Maze(size,Config.Loops,seed,Rules.CellSize), Rules=Rules };
        world.AddChild(Field);
        Vector2 board=(Vector2)size*Rules.CellSize;
        float zoom=Mathf.Min(894/(board.X+Rules.Wall),660/(board.Y+Rules.Wall));
        camera.Zoom=Vector2.One*zoom;
        camera.Position=board/2 - new Vector2(142,12)/zoom;
        Tanks.Clear(); pickups.Clear(); Shots.Clear(); untilPickup=Config.Items?0.4f:Rules.PickupInterval;
        var spawns=Field.Layout.Spawns(Config.Seats.Length,random);
        for (int i=0;i<spawns.Length;i++)
        {
            var seat=Config.Seats[i];
            var tank=TankScene.Instantiate<Tank>();
            tank.Id=i; tank.Mark=seat.Color; tank.Rules=Rules;
            tank.Position=Field.Layout.Center(spawns[i]);
            var exits=Field.Layout.Neighbors[spawns[i]];
            tank.Rotation=tank.Position.AngleToPoint(Field.Layout.Center(exits[random.Next(exits.Count)]));
            int controllerSeed=seat.Source==Source.Bot ? random.Next() : 0;
            if(seat.ModelPath is string path)
            {
                var model=models[path];
                tank.Driver=new PolicyDriver(new BoardObservation(this,tank),board=>Decide(model,board));
            }
            else tank.Driver=seat.Source==Source.Bot ? new BotController(this,tank,seat.Difficulty,new Random(controllerSeed)) : new HumanController(seat,Inputs);
            world.AddChild(tank);
            Tanks.Add(tank);
        }
        Inputs.Clear();
        Changed?.Invoke();
    }
    public override void _PhysicsProcess(double delta)
    {
        float dt=(float)delta;
        if(State.Phase==Phase.Finished || modelFailed) return;
        shake=Mathf.Max(0,shake-dt*18);
        camera.Offset=ReduceMotion?Vector2.Zero:new Vector2(Mathf.Sin(shake*11),Mathf.Cos(shake*13))*shake;
        if(State.Phase==Phase.Countdown)
        {
            int previous=Mathf.CeilToInt(PhaseClock);
            PhaseClock-=dt;
            if(PhaseClock<=0) { State.Phase=Phase.Playing; Inputs.Clear(); Sound("go"); }
            else if(previous!=Mathf.CeilToInt(PhaseClock)) Sound("tick");
        }
        else if(State.Phase==Phase.Resolving)
        {
            if((PhaseClock-=dt)<=0)
            {
                if(State.Scores.Max()>=Config.Goal) State.Phase=Phase.Finished;
                else BeginRound();
            }
        }
        else
        {
            var commands=new PlayerCommand[Tanks.Count];
            foreach(int i in State.Alive) commands[i]=Tanks[i].Driver.Read(dt);
            foreach(int i in State.Alive) Tanks[i].Move(commands[i],dt);
            foreach(int i in State.Alive) if(commands[i].FirePressed) Fire(Tanks[i]);
            var hits=new HashSet<int>();
            for(int i=Shots.Count-1;i>=0;i--)
            {
                if(Shots[i].Tick(dt,t=>{
                    if(t.Effect==Power.Shield) { PowerConsumed?.Invoke(t,Power.Shield); t.Equip(Power.None); Sound("pickup"); }
                    else hits.Add(t.Id);
                })) continue;
                Shots[i].Release(); Shots.RemoveAt(i);
            }
            foreach(int i in hits)
            {
                var t=Tanks[i];
                if(!ReduceMotion) world.AddChild(new Impact { Position=t.Position, Ink=Tank.Inks[t.Mark] });
                t.Eliminate(); shake=ReduceMotion?0:2; Sound("out");
            }
            Clock=Mathf.Max(0,Clock-dt);
            if(State.Resolve(hits,Clock<=0))
            {
                PhaseClock=Rules.Settlement;
                foreach(var shot in Shots) shot.Release();
                Shots.Clear();
                foreach(var p in pickups) p.QueueFree();
                pickups.Clear();
                foreach(var t in Tanks) t.Equip(Power.None);
            }
            else if(Config.Items) TickItems(dt);
        }
        Changed?.Invoke();
    }
    public bool ClearLine(Vector2 from,Vector2 to,float radius=0)
    {
        var space=GetWorld2D().DirectSpaceState;
        if(radius<=0) return space.IntersectRay(PhysicsRayQueryParameters2D.Create(from,to,1)).Count==0;
        using var circle=new CircleShape2D {Radius=radius};
        using var query=new PhysicsShapeQueryParameters2D {Shape=circle,CollisionMask=1,Transform=new Transform2D(0,from),Motion=to-from};
        return space.CastMotion(query)[0]>=1;
    }
    private void Fire(Tank tank)
    {
        if(tank.FireWait>0 || tank.InFlight>=Rules.Capacity) return;
        bool burst=tank.Effect==Power.Burst, laser=tank.Effect==Power.Laser;
        int before=tank.InFlight;
        // MoveAndCollide can leave the physics body at the previous position until transforms flush.
        var physicsPosition=PhysicsServer2D.BodyGetState(tank.GetRid(), PhysicsServer2D.BodyState.Transform)
            .AsTransform2D().Origin;
        var launchFrom=tank.GlobalPosition;
        float launchSeparation=tank.Rules.TankRadius+Rules.ShotRadius+.1f;
        float launchSeparationSquared=launchSeparation*launchSeparation;
        foreach(float angle in burst?new[]{0f,-.5f,.5f}:new[]{0f})
        {
            if(tank.InFlight>=Rules.Capacity) break;
            var direction=tank.Facing.Rotated(angle);
            Vector2 origin=launchFrom;
            bool placed=false;
            for(float extra=0;extra<=24 && !placed;extra+=4)
            {
                origin=launchFrom+direction*(Rules.Muzzle+extra);
                if(origin.DistanceSquaredTo(physicsPosition)<=launchSeparationSquared ||
                   origin.DistanceSquaredTo(launchFrom)<=launchSeparationSquared) continue;
                if(!ClearLine(launchFrom,origin,Rules.ShotRadius)) continue;
                using var circle=new CircleShape2D { Radius=Rules.ShotRadius };
                using var query=new PhysicsShapeQueryParameters2D {Shape=circle,CollisionMask=1,Transform=new Transform2D(0,origin)};
                if(GetWorld2D().DirectSpaceState.IntersectShape(query,1).Count>0) continue;
                placed=true;
            }
            if(!placed) continue;
            var shot=ShotScene.Instantiate<Projectile>();
            shot.OwnerTank=tank; shot.Position=world.ToLocal(origin); shot.Direction=direction; shot.Life=Rules.ShotLife;
            world.AddChild(shot); Shots.Add(shot);
        }
        if(tank.InFlight==before) return;
        tank.Fired();
        if(burst || laser) { PowerConsumed?.Invoke(tank,tank.Effect); tank.Effect=Power.None; }
        Sound("fire");
    }
    private void TickItems(float dt)
    {
        for(int i=pickups.Count-1;i>=0;i--)
        {
            var p=pickups[i];
            var taker=Tanks.FirstOrDefault(t=>t.Visible && t.Position.DistanceTo(p.Position)<Rules.TankRadius+10);
            if(taker!=null) { taker.Equip(p.Kind); PickedUp?.Invoke(taker,p.Kind); Sound("pickup"); }
            else if((p.Life-=dt)>0) continue;
            p.QueueFree(); pickups.RemoveAt(i);
        }
        if((untilPickup-=dt)>0) return;
        untilPickup=Rules.PickupInterval;
        if(pickups.Count>=Rules.PickupLimit) return;
        var cells=Enumerable.Range(0,Field.Layout.Count).Where(i=>Tanks.All(t=>!t.Visible || Field.Layout.At(t.Position)!=i)
            && pickups.All(p=>Field.Layout.At(p.Position)!=i)).ToArray();
        if(cells.Length==0) return;
        var item=ItemScene.Instantiate<PowerUp>();
        item.Kind=(Power)random.Next(1,5); item.Life=Rules.PickupLife; item.ZIndex=2;
        item.Position=Field.Layout.Center(cells[random.Next(cells.Length)]);
        world.AddChild(item); pickups.Add(item);
    }
}
public partial class Impact : Node2D
{
    public Color Ink;
    private float age;
    public override void _PhysicsProcess(double dt) { age+=(float)dt; if(age>.36f) QueueFree(); else QueueRedraw(); }
    public override void _Draw()
    {
        for(int i=0;i<8;i++)
        {
            var dir=Vector2.Right.Rotated(i*Mathf.Tau/8);
            DrawLine(dir*(12+age*80),dir*(22+age*60),Ink,3,true);
        }
    }
}
