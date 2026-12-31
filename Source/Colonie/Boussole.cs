using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement.Colonie;

public readonly record struct Itinerary(int Goal, int[] Steps, bool Crossing)
{
    public bool Reachable => Steps is { Length: > 0 };
    public int Length => Math.Max(0, Steps.Length - 1);
}

public sealed partial class Valley
{
    // Always stop on a walkable square. The last step for a door, a tree,
    // the hearth or a closed drawbridge is the square next to the object.
    public Itinerary TrailTo(int from, int target)
    {
        if ((uint)from >= Count || (uint)target >= Count)
            return new(target, [], false);
        bool crossing = !Open && target != Bridge && OnSide(from) != OnSide(target);
        if (crossing || target == Bridge && !Open)
            target = OnSide(from) ? Bridge + 4 : Bridge - 1;
        var costs = Field(target);
        if (costs[from] >= Inf)
            return new(target, [], crossing);
        List<int> trail = [from];
        while (costs[from] > 0)
        {
            int next = -1;
            foreach (int dir in Steps)
            {
                int t = from + dir;
                if (!Adj(from, t) || costs[t] >= costs[from] || Blocked(t))
                    continue;
                next = t;
                break;
            }
            if (next < 0)
                break;
            from = next;
            trail.Add(next);
        }
        return new(target, trail.ToArray(), crossing);
    }
}
