using static TheLastSettlement.Colonie.Valley;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;
namespace TheLastSettlement.Rendu;

public sealed partial class Paysage
{
    // À 60 Hz l'image intermédiaire utilise les deux pas déjà simulés. On ne prédit
    // ni déplacement ni collision et on ne relie jamais deux salles par interpolation.
    readonly Dictionary<int, (int x, int y)> prior = [];
    readonly Dictionary<Toile, Toile> litSprites = [];
    bool intermediate;
    public void ResetMotion() => prior.Clear();
    public void Capture(Valley v)
    {
        prior.Clear();
        prior[v.H.Id] = (v.H.X, v.H.Y);
        foreach (var a in v.S.People)
            prior[a.Id] = (a.X, a.Y);
        foreach (var f in v.S.Foes)
            prior[f.Id] = (f.X, f.Y);
    }
    (int x, int y) Position(Body a)
    {
        if (!intermediate || !prior.TryGetValue(a.Id, out var prev) || Sq(prev.x - a.X, prev.y - a.Y) > 64)
            return (a.X, a.Y);
        return ((a.X + prev.x + 1) / 2, (a.Y + prev.y + 1) / 2);
    }
    Toile NightActor(Toile sprite)
    {
        if (litSprites.TryGetValue(sprite, out var lit))
            return lit;
        lit = sprite.Map(c => Rgb(R(c) * 5 / 4 + 14, G(c) * 5 / 4 + 14, B(c) * 9 / 8));
        return litSprites[sprite] = lit;
    }
    readonly List<(int depth, int idx, object obj)> sorted = [];
    readonly List<(int x, int y, int r)> lights = [];
    public static readonly uint Mint = C(0x8af4cd), Hurt = C(0xff6347);
    public void Draw(Valley v, int w, int h, int frame, bool build = false)
    {
        var hero = v.H;
        var s = v.S;
        bool indoors = hero.Room != Place.Valley;
        intermediate = (frame & 1) == 0 && !build && s.Result == Result.Running;
        var player = Position(hero);
        Camera(w, h, indoors ? Px(Id(32, 32)) : player.x, indoors ? Py(Id(32, 32)) + 23 : player.y, frame, build);
        lights.Clear();
        sorted.Clear();
        if (indoors)
        {
            Interior(v);
            if (hero.Room == Place.Source)
                foreach (var a in s.People.Where(p => p.Away))
                    sorted.Add((a.Y - Oy, sorted.Count, a));
        }
        else
        {
            Land();
            if (v.Sites[Bridge] == null)
            {
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 38 * 16 - Ox + k * 64, y = 34 * 16 - Oy + 2 + i * 7;
                        int width = 6 + Hash(i, k) % 11;
                        Motifs.Log(P, x - (k == 0 ? 4 : width), y, width + 4, 6);
                        P.Dot(x + (k == 0 ? 1 : -1), y + 2, Cream);
                    }
                Motifs.Log(P, 38 * 16 - Ox - 6, 34 * 16 - Oy - 9, 5, 12);
            }
            foreach (var a in s.Nodes)
            {
                int x = Px(a.Tile) - Ox, y = Py(a.Tile) - Oy;
                if (!Visible(x, y))
                    continue;
                if (a.Left == 0)
                {
                    if (a.Item == Item.Wood)
                        P.Feet(A["souche"], x, y + 6);
                    else
                        P.Disc(x, y, 5, 2, Shadow, 80);
                }
                else
                    sorted.Add((y, sorted.Count, a));
            }
            foreach (var (where, what) in v.Points)
                Landmark(v, where, what);
            foreach (var b in s.Sites)
            {
                var (x, y) = Anchor(v, b);
                if (!Visible(x, y))
                    continue;
                if (b.Kind == Kind.Bridge)
                    Building(v, b);
                else
                    sorted.Add((y - 5, sorted.Count, b));
                if (!b.Live)
                    continue;
                if (b.Kind == Kind.Fire)
                    lights.Add((x, y - 15, 68));
                if (b.Kind is Kind.House or Kind.Hall or Kind.Store)
                    lights.Add((x, y - 13, 36));
            }
            foreach (var bag in s.Bags)
                Bundle(Px(bag.Tile) - Ox, Py(bag.Tile) - Oy + 2, bag.Item);
            foreach (var a in s.People)
            {
                if (a.Away)
                    continue;
                int x = a.X - Ox, y = a.Y - Oy;
                if (!Visible(x, y))
                    continue;
                sorted.Add((v.Posted(a) ? Anchor(v, v.Sites[a.Target]).y - 3 : y, sorted.Count, a));
            }
        }
        sorted.Add((hero.Y - Oy, sorted.Count, hero));
        foreach (var f in s.Foes)
            if (f.Detour == 0 && f.Room == hero.Room && Visible(f.X - Ox, f.Y - Oy))
                sorted.Add((f.Flying ? P.H + 60 : f.Y - Oy, sorted.Count, f));
        sorted.Sort(static (a, b) => a.depth != b.depth ? a.depth.CompareTo(b.depth) : a.idx.CompareTo(b.idx));
        foreach (var (_, _, obj) in sorted)
        {
            switch (obj)
            {
                case Resource n:
                    int x = Px(n.Tile) - Ox, y = Py(n.Tile) - Oy;
                    var t = A[n.Item == Item.Wood ? "pin" + (Hash(X(n.Tile), Y(n.Tile)) % 4) : n.Item == Item.Food ? "baies" : "roc"];
                    P.Disc(x + 2, y, n.Item == Item.Wood ? 18 : 9, 6, Shadow, 75);
                    bool obscure = Math.Abs(hero.X - Px(n.Tile)) < 22 && hero.Y < Py(n.Tile) && hero.Y > Py(n.Tile) - t.H;
                    P.Feet(t, x, y + 6, obscure ? 90 : 256);
                    break;
                case Site b:
                    Building(v, b);
                    break;
                case Body a:
                    DrawBody(v, a);
                    break;
            }
        }
        if (!indoors)
        {
            foreach (var ar in s.Shots)
            {
                int x = ar.X - Ox, y = ar.Y - Oy - 10;
                P.Line(x, y, x + Math.Sign(ar.X - ar.EndX) * 5, y + Math.Sign(ar.Y - ar.EndY) * 5, ar.Ally ? Cream : Hurt);
                P.Box(x - 1, y - 1, 3, 3, ar.Ally ? Mint : Gold);
            }
        }
        Shade(v);
        // La lumière colore la scène, jamais les signaux de combat.
        foreach (var f in s.Foes)
            if (f.Detour == 0 && f.Room == hero.Room)
            {
                var pos = Position(f);
                int x = pos.x - Ox, y = pos.y - Oy;
                if (!Visible(x, y))
                    continue;
                if (f.Flying)
                    y -= 10 + (int)(Math.Sin(Frame * .15) * 3);
                var sprite = A[f.Role.ToString() + (Frame / 13 % 3)];
                int barY = y - sprite.H - 3;
                Bar(x, barY, f.Role == Role.Chief ? 34 : 15, f.Hp, f.MaxHp, f.Stun > 0 ? Mint : f.Role == Role.Chief ? Gold : Hurt);
                if (f.Warning > 0)
                {
                    P.Line(x, y, f.ToX - Ox, f.ToY - Oy, Hurt);
                    P.Line(x + 1, y, f.ToX - Ox + 1, f.ToY - Oy, Gold);
                    P.Edge(f.ToX - Ox - 8, f.ToY - Oy - 8, 17, 17, Hurt);
                    P.Box(x - 1, barY - 11, 3, 6, Hurt);
                    P.Box(x - 1, barY - 4, 3, 2, Gold);
                }
            }
        if (!indoors)
            Pointers(v);
    }
    bool Visible(int x, int y) => x >= -58 && y >= -24 && x < P.W + 58 && y < P.H + 88;
    void Landmark(Valley v, int t, Special key)
    {
        int x = Px(t) - Ox, y = Py(t) - Oy;
        if (!Visible(x, y))
            return;
        switch (key)
        {
            case Special.Cave:
                for (int i = -4; i <= 4; i++)
                    for (int j = 0; j < 2; j++)
                        P.Feet(A["roc"], x + i * 14, y - 14 - j * 9 + Math.Abs(i) * 3);
                P.Feet(A["caverne"], x, y + 8);
                for (int i = -1; i <= 1; i += 2)
                {
                    Motifs.Log(P, x + i * 14 - 2, y - 10, 4, 14);
                    Flame(x + i * 14, y - 8, Frame + i * 8, 1);
                    lights.Add((x + i * 14, y - 9, 21));
                }
                break;
            case Special.Hatch:
                P.Disc(x, y, 10, 7, Ink);
                for (int i = -7; i <= 5; i += 3)
                    P.Box(x + i, y - 6, 2, 13, v.S.Passage ? Motifs.Umber : Motifs.Honey);
                if (v.S.Day == 30 && !v.S.Sealed)
                {
                    Flame(x, y - 2, Frame, 1);
                    lights.Add((x, y, 28));
                }
                if (!v.S.Passage)
                    P.Box(x - 6, y - 3, 13, 2, C(0x949686));
                break;
            case Special.Shack:
                P.Draw(A["maison"].Resize(46, 41), x - 23, y - 36);
                P.Feet(A["pin1"], x + 23, y + 1);
                if (!v.S.AxeFound)
                    P.Feet(A["coffre"].Resize(16, 14), x, y + 4);
                break;
            case Special.Family:
                P.Draw(A["maison"].Resize(55, 43), x - 27, y - 43);
                if (!v.S.Family)
                {
                    P.Feet(A.Person(4, 0, 0), x - 7, y + 3);
                    P.Feet(A.Person(1, 0, 1), x + 8, y + 3);
                }
                break;
            case Special.Market:
                P.Draw(A[Motifs.Key(Kind.Store)], x - 56, y - 74);
                P.Feet(A.Person(5, 0, 0), x, y);
                Motifs.Crate(P, x - 13, y + 2);
                P.Feet(A["Rubis0"], x, y - 25);
                break;
            case Special.Cache:
                P.Feet(A["roc"], x, y + 5);
                P.Feet(A[v.S.Cache ? "ouvert" : "coffre"].Resize(14, 13), x, y - 7);
                if (!v.S.Cache)
                {
                    P.Line(x - 5, y - 12, x + 4, y - 6, C(0xe9c49a));
                    P.Box(x + 3, y - 21, 1, 7, Cream);
                    P.Box(x + 1, y - 19, 5, 1, Gold);
                    lights.Add((x, y - 13, 19));
                }
                break;
            case Special.Cart:
                Motifs.Log(P, x - 15, y - 15, 30, 13);
                for (int i = -1; i <= 1; i += 2)
                {
                    P.Disc(x + i * 10, y, 6, 6, Ink);
                    P.Disc(x + i * 10, y, 4, 4, Motifs.Honey);
                    P.Disc(x + i * 10, y, 2, 2, Ink);
                }
                if (!v.S.Seeds)
                {
                    P.Feet(A.Person(5, 3, 1), x, y);
                    Bundle(x - 9, y - 14, Item.Food);
                }
                break;
        }
    }
    void DrawBody(Valley v, Body a)
    {
        var pos = Position(a);
        int x = pos.x - Ox, y = pos.y - Oy;
        bool hero = a == v.H;
        if (a is Foe f)
        {
            P.Disc(x, y, 9, 4, Shadow, 110);
            var sprite = A[f.Role.ToString() + (Frame / 13 % 3)];
            if (v.Phase == Phase.Night && f.Room == Place.Valley)
                sprite = NightActor(sprite);
            if (f.Flying)
                y -= 10 + (int)(Math.Sin(Frame * .15) * 3);
            if (f.Flash % 4 != 2)
                P.Feet(sprite, x, y + 4, 256, f.Dir == 1);
            if (f.Role == Role.Chief)
            {
                for (int i = -4; i <= 4; i += 4)
                    P.Box(x + i, y - sprite.H, 2, 5, Gold);
                P.Box(x - 5, y - sprite.H + 4, 12, 2, Gold);
            }
            return;
        }
        var worker = a as Worker;
        var carrier = (Carrier)a;
        bool archer = worker != null && v.Posted(worker);
        if (archer)
        {
            var t = Anchor(v, v.Sites[worker.Target]);
            x = t.x;
            y = t.y - 37;
        }
        if (a.Hp == 0)
        {
            P.Disc(x, y, 10, 4, Ink);
            P.Box(x - 2, y - 16, 4, 11, Cream);
            P.Box(x - 5, y - 13, 10, 4, Cream);
            return;
        }
        P.Disc(x, y + 1, 8, 4, Shadow, 85);
        if (a.Flash > 0 && a.Flash % 6 < 2)
            return;
        int pose = a.Walk == 0 ? 0 : (a.Walk / 5) % 2;
        var pic = A.Person(worker?.Look ?? 0, a.Dir, pose);
        P.Feet(pic, x, y + 4 - pose);
        if (hero)
        {
            P.Box(x - 5, y - 7, 10, 3, C(0x8b1f34));
            P.Box(x - 4, y - 7, 8, 1, C(0xff5239));
            int dir = a.Dir == 3 ? -1 : 1;
            P.Line(x + 4 * dir, y - 7, x + 10 * dir, y - 5 + pose, C(0xd52f29));
            P.Line(x + 4 * dir, y - 6, x + 9 * dir, y - 4 + pose, C(0xff723d));
            if (v.H.Shield)
            {
                int sx = x + dir * 6;
                P.Disc(sx, y - 5, 6, 7, Ink);
                P.Disc(sx, y - 6, 5, 6, Gold);
                P.Disc(sx, y - 6, 4, 5, C(0x217da0));
                P.Disc(sx, y - 7, 2, 2, Cream);
            }
            if (v.H.Work != Work.None)
            {
                Bar(x, y - 26, 23, v.WorkNow, v.WorkTotal, Gold);
                int u = x + 6, dy = Frame % 34 < 15 ? 14 : 3;
                P.Line(u, y - 5, u + 6, y - dy, Motifs.Honey);
                P.Box(u + 3, y - dy - 2, 7, 4, C(0xc2c9c2));
            }
        }
        else if (worker.Job == Job.Guard)
        {
            P.Line(x + 8, y - 13, x + 8, y - 2, Motifs.Pine);
            P.Line(x + 8, y - 13, x + 11, y - 7, Motifs.Honey);
            P.Line(x + 11, y - 7, x + 8, y - 2, Motifs.Honey);
        }
        else if (worker.Task == Errand.Waiting)
        {
            P.Disc(x, y - 24, 3, 3, Gold);
            P.Box(x, y - 26, 1, 4, Ink);
        }
        else if (worker.Swing > 0)
        {
            P.Line(x + 5, y - 4, x + 10, y - 12, Motifs.Honey);
            P.Box(x + 8, y - 14, 6, 4, Cream);
        }
        if (carrier.Cargo != Item.None)
            Bundle(x + 4, y - 1, carrier.Cargo);
        if (!hero && a.Hp < 60)
            Bar(x, y - 23, 14, a.Hp, 60, Mint);
        if (hero && v.H.Swing > 0)
        {
            double angle = (a.Dir + 1) * Math.PI / 2 + (5 - v.H.Swing) * .25;
            for (int i = 0; i < 13; i++)
            {
                double r = angle - i * .07;
                int dx = (int)(Math.Cos(r) * 23), dy = (int)(Math.Sin(r) * 19);
                P.Box(x + dx - 1, y + dy - 8, 3, 2, Cream, 245 - i * 17);
                if (i == 0)
                {
                    P.Line(x, y - 6, x + dx, y + dy - 7, Cream);
                    P.Line(x + 1, y - 6, x + dx + 1, y + dy - 7, C(0x9fd6df));
                    P.Disc(x + dx / 3, y + dy / 3 - 7, 2, 2, Gold);
                }
            }
        }
    }
    void Interior(Valley v)
    {
        P.Box(0, 0, P.W, P.H, C(0x101222));
        bool hall = v.H.Room == Place.Hall;
        for (int j = 26; j <= 37; j++)
            for (int i = 24; i <= 40; i++)
            {
                int x = i * 16 - Ox, y = j * 16 - Oy, n = Hash(i, j);
                if (!Valley.Inside(v.H.Room, Id(i, j)))
                {
                    if (hall)
                        Motifs.Log(P, x, y, 16, 16);
                    else
                        P.Feet(A["roc"], x + 8, y + 16);
                    continue;
                }
                P.Draw(A["chemin"], x, y);
                P.Box(x, y, 16, 16, hall ? C(0x753841) : C(0x232539), hall ? 112 : 184);
                if (hall)
                    for (int k = 0; k < 4; k++)
                        P.Box(x, y + k * 4, 16, 1, Ink, 82);
                else if (n < 55)
                    P.Disc(x + 6, y + 6, 3, 1, Ink, 99);
            }
        int cx = Px(Exit) - Ox;
        for (int i = -1; i <= 1; i += 2)
        {
            Flame(cx + i * 94, Py(Chest) - Oy, Frame, 1);
            lights.Add((cx + i * 94, Py(Chest) - Oy - 8, 42));
        }
        P.Box(cx - 11, Py(Exit) - Oy + 1, 22, 8, Gold);
        for (int i = -2; i <= 2; i++)
            P.Line(cx - 4, Py(Exit) - Oy - 6 + i, cx, Py(Exit) - Oy - 2 + i, Gold);
        if (v.H.Room == Place.Source)
        {
            Source(v);
            return;
        }
        if (hall)
        {
            Motifs.Log(P, cx - 35, Py(Id(0, 32)) - Oy - 6, 66, 15);
            Bundle(cx, Py(Id(0, 32)) - Oy, Item.Food);
            for (int i = 0; i < 3; i++)
            {
                int xx = Px(Bed) - Ox - 14 + i * 16, yy = Py(Bed) - Oy - 16;
                Motifs.Log(P, xx, yy, 14, 22);
                P.Box(xx + 2, yy + 3, 10, 5, Cream);
                P.Box(xx + 2, yy + 10, 10, 10, C(0x982643));
            }
            Hearth(cx + 61, Py(Chest) - Oy);
            lights.Add((cx + 61, Py(Chest) - Oy, 46));
        }
        else if (v.H.Room == Place.Mine)
        {
            P.Feet(A["caverne"], cx, Py(Door) - Oy + 7);
            for (int j = 0; j < 7; j++)
                Motifs.Log(P, cx - 10, Py(Door) - Oy + 4 * j, 20, 4);
        }
        else
        {
            P.Feet(A[v.S.Tools ? "ouvert" : "coffre"].Resize(22, 19), cx, Py(Chest) - Oy + 6);
            int u = Px(Lever) - Ox, r = Py(Lever) - Oy;
            Motifs.Log(P, u - 7, r, 15, 6);
            P.Line(u, r, u + (v.S.Passage ? 5 : -5), r - 13, Cream);
            P.Disc(u + (v.S.Passage ? 5 : -5), r - 13, 3, 3, Hurt);
            lights.Add((u, r, 29));
        }
    }
    void Shade(Valley v)
    {
        bool interior = v.H.Room != Place.Valley;
        float t = v.S.Clock / (float)Hz;
        float night = interior ? .44f : Math.Clamp((t - v.Rules.DaySeconds + 8) / (v.Rules.DuskSeconds + 8), 0, 1);
        float dawn = interior ? 0 : Math.Clamp(1 - t / 40f, 0, 1);
        float dusk = 1 - Math.Abs(2 * night - 1);
        if (interior)
            dusk = 0;
        int nr = (int)(112 * night), ng = (int)(135 * night), nb = (int)(73 * night);
        int wr = (int)(dawn * 16 + dusk * 44), wg = (int)(dawn * 7 - dusk * 9);
        if (night > 0 || dawn > 0)
        {
            for (int i = 0; i < P.Data.Length; i++)
            {
                var c = P.Data[i];
                P.Data[i] = Rgb((R(c) * (256 - nr) >> 8) + wr + 2, (G(c) * (256 - ng) >> 8) + wg, (B(c) * (256 - nb) >> 8) + (int)(night * 29));
            }
        }
        if (night > .1f || dawn > .15f)
        {
            lights.Add((v.H.X - Ox, v.H.Y - Oy - 7, 30));
            foreach (var (x, y, r) in lights)
            {
                if (!Visible(x, y))
                    continue;
                int radius = r + (int)(Math.Sin(Frame * .16 + x) * 2);
                for (int j = Math.Max(0, y - radius); j <= Math.Min(P.H - 1, y + radius); j++)
                    for (int i = Math.Max(0, x - radius); i <= Math.Min(P.W - 1, x + radius); i++)
                    {
                        int d = Sq(x - i, y - j);
                        if (d >= radius * radius)
                            continue;
                        float k = 1f - d / (float)(radius * radius);
                        int a = (int)(k * k * (night * 75 + 18));
                        int index = j * P.W + i;
                        P.Data[index] = Tone(P.Data[index], a, a * 2 / 3, a / 8);
                    }
            }
        }
    }
    void Pointers(Valley v)
    {
        if (v.Phase != Phase.Night)
            return;
        foreach (var f in v.S.Foes.Where(f => f.Room == Place.Valley))
        {
            int x = f.X - Ox, y = f.Y - Oy;
            if (x >= 4 && x < P.W - 4 && y > 8 && y < P.H - 4)
                continue;
            int u = Math.Clamp(x, 9, P.W - 9), r = Math.Clamp(y, 25, P.H - 21);
            int a = Math.Sign(x - u), b = Math.Sign(y - r);
            P.Disc(u, r, 5, 5, Ink);
            P.Disc(u, r, 4, 4, Hurt);
            P.Line(u, r, u + a * 4, r + b * 4, Cream);
        }
    }
}
