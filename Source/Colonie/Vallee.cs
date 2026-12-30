using static TheLastSettlement.Colonie.Plan;
namespace TheLastSettlement.Colonie;

public sealed partial class Valley
{
    public readonly Rules Rules;
    public readonly State S;
    public Hero H => S.Hero;
    public Site Hearth => Sites[Fire];
    public Phase Phase => S.Clock < Rules.DaySeconds * Hz ? Phase.Day : S.Clock < NightStart ? Phase.Dusk : Phase.Night;
    public int NightStart => (Rules.DaySeconds + Rules.DuskSeconds) * Hz;
    public int NightTick => S.Clock - NightStart;
    public int Residents => S.People.Count(p => p.Hired);
    public int Beds => S.Sites.Sum(b => !b.Live ? 0 : b.Kind == Kind.Hall ? Rules.InitialBeds : b.Kind == Kind.House ? 2 : 0);
    public int MaxLife => Rules.HeroLife + (S.Cache ? 30 : 0);
    public bool Open => Sites[Bridge]?.Live == true && !S.Raised && S.Lift == 0;
    public int StoreAt => Sites[Depot]?.Live == true ? Depot : Fire;
    public readonly Site[] Sites = new Site[Count];
    public readonly Resource[] Nodes = new Resource[Count];
    public readonly Dictionary<int, Special> Points = new()
    {
        [Id(27, 9)] = Special.Cave,
        [Id(7, 21)] = Special.Shack,
        [Id(25, 53)] = Special.Cart,
        [Id(50, 33)] = Special.Family,
        [Id(54, 30)] = Special.Market,
        [Id(33, 29)] = Special.Cache,
        [Id(31, 26)] = Special.Hatch
    };
    public Action<string> Trace;
    public Action<string, bool> Audio;
    public int Revision
    {
        get; private set;
    }
    public int NewId() => S.Id++;
    public void Say(string msg, int seconds = 3)
    {
        S.Hint = msg;
        S.HintLife = seconds * Hz;
        Trace?.Invoke(msg);
    }
    public void Sound(string cue, bool alert = false) => Audio?.Invoke(cue, alert);
    public static string Label(Item item) => item switch { Item.Wood => "bois", Item.Stone => "pierre", Item.Food => "vivres", Item.Ruby => "rubis", Item.Fuel => "bûche", _ => "rien" };
    public static string Label(Job job) => job switch { Job.Wood => "Bûcheron", Job.Stone => "Carrier", Job.Food => "Cueillette", Job.Build => "Bâtisseur", _ => "Garde" };
    public static string Label(Order o) => o switch { Order.Work => "Au travail", Order.Recall => "Rappel au foyer", _ => "Aux postes" };
    public static string Side(string s) => s switch { "S" => "Sud", "W" => "Ouest", "E" => "Est", _ => "Nord" };
    public Valley(Rules rules, int seed = 731, State restore = null)
    {
        Rules = rules;
        S = restore ?? new State { Seed = seed, Wood = rules.InitialWood, Stone = rules.InitialStone, Food = rules.InitialFood };
        if (S.Version != 1)
            throw new InvalidDataException("Cette version de sauvegarde est incompatible.");
        if (restore == null)
        {
            H.Id = NewId();
            H.MoveTo(Id(29, 34));
            H.Hp = MaxLife;
            Add(Kind.Hall, Home, 145);
            Add(Kind.Store, Depot);
            Add(Kind.Fire, Fire);
            var r = Recruit("Rémi", 2, Job.Build, Id(24, 33));
            r.Intro = 1;
            r.Cargo = Item.Fuel;
            r.Count = 1;
            Recruit("Alba", 1, Job.Food, Id(30, 32)).Intro = 2;
            Recruit("Silas", 3, Job.Wood, Id(27, 33)).Intro = 3;
            Landscape();
            Schedule();
        }
        Index();
    }
    public Site Add(Kind kind, int tile, int hp = -1, bool built = true)
    {
        var b = new Site { Id = NewId(), Kind = kind, Tile = tile, Done = built, Hp = hp >= 0 ? hp : kind == Kind.Fire ? Rules.Hearth : Rules.Buildings[kind].Life };
        S.Sites.Add(b);
        return b;
    }
    public Worker Recruit(string name, int look, Job job, int t, Errand task = Errand.Resident)
    {
        var a = new Worker { Id = NewId(), Name = name, Look = look, Job = job, Task = task, Hp = 60 };
        a.MoveTo(t);
        S.People.Add(a);
        return a;
    }
    // Coordonnées fixes pour la première vallée. Les variations sont des fonctions de la graine sauvegardée.
    public int Pick(int x, int y, int n)
    {
        uint v = unchecked((uint)(S.Seed * 92837111 + x * 689287499 + y * 283923481));
        v ^= v >> 16;
        v *= 0x45d9f3b;
        v ^= v >> 16;
        return (int)(v % (uint)n);
    }
    void Landscape()
    {
        void Put(int x, int y, Item type = Item.Wood)
        {
            int t = Id(x, y);
            if (t < 0 || Water(t) || Trail(t) || Nodes[t] != null || Points.Keys.Any(p => D2(p, t) < 32 * 32))
                return;
            Nodes[t] = new()
            {
                Item = type,
                Tile = t,
                Left = type == Item.Stone ? 4 : 1
            };
            S.Nodes.Add(Nodes[t]);
        }
        foreach (var (x, y) in new (int, int)[] { (19, 28), (22, 28), (24, 27), (22, 36), (25, 35), (19, 37), (18, 32), (20, 34), (24, 39), (32, 26), (35, 28), (35, 37), (36, 39), (33, 41), (26, 24), (30, 22), (17, 24), (17, 40), (18, 43), (32, 46), (25, 48), (34, 49), (43, 27), (45, 37), (48, 38), (52, 40), (56, 34), (45, 25) })
            Put(x, y);
        foreach (var (x, y) in new (int, int)[] { (26, 36), (21, 30), (35, 32), (32, 37), (25, 27), (15, 25), (21, 41), (20, 20), (45, 33), (47, 31), (49, 39), (19, 48), (26, 51), (32, 52) })
            Put(x, y, Item.Food);
        foreach (var (x, y) in new (int, int)[] { (23, 25), (32, 24), (35, 31), (21, 36), (25, 41), (20, 29), (46, 35), (48, 31) })
            Put(x, y, Item.Stone);
        for (int y = 2; y < 62; y++)
            for (int x = 2; x < 62; x++)
            {
                bool forest = (x < 17 || x < 23 && y < 24 || x < 20 && y > 40 || x > 43 && y is < 21 or > 42 || x > 57 || y > 56 || y < 6);
                if (x is > 16 and < 37 && y is > 5 and < 16)
                {
                    if (Pick(x, y, 7) == 1 && x != 27)
                        Put(x, y, Item.Stone);
                    continue;
                }
                if (!forest || Trail(Id(x, y)) || x % 2 == 0 || y % 2 == 0)
                    continue;
                int pick = Pick(x, y, 100);
                if (pick < 60)
                    Put(x, y);
                else if (pick < 69)
                    Put(x, y, Item.Food);
            }
    }
    public void Index()
    {
        Array.Clear(Sites);
        Array.Clear(Nodes);
        foreach (var b in S.Sites)
            foreach (var t in Foot(b.Kind, b.Tile))
                Sites[t] = b;
        foreach (var n in S.Nodes)
            Nodes[n.Tile] = n;
        Revision++;
        maps.Clear();
    }
    public void Changed()
    {
        Index();
        foreach (var a in S.People)
            a.Next = -1;
        foreach (var a in S.Foes)
            a.Next = -1;
    }
}
