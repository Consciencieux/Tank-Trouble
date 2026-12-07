using Godot;
using System.Linq;

// Units and field order are the ONNX input contract; see the trainer README.
public sealed class BoardObservation
{
    public const int Summary = 40, Opponents = 3, Balls = 20, Items = 2;
    public const int MapOffset = Summary + Opponents*10 + Balls*6 + Items*7;
    public const int Width = MapOffset + 5*9*11;
    private readonly MatchController match;
    private readonly Tank self;
    private readonly float[] board = new float[Width];
    public BoardObservation(MatchController match, Tank self)
    {
        this.match = match;
        this.self = self;
        var maze = match.Field.Layout;
        for (int id=0; id<maze.Count; id++)
        {
            int pixel=id/maze.Size.X*11 + id%maze.Size.X;
            board[MapOffset+pixel]=1;
            foreach (int neighbor in maze.Neighbors[id])
            {
                int d=neighbor-id;
                int channel=d==1?1:d==maze.Size.X?2:d==-1?3:4;
                board[MapOffset+channel*99+pixel]=1;
            }
        }
    }
    private Vector2 Local(Vector2 v) => new(self.Facing.Dot(v), self.Facing.Cross(v));
    private void Pair(int at,Vector2 v) { board[at]=v.X; board[at+1]=v.Y; }
    private Vector2 Relative(Vector2 point) => Local(point-self.Position)/(match.Rules.CellSize*12);
    private void Target(int at,Vector2 target)
    {
        var layout=match.Field.Layout;
        var path=layout.Routes.GetIdPath(layout.At(self.Position),layout.At(target));
        bool visible=match.ClearLine(self.Position,target);
        Vector2 waypoint=target;
        if(!match.ClearLine(self.Position,target,match.Rules.TankRadius) && path.Length>1)
        {
            waypoint=layout.Center((int)path[1]);
            if(!match.ClearLine(self.Position,waypoint,match.Rules.TankRadius)) waypoint=layout.Center((int)path[0]);
        }
        Pair(at,Local((target-self.Position).Normalized()));
        board[at+2]=self.Position.DistanceTo(target)/(match.Rules.CellSize*12);
        board[at+3]=visible?1:0;
        Pair(at+4,Local((waypoint-self.Position).Normalized()));
        board[at+6]=path.Length/24f;
        board[at+7]=1;
    }
    public float[] Read()
    {
        Array.Clear(board,0,MapOffset);
        var rules=match.Rules;
        board[0]=self.Speed/rules.Forward;
        board[1]=Mathf.Clamp(self.FireWait/rules.Cooldown,0,1);
        board[2]=(float)self.InFlight/rules.Capacity;
        board[3]=match.Clock/match.Config.Time;
        board[4+(int)self.Effect]=1;
        board[9]=self.Effect is Power.Shield or Power.Boost?Mathf.Max(0,self.EffectTime)/rules.ShieldLife:0;
        var enemies=match.Tanks.Where(t=>t!=self && t.Visible).OrderBy(t=>self.Position.DistanceSquaredTo(t.Position)).ToArray();
        if(enemies.Length>0) Target(10,enemies[0].Position);
        var items=match.Pickups.OrderBy(p=>self.Position.DistanceSquaredTo(p.Position)).ToArray();
        if(items.Length>0)
        {
            Target(18,items[0].Position);
            board[25+(int)items[0].Kind]=1;
        }
        float earliest=.65f;
        int index=0;
        foreach(var shot in match.Shots)
        {
            var pos=Relative(shot.Position);
            var direction=Local(shot.Direction);
            int at=Summary+Opponents*10+6*index++;
            Pair(at,pos); Pair(at+2,direction);
            board[at+4]=shot.OwnerTank==self?1:0; board[at+5]=1;
            Vector2 gap=self.Position-shot.Position;
            float time=gap.Dot(shot.Direction)/rules.ShotSpeed;
            if(time<0 || time>=earliest || Mathf.Abs(gap.Cross(shot.Direction))>rules.TankRadius+rules.ShotRadius ||
                !match.ClearLine(shot.Position,self.Position)) continue;
            earliest=time;
            board[30]=1;
            Vector2 side=shot.Direction.Orthogonal();
            if(side.Dot(gap)<0) side=-side;
            Pair(31,Local(side)); board[33]=time/.65f;
        }
        if(self.Effect==Power.Laser)
        {
            var points=self.AimPath();
            for(int i=1;i<points.Count;i++)
                foreach(var enemy in enemies)
                    if(Geometry2D.GetClosestPointToSegment(enemy.Position,points[i-1],points[i]).DistanceTo(enemy.Position)<rules.TankRadius)
                        board[34]=1;
        }
        board[35]=match.ClearLine(self.Position,self.Position+self.Facing*32,rules.TankRadius)?1:0;
        board[36]=match.ClearLine(self.Position,self.Position-self.Facing*32,rules.TankRadius)?1:0;
        board[37]=self.Position.X/(rules.CellSize*11); board[38]=self.Position.Y/(rules.CellSize*9);
        board[39]=self.Rotation/Mathf.Tau-Mathf.Floor(self.Rotation/Mathf.Tau);
        for(int i=0;i<enemies.Length;i++)
        {
            var t=enemies[i]; int at=Summary+i*10;
            Pair(at,Relative(t.Position)); Pair(at+2,Local(t.Facing));
            board[at+4+(int)t.Effect]=1; board[at+9]=1;
        }
        for(int i=0;i<items.Length;i++)
        {
            int at=Summary+Opponents*10+Balls*6+i*7;
            Pair(at,Relative(items[i].Position));
            board[at+1+(int)items[i].Kind]=1; board[at+6]=1;
        }
        return board;
    }
}
