using Godot;

public partial class Arena : StaticBody2D
{
    public Maze Layout = null!;
    public MatchRules Rules = null!;
    public override void _Ready()
    {
        CollisionLayer = 1;
        CollisionMask = 0;
        foreach (var edge in Layout.Walls)
        {
            Vector2 a = (Vector2)edge.A * Rules.CellSize, b = (Vector2)edge.B * Rules.CellSize;
            AddChild(new CollisionShape2D { Position = (a+b)/2, Shape = new RectangleShape2D { Size = (b-a).Abs() + Vector2.One * Rules.Wall } });
        }
    }
    public override void _Draw()
    {
        var size = (Vector2)Layout.Size * Rules.CellSize;
        DrawRect(new Rect2(Vector2.Zero,size),new Color("dae1cd"));
        for (int i = 0; i < Layout.Count; i++)
        {
            var p = Layout.Center(i);
            DrawLine(p-new Vector2(4,0),p+new Vector2(4,0),new Color("afbdab"),1);
            DrawLine(p-new Vector2(0,4),p+new Vector2(0,4),new Color("afbdab"),1);
        }
        foreach (var edge in Layout.Walls)
        {
            Vector2 a = (Vector2)edge.A * Rules.CellSize, b = (Vector2)edge.B * Rules.CellSize;
            var wall = new Rect2(a-Vector2.One*Rules.Wall/2,(b-a).Abs()+Vector2.One*Rules.Wall);
            DrawRect(new Rect2(wall.Position+new Vector2(2,4),wall.Size),new Color("a6b6a2"));
            DrawRect(wall,new Color("384b47"));
        }
    }
}
