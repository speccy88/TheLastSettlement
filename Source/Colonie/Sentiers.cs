using static TheLastSettlement.Colonie.Plan;
namespace TheLastSettlement.Colonie;

public sealed partial class Valley
{
    static readonly int[] Steps = [-64, -1, 1, 64];
    const int Inf = 1 << 24;
    readonly Dictionary<(int, bool, bool), int[]> maps = [];
    public bool Blocked(int t, bool enemy = false)
    {
        if (t < 0 || t >= Count || Water(t) && !(Deck(t) && Open))
            return true;
        if (Nodes[t]?.Left > 0)
            return true;
        if (Points.TryGetValue(t, out var p) && p is not Special.Hatch)
            return true;
        var b = Sites[t];
        if (b == null || b.Ruin || b.Kind == Kind.Bridge)
            return false;
        if (b.Kind == Kind.Gate && b.Done && !enemy && !b.Locked)
            return false;
        return true;
    }
    public static bool Adj(int a, int b) => b >= 0 && b < Count && Math.Abs(X(a) - X(b)) + Math.Abs(Y(a) - Y(b)) == 1;
    public static bool OnSide(int t) => X(t) >= Bank(Y(t)) + 4;
    public static int Dist(Body a, int t) => Sq(a.X - Px(t), a.Y - Py(t));
    public static int Dist(Body a, Body b) => Sq(a.X - b.X, a.Y - b.Y);
    public static int Facing(int x, int y) => Math.Abs(x) > Math.Abs(y) ? x > 0 ? 3 : 1 : y < 0 ? 2 : 0;
    // Propagation depuis le but. Les ennemis comparent le coût du détour au temps d'ouverture d'une brèche.
    int[] Field(int target, bool siege = false, bool breaker = false)
    {
        var key = (target, siege, breaker);
        if (maps.TryGetValue(key, out var old))
            return old;
        if (maps.Count > 96)
            maps.Clear();
        var d = new int[Count];
        Array.Fill(d, Inf);
        var q = new PriorityQueue<int, int>();
        void Push(int i, int v)
        {
            if (v >= d[i])
                return;
            d[i] = v;
            q.Enqueue(i, v);
        }
        if (target < 0 || target >= Count)
            return d;
        if (Sites[target] is Site b && b.Kind != Kind.Gate)
        {
            foreach (int t in Foot(b.Kind, b.Tile))
                Push(t, 0);
        }
        else
            Push(target, 0);
        while (q.TryDequeue(out int p, out int cost))
        {
            if (cost != d[p])
                continue;
            foreach (int dir in Steps)
            {
                int t = p + dir;
                if (!Adj(p, t) || d[t] <= cost + 1)
                    continue;
                int k = 1;
                if (Blocked(t, siege))
                {
                    if (!siege || Sites[t] is not { Ruin: false } site || site.Kind == Kind.Bridge)
                        continue;
                    k += 2 + site.Hp / (breaker ? 25 : 8);
                }
                Push(t, cost + k);
            }
        }
        return maps[key] = d;
    }
    public int Distance(int start, int dest) => start >= 0 ? Field(dest)[start] : Inf;
    public bool Reach(Body a, int dest) => Distance(a.Tile, dest) < Inf;
    public int StepToward(Body a, int dest, bool siege = false, bool breaker = false)
    {
        int t = a.Tile;
        if (t < 0 || dest < 0 || t == dest)
            return -1;
        var costs = Field(dest, siege, breaker);
        int v = costs[t], best = -1;
        if (v >= Inf)
            return -1;
        foreach (int dir in Steps)
        {
            int k = t + dir;
            if (!Adj(t, k) || costs[k] >= v)
                continue;
            best = k;
            v = costs[k];
        }
        return best;
    }
    public static void Advance(Body a, int x, int y, int speed, bool axial = false)
    {
        int dx = x - a.X, dy = y - a.Y;
        if (dx == 0 && dy == 0)
        {
            a.Walk = 0;
            return;
        }
        a.Dir = Facing(dx, dy);
        a.Pace += speed;
        int n = a.Pace / Hz;
        a.Pace %= Hz;
        if (axial && dx != 0 && dy != 0)
        {
            if (Math.Abs(dx) > Math.Abs(dy))
                dx = 0;
            else
                dy = 0;
        }
        a.X += Math.Clamp(dx, -n, n);
        a.Y += Math.Clamp(dy, -n, n);
        a.Walk++;
    }
    public bool Travel(Body a, int dest, int speed, bool siege = false, bool breaker = false)
    {
        if (a.Goal != dest)
        {
            a.Next = -1;
            a.Goal = dest;
        }
        if (a.Next < 0)
        {
            if (a.Tile == dest)
            {
                a.Walk = 0;
                return true;
            }
            int p = StepToward(a, dest, siege, breaker);
            if (p < 0)
            {
                a.Walk = 0;
                return false;
            }
            if (Blocked(p, siege))
            {
                a.Walk = 0;
                a.Dir = Facing(Px(p) - a.X, Py(p) - a.Y);
                return p == dest || Sites[dest] != null && Sites[dest] == Sites[p];
            }
            a.Next = p;
        }
        int x = Px(a.Next), y = Py(a.Next);
        Advance(a, x, y, speed, true);
        if (a.X == x && a.Y == y)
            a.Next = -1;
        return false;
    }
    public bool Clear(int x, int y, int x2, int y2, int ignore = -1)
    {
        int steps = Math.Max(Math.Abs(x - x2), Math.Abs(y - y2)) / 3 + 1;
        int start = At(x, y), end = At(x2, y2);
        for (int i = 1; i < steps; i++)
        {
            int t = At(x + (x2 - x) * i / steps, y + (y2 - y) * i / steps);
            if (t == start || t == end || t == ignore || t < 0 || ignore >= 0 && Sites[ignore] != null && Sites[t] == Sites[ignore])
                continue;
            if (Opaque(t))
                return false;
        }
        return true;
    }
    public bool Opaque(int t) => t >= 0 && (Nodes[t]?.Left > 0 && Nodes[t].Item == Item.Wood ||
        Sites[t] is { Ruin: false, Kind: not (Kind.Bridge or Kind.Fire or Kind.Farm) } b && (b.Kind != Kind.Gate || b.Locked));
}
