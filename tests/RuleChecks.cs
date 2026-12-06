using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class RuleChecks : Node
{
    public override void _Ready()
    {
        try
        {
            var rules=GD.Load<MatchRules>("res://resources/MatchRules.tres");
            foreach(var size in rules.Sizes)
                foreach(int loops in new[]{0,20,40})
                    for(int seed=0;seed<12;seed++) CheckMaze(size,loops,seed,rules.CellSize);
            var round=new RoundState(2);
            round.Begin(); round.Phase=Phase.Playing;
            Require(round.Resolve([0,1],false) && round.Winner<0 && round.Scores.Sum()==0,"simultaneous eliminations");
            round.Begin(); round.Phase=Phase.Playing;
            Require(round.Resolve([],true) && round.Winner<0,"timeout draw");
            for(int i=1;i<=rules.Goal;i++)
            {
                round.Begin(); round.Phase=Phase.Playing;
                Require(round.Alive.Count==2 && round.Resolve([1],false),"new round");
                Require(!round.Resolve([],true) && round.Scores[0]==i,"one point per round");
            }
            Require(new RoundState(2).Scores.Sum()==0,"new match");
            GD.Print("Maze topology, spawns and round scoring passed.");
            GetTree().Quit();
        }
        catch(Exception error) { GD.PushError(error.Message); GetTree().Quit(1); }
    }
    private static void CheckMaze(Vector2I size,int loops,int seed,float cell)
    {
        var maze=new Maze(size,loops,seed,cell);
        var repeat=new Maze(size,loops,seed,cell);
        var edges=maze.Walls.ToHashSet();
        Require(edges.SetEquals(repeat.Walls) && edges.Count==maze.Walls.Count,"wall identity");
        for(int x=0;x<size.X;x++) foreach(int y in new[]{0,size.Y})
            Require(edges.Contains(new(new(x,y),new(x+1,y))),"horizontal boundary");
        for(int y=0;y<size.Y;y++) foreach(int x in new[]{0,size.X})
            Require(edges.Contains(new(new(x,y),new(x,y+1))),"vertical boundary");
        var visited=new HashSet<int>{0};
        var pending=new Queue<int>(); pending.Enqueue(0);
        while(pending.TryDequeue(out int id))
            foreach(int neighbor in maze.Neighbors[id]) if(visited.Add(neighbor)) pending.Enqueue(neighbor);
        var spawns=maze.Spawns(4,new Random(seed));
        Require(visited.Count==maze.Count && spawns.Distinct().Count()==4 && spawns.All(visited.Contains),"reachable spawns");
        maze.Routes.Dispose(); repeat.Routes.Dispose();
    }
    private static void Require(bool ok,string scenario)
    {
        if(!ok) throw new InvalidOperationException("Rule check failed: "+scenario);
    }
}
