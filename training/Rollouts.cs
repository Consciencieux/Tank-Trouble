using Godot;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public sealed record RolloutJob(string Mode,string Output,string Model,string Opponent,int Seed,int Matches,
    int Size,int Players,int Goal,int Difficulty,bool Items,bool Swap,bool Pair,int MaxRounds=100,bool HideItems=false);

public partial class Rollouts : Node
{
    private RolloutJob job=null!;
    private MatchController match=null!;
    private PolicyModel? learner, opponent;
    private MatchRules rules=null!;
    private readonly Bindings bindings=new();
    private BinaryWriter? samples;
    private readonly List<object> results=new();
    private int number,seat,round,wins,losses,draws,boostTicks;
    private int[] pickups=new int[5],uses=new int[5];
    private readonly List<(float[] Board,int Action)> trajectory=new();
    private Random choice=null!;
    public override void _Ready()
    {
        try
        {
            job=JsonSerializer.Deserialize<RolloutJob>(File.ReadAllText(OS.GetCmdlineUserArgs().Single()))!;
            bindings.Apply();
            if(job.Mode!="demo") learner=new PolicyModel(File.ReadAllBytes(job.Model));
            if(job.Opponent!="") opponent=new PolicyModel(File.ReadAllBytes(job.Opponent));
            if(job.Mode!="eval") samples=new BinaryWriter(File.Create(job.Output+".bin"));
            rules=GD.Load<MatchRules>("res://resources/MatchRules.tres");
            Setup();
        }
        catch(Exception e) { Fail(e); }
    }
    private void Setup()
    {
        int seed=job.Seed+(job.Pair?number/2:number);
        int count=job.Players==0?2+number%3:job.Players;
        seat=(number+(job.Swap?1:0))%count;
        choice=new Random(seed^0x41c926);
        var seats=Enumerable.Range(0,count).Select(i=>new Seat(i,Source.Bot,0,job.Difficulty)).ToArray();
        match=new MatchController
        {
            Config=new(seats,job.Size<0?seed%3:job.Size,20,job.Goal,90,seed,job.Items),
            Rules=rules, Inputs=bindings, Sound=_=>{}, ReduceMotion=true
        };
        round=0; wins=losses=draws=boostTicks=0;
        pickups=new int[5]; uses=new int[5];
        AddChild(match);
        match.PickedUp+=(t,p)=>{if(t.Id==seat) pickups[(int)p]++;};
        match.PowerConsumed+=(t,p)=>{if(t.Id==seat) uses[(int)p]++;};
        match.Changed+=Advance;
        Attach();
    }
    private void Attach()
    {
        round=match.State.Number;
        var tank=match.Tanks[seat];
        tank.Driver=new PolicyDriver(new BoardObservation(match,tank),Choose);
        if(opponent!=null)
            foreach(var other in match.Tanks.Where(t=>t!=tank))
                other.Driver=new PolicyDriver(new BoardObservation(match,other),b=>PolicyDriver.Greedy(opponent.Predict(b)));
    }
    // Demonstrations are used for warm-start only. The shipped policy never invokes this controller.
    private static int Demonstrate(float[] b)
    {
        bool seek=b[25]>0 && b[4]>0 && (b[13]==0 || b[20]<.12f) && b[24]<.55f;
        bool engage=!seek && b[13]>0;
        int target=seek?22:engage?10:14;
        float angle=Mathf.Atan2(b[target+1],b[target]);
        int turn=Mathf.Abs(angle)>.095f?Math.Sign(angle):0;
        int drive=Mathf.Abs(angle)<.76f?1:0;
        if(engage && b[12]<.31f) drive=0;
        if(b[30]>0 && b[33]<.85f)
        {
            int escape=b[31]>=0?1:-1;
            if((escape>0?b[35]:b[36])>0) drive=escape;
        }
        bool fire=b[1]<.13f && b[2]<1 && (b[34]>0 || b[13]>0 && b[10]>.99f);
        return ((drive+1)*3+turn+1)*2+(fire?1:0);
    }
    private int Choose(float[] board)
    {
        int action;
        if(job.Mode=="demo") action=Demonstrate(board);
        else
        {
            if(job.HideItems) { Array.Clear(board,18,12); Array.Clear(board,190,14); }
            var logits=learner!.Predict(board);
            action=PolicyDriver.Greedy(logits);
            if(job.Mode=="ppo")
            {
                double max=logits.Max();
                var weights=logits.Select(x=>Math.Exp(x-max)).ToArray();
                double sample=choice.NextDouble()*weights.Sum();
                for(int i=0;i<weights.Length;i++)
                    if((sample-=weights[i])<=0) { action=i; break; }
            }
        }
        int label=job.Mode=="dagger"?Demonstrate(board):action;
        if(samples!=null) trajectory.Add(((float[])board.Clone(),label));
        if(job.Mode=="dagger" && choice.NextDouble()<.2) return label;
        return action;
    }
    private bool settled,ending;
    private void Advance()
    {
        try
        {
            if(ending) return;
            if(round!=match.State.Number) { settled=false; Attach(); }
            var tank=match.Tanks[seat];
            if(match.State.Phase==Phase.Playing && tank.Visible && tank.Effect==Power.Boost && Math.Abs(tank.Speed)>5) boostTicks++;
            if(match.State.Phase==Phase.Resolving && !settled)
            {
                settled=true;
                int winner=match.State.Winner;
                int reward=winner<0?0:winner==seat?1:-1;
                if(reward>0) wins++; else if(reward<0) losses++; else draws++;
                if(samples!=null)
                    for(int i=0;i<trajectory.Count;i++)
                    {
                        var step=trajectory[i];
                        samples.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(step.Board.AsSpan()));
                        samples.Write(step.Action);
                        samples.Write(i==trajectory.Count-1?reward:0);
                        samples.Write(i==trajectory.Count-1?1:0);
                    }
                trajectory.Clear();
                if(match.State.Scores.Max()>=job.Goal || round>=job.MaxRounds)
                {
                    ending=true;
                    results.Add(new {seed=match.Config.Seed,seat,players=match.Tanks.Count,wins,losses,draws,
                        result=match.State.Scores.Max()<job.Goal?0:match.State.Scores[seat]>=job.Goal?1:-1,pickups,uses,boostTicks});
                    Callable.From(NextMatch).CallDeferred();
                }
            }
        }
        catch(Exception e) { Fail(e); }
    }
    private void ReportProgress()
    {
        try
        {
            var path=job.Output+".progress";
            var temporary=path+".tmp";
            File.WriteAllText(temporary,$"{number+1}/{job.Matches}");
            File.Move(temporary,path,true);
        }
        catch(Exception) { }
    }
    private void NextMatch()
    {
        ReportProgress();
        match.Changed-=Advance;
        RemoveChild(match); match.QueueFree();
        if(++number<job.Matches) { ending=settled=false; Setup(); return; }
        samples?.Dispose(); samples=null;
        File.WriteAllText(job.Output+".json",JsonSerializer.Serialize(results));
        GetTree().Quit();
    }
    private void Fail(Exception error){ GD.PushError(error.ToString()); GetTree().Quit(1); }
    public override void _ExitTree(){ learner?.Dispose(); opponent?.Dispose(); samples?.Dispose(); }
}
