using System.Collections.Generic;
using System.Linq;

public enum Phase { Countdown, Playing, Resolving, Finished }
public sealed class RoundState(int count)
{
    public int[] Scores { get; } = new int[count];
    public HashSet<int> Alive { get; private set; } = new();
    public Phase Phase { get; set; }
    public int Winner { get; private set; }
    public int Number { get; private set; }
    public void Begin()
    {
        Number++;
        Alive = Enumerable.Range(0,Scores.Length).ToHashSet();
        Phase = Phase.Countdown;
        Winner = -1;
    }
    public bool Resolve(IEnumerable<int> hits, bool timeout)
    {
        if (Phase != Phase.Playing) return false;
        Alive.ExceptWith(hits);
        if (Alive.Count > 1 && !timeout) return false;
        Winner = Alive.Count == 1 ? Alive.Single() : -1;
        if (Winner >= 0) Scores[Winner]++;
        Phase = Phase.Resolving;
        return true;
    }
}
