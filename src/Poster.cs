using Godot;

// A screen-printed maze and two oversized tank pieces for the title screen.
public partial class Poster : Control
{
    private static readonly Color Paper=new("dce4c9"), Grid=new("bcc9b0"), Ink=new("30443e");
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),Paper);
        for(int x=0;x<Size.X;x+=40) DrawLine(new(x,0),new(x,Size.Y),Grid,1);
        for(int y=0;y<Size.Y;y+=40) DrawLine(new(0,y),new(Size.X,y),Grid,1);
        Vector2[][] walls=[
            [new(0,80),new(160,80),new(160,0)], [new(280,0),new(280,80),new(440,80),new(440,0)],
            [new(520,0),new(520,160),new(640,160)], [new(80,160),new(80,280),new(0,280)],
            [new(200,160),new(320,160)], [new(400,160),new(400,240),new(480,240)],
            [new(0,400),new(160,400),new(160,320),new(240,320)],
            [new(320,320),new(320,440),new(440,440)], [new(520,320),new(640,320)],
            [new(80,480),new(80,560)], [new(200,560),new(200,480)], [new(520,560),new(520,440),new(640,440)]
        ];
        foreach(var wall in walls) DrawPolyline(wall,Ink,8,true);
        Vector2[] path=[new(183,202),new(310,68),new(470,317)];
        for(int k=1;k<path.Length;k++)
        {
            var v=path[k]-path[k-1];
            for(int l=6;l<v.Length()-7;l+=20) DrawCircle(path[k-1]+v.Normalized()*l,2.6f,new Color("6e855d"),true,-1,true);
        }
        Piece(new(164,230),-.82f,1.62f,Tank.Inks[0]);
        Piece(new(473,357),-2.12f,1.32f,Tank.Inks[1]);
        DrawSetTransform(Vector2.Zero);
        DrawCircle(new(344,119),7,Ink,true,-1,true);
        DrawCircle(new(344,119),3,new Color("fff5ac"),true,-1,true);
    }
    private void Piece(Vector2 p,float rot,float scale,Color color)
    {
        DrawSetTransform(p+new Vector2(4,7),rot,Vector2.One*scale);
        DrawRect(new Rect2(-37,-28,74,56),new Color("86977e"));
        DrawSetTransform(p,rot,Vector2.One*scale);
        foreach(int sign in new[]{-1,1})
        {
            int y=sign*22;
            DrawRect(new Rect2(-39,y-8,78,16),Ink);
            for(int i=-34;i<38;i+=10) DrawRect(new Rect2(i,y-5,5,10),color.Darkened(.24f));
        }
        DrawColoredPolygon([new(-33,-18),new(23,-20),new(36,-10),new(36,10),new(23,20),new(-33,18)],color);
        DrawCircle(Vector2.Zero,19,Ink,true,-1,true);
        DrawCircle(Vector2.Zero,13,color.Darkened(.24f),true,-1,true);
        DrawLine(new(6,0),new(57,0),Ink,16,true);
        DrawLine(new(8,0),new(57,0),color,8,true);
    }
}
