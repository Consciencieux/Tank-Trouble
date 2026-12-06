using Godot;
using System.Collections.Generic;
using System.Linq;

public readonly record struct Edge(Vector2I A, Vector2I B);

public sealed class Maze
{
    public Vector2I Size { get; }
    public List<Edge> Walls { get; } = new();
    public List<int>[] Neighbors { get; }
    public AStar2D Routes { get; } = new();
    public int Count => Size.X * Size.Y;
    private readonly float cell;
    private static readonly Vector2I[] Directions = [Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up];

    public Maze(Vector2I size, int loops, int seed, float cellSize)
    {
        Size = size;
        cell = cellSize;
        var random = new Random(seed);
        Neighbors = Enumerable.Range(0, Count).Select(_ => new List<int>()).ToArray();
        var visited = new HashSet<int> { 0 };
        var stack = new Stack<int>();
        stack.Push(0);
        while (stack.TryPeek(out int current))
        {
            var options = Adjacent(current).Where(i => !visited.Contains(i)).ToArray();
            if (options.Length == 0) { stack.Pop(); continue; }
            int next = options[random.Next(options.Length)];
            Open(current, next);
            visited.Add(next);
            stack.Push(next);
        }
        var closed = new List<(int A,int B)>();
        for (int i = 0; i < Count; i++)
            foreach (int j in Adjacent(i))
                if (j > i && !Neighbors[i].Contains(j)) closed.Add((i,j));
        random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(closed));
        foreach (var (a,b) in closed.Take((int)Math.Round(closed.Count * loops / 100.0))) Open(a,b);
        for (int i = 0; i < Count; i++)
        {
            var p = Grid(i);
            var east = p + Vector2I.Right;
            var south = p + Vector2I.Down;
            if (p.Y == 0) Walls.Add(new(p,east));
            if (p.X == 0) Walls.Add(new(p,south));
            if (east.X == Size.X || !Neighbors[i].Contains(i + 1)) Walls.Add(new(east,east + Vector2I.Down));
            if (south.Y == Size.Y || !Neighbors[i].Contains(i + Size.X)) Walls.Add(new(south,south + Vector2I.Right));
            Routes.AddPoint(i, Center(i));
        }
        for (int i = 0; i < Count; i++)
            foreach (int j in Neighbors[i]) if (j > i) Routes.ConnectPoints(i,j);
    }

    private void Open(int a,int b) { Neighbors[a].Add(b); Neighbors[b].Add(a); }
    private Vector2I Grid(int i) => new(i % Size.X, i / Size.X);
    private IEnumerable<int> Adjacent(int i)
    {
        foreach (var direction in Directions)
        {
            var p = Grid(i) + direction;
            if (p.X >= 0 && p.Y >= 0 && p.X < Size.X && p.Y < Size.Y) yield return p.Y * Size.X + p.X;
        }
    }
    public Vector2 Center(int i) => ((Vector2)Grid(i) + Vector2.One * .5f) * cell;
    public int At(Vector2 point) => Mathf.Clamp((int)(point.X / cell),0,Size.X-1) + Size.X * Mathf.Clamp((int)(point.Y / cell),0,Size.Y-1);
    public int[] Spawns(int count, Random random)
    {
        var selected = new List<int> { random.Next(Count) };
        var distances = Enumerable.Repeat(int.MaxValue,Count).ToArray();
        while (selected.Count < count)
        {
            int start = selected[^1];
            var queue = new Queue<int>();
            distances[start] = 0;
            queue.Enqueue(start);
            while (queue.TryDequeue(out int id))
                foreach (int n in Neighbors[id])
                    if (distances[n] > distances[id]+1) { distances[n] = distances[id]+1; queue.Enqueue(n); }
            int max = distances.Max();
            var far = Enumerable.Range(0,Count).Where(i => distances[i] == max).ToArray();
            selected.Add(far[random.Next(far.Length)]);
        }
        return selected.ToArray();
    }
}
