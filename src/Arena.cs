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
        float margin = Rules.Wall/2f;
        DrawRect(new Rect2(-Vector2.One*margin,size+Vector2.One*Rules.Wall),Skin.Paper);
        foreach (var edge in Layout.Walls)
        {
            Vector2 a = (Vector2)edge.A * Rules.CellSize, b = (Vector2)edge.B * Rules.CellSize;
            var wall = new Rect2(a-Vector2.One*Rules.Wall/2,(b-a).Abs()+Vector2.One*Rules.Wall);
            DrawRect(wall,Skin.Ink);
        }
    }
}
