using Godot;
using System.Collections.Generic;
using System.Linq;

public readonly record struct PlayerCommand(float Throttle, float Turn, bool FirePressed);
public interface IPlayerController { PlayerCommand Read(float delta); }
public enum Source { Keyboard, Pad, Bot }
public sealed record Seat(int Color, Source Source, int Device, int Difficulty, string? ModelPath=null);
public sealed record MatchConfig(Seat[] Seats, int Size, int Loops, int Goal, int Time, int Seed, bool Items);
public sealed class HumanController(Seat seat, Bindings bindings) : IPlayerController
{
    public PlayerCommand Read(float delta)
    {
        if (seat.Source == Source.Keyboard)
            return new(bindings.Axis(seat.Device,0,1), bindings.Axis(seat.Device,3,2), bindings.TakeFire(seat));
        float turn = Input.GetJoyAxis(seat.Device,JoyAxis.LeftX);
        float drive = -Input.GetJoyAxis(seat.Device,JoyAxis.LeftY);
        float dpad(JoyButton plus,JoyButton minus) => (Input.IsJoyButtonPressed(seat.Device,plus)?1:0) - (Input.IsJoyButtonPressed(seat.Device,minus)?1:0);
        return new(Math.Abs(drive)>.2f?drive:dpad(JoyButton.DpadUp,JoyButton.DpadDown),
            Math.Abs(turn)>.2f?turn:dpad(JoyButton.DpadRight,JoyButton.DpadLeft), bindings.TakeFire(seat));
    }
}
public sealed class Bindings
{
    public Key[][] Keys = [[Key.W,Key.S,Key.A,Key.D,Key.Space],[Key.Up,Key.Down,Key.Left,Key.Right,Key.Enter],
        [Key.I,Key.K,Key.J,Key.L,Key.U],[Key.T,Key.G,Key.F,Key.H,Key.R]];
    private readonly HashSet<(Source,int)> shots = new();
    public static string Action(int set,int index) => $"drive_{set}_{index}";
    public void Apply()
    {
        for (int s=0;s<4;s++) for (int i=0;i<5;i++)
        {
            var action = Action(s,i);
            if (!InputMap.HasAction(action)) InputMap.AddAction(action);
            InputMap.ActionEraseEvents(action);
            InputMap.ActionAddEvent(action,new InputEventKey { PhysicalKeycode = Keys[s][i] });
        }
    }
    public void Buffer(InputEvent e)
    {
        if (e is InputEventKey {Pressed:true,Echo:false} k)
            for (int i=0;i<4;i++) { if(k.PhysicalKeycode == Keys[i][4]) shots.Add((Source.Keyboard,i)); }
        if (e is InputEventJoypadButton {Pressed:true,ButtonIndex:JoyButton.A} j) shots.Add((Source.Pad,j.Device));
    }
    public float Axis(int set,int plus,int minus) => Input.GetAxis(Action(set,minus),Action(set,plus));
    public bool TakeFire(Seat seat) => shots.Remove((seat.Source,seat.Device));
    public void Clear()
    {
        shots.Clear();
        for (int s=0;s<4;s++) for (int i=0;i<5;i++) Input.ActionRelease(Action(s,i));
    }
}
public sealed class BotController(MatchController match, Tank self, int difficulty, Random random) : IPlayerController
{
    private float wait, fireWait, aimError, stuck, reverse;
    private Vector2 goal, last;
    private bool attacking;
    public PlayerCommand Read(float dt)
    {
        wait -= dt; fireWait -= dt; reverse -= dt;
        if (wait <= 0)
        {
            var maze = match.Field.Layout;
            var other = match.Tanks.Where(t=>t!=self && t.Visible).MinBy(t=>t.Position.DistanceSquaredTo(self.Position));
            if (other == null) return default;
            float interval = match.Rules.ThinkInterval[difficulty];
            stuck = self.Position.DistanceTo(last)<2 ? stuck+interval : 0;
            last = self.Position;
            if (stuck>.9f) { reverse=.4f; stuck=0; }
            wait=interval;
            attacking = self.Position.DistanceTo(other.Position)<440 && match.ClearLine(self.Position,other.Position);
            if (attacking) goal = other.Position;
            else
            {
                int from=maze.At(self.Position);
                var path=maze.Routes.GetIdPath(from,maze.At(other.Position));
                var center=maze.Center(from);
                goal=path.Length>1?maze.Center((int)path[1]):other.Position;
                // Return to the corridor centre before cutting a blind corner.
                if (!match.ClearLine(self.Position,goal,match.Rules.TankRadius-1)) goal=center;
            }
            foreach (var shot in match.Shots)
            {
                var to=self.Position-shot.Position;
                if(to.Length()>88 || to.Dot(shot.Direction)<0 || Mathf.Abs(to.Cross(shot.Direction))>28) continue;
                var side=shot.Direction.Orthogonal();
                if(to.Dot(side)<0) side=-side;
                var escape=self.Position+side*48;
                if(match.ClearLine(self.Position,escape,match.Rules.TankRadius)) { goal=escape; attacking=false; break; }
            }
            aimError=(float)(random.NextDouble()-.5)*(.22f-.08f*difficulty);
        }
        float angle=Mathf.AngleDifference(self.Rotation,self.Position.AngleToPoint(goal)+(attacking?aimError:0));
        bool fire=attacking && Mathf.Abs(angle)<.15f && fireWait<=0;
        if(fire) fireWait= .95f-.22f*difficulty+(float)random.NextDouble()*.25f;
        float drive=attacking && self.Position.DistanceTo(goal)<155 ? 0 : Mathf.Clamp(1-Mathf.Abs(angle),0,1);
        return new(reverse>0?-1:drive,Mathf.Clamp(angle*2.8f,-1,1),fire);
    }
}
