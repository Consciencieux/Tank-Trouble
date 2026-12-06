using Godot;
public partial class PowerUp : Node2D
{
    public Power Kind;
    public float Life;
    public override void _Draw()
    {
        var dark=new Color("283b39");
        DrawColoredPolygon([new(0,-17),new(17,0),new(0,17),new(-17,0)],dark);
        var color=new Color("f5f0b0");
        if(Kind==Power.Shield) DrawPolyline([new(-6,-6),new(6,-6),new(6,2),new(0,8),new(-6,2),new(-6,-6)],color,2,true);
        else if(Kind==Power.Boost) DrawPolyline([new(1,-9),new(-5,1),new(3,1),new(-1,9)],color,3,true);
        else foreach(float angle in new[]{-.5f,0,.5f}) DrawLine(new(0,6),new Vector2(0,-10).Rotated(angle),color,2,true);
    }
}
