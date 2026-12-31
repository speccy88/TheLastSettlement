using static TheLastSettlement.Colonie.Plan;
namespace TheLastSettlement.Colonie;

public sealed partial class Valley
{
    public int Max(Site b) => b.Kind == Kind.Fire ? Rules.Hearth : Rules.Buildings[b.Kind].Life;
    public static int Left(Kind k, int t, int width) => X(t) - (k == Kind.Bridge ? 0 : (width - 1) / 2);
    public static int Top(Kind k, int t, int height) => Y(t) - (k == Kind.Bridge ? 0 : height - 1);
    public IEnumerable<int> Foot(Kind kind, int anchor)
    {
        var c = Rules.Buildings[kind];
        int x = Left(kind, anchor, c.Width), y = Top(kind, anchor, c.Height);
        for (int j = 0; j < c.Height; j++)
            for (int i = 0; i < c.Width; i++)
                yield return Id(x + i, y + j);
    }
    public static int Entry(Kind k, int t) => k == Kind.Bridge ? Bridge - 1 : t + 64;
    public static bool NeedsDoor(Kind k) => k is Kind.Hall or Kind.House or Kind.Store or Kind.Tower or Kind.Farm or Kind.Mill or Kind.Keep or Kind.Smithy;
    public int Reserved(Item item) => S.Sites.Where(b => !b.Done).Sum(b => item == Item.Wood ? Rules.Buildings[b.Kind].Wood - b.UsedWood : Rules.Buildings[b.Kind].Stone - b.UsedStone);
    public bool Occupied(int t) => H.Room == Place.Valley && Overlaps(t, H) || S.People.Any(a => !a.Away && Overlaps(t, a)) ||
        S.Foes.Any(a => a.Room == Place.Valley && !a.Flying && Overlaps(t, a)) || S.Bags.Any(b => b.Tile == t);
    public Worker CrossingSite(Kind k, int t)
    {
        foreach (int q in Foot(k, t))
            if (S.People.Find(a => !a.Away && Overlaps(q, a)) is Worker actor)
                return actor;
        return null;
    }
    static bool Overlaps(int t, Body a)
    {
        int x = Px(t), y = Py(t);
        return a.X + 4 >= x - 8 && a.X - 4 < x + 8 && a.Y + 3 >= y - 8 && a.Y - 3 < y + 8;
    }
    public string Refusal(Kind k, int t)
    {
        string lockReason = Locked(k);
        if (lockReason != "")
            return lockReason;
        if (t < 0)
            return L("Hors du val", "Outside the valley");
        var cfg = Rules.Buildings[k];
        if (k == Kind.Bridge && t != Bridge)
            return L("Placer sur les planches de la rive ouest", "Place on the planks on the west bank");
        var cells = Foot(k, t).ToArray();
        foreach (int q in cells)
        {
            if (q < 0 || X(q) is <= 0 or >= 63 || Y(q) is <= 0 or >= 63)
                return L("Laisser libres les voies d’arrivée", "Keep entry paths clear");
            if (Sites[q] != null)
                return Sites[q].Ruin ? L("Récupérer les débris", "Salvage debris") : L("Terrain déjà occupé", "Space occupied");
            if (k != Kind.Bridge && Water(q))
                return L("Terrain inondé", "Flooded ground");
            if (Nodes[q]?.Left > 0)
                return L("Récolter d’abord", "Harvest this first");
            if (Points.ContainsKey(q) || Points.ContainsKey(q - 64))
                return L("Accès d’expédition", "Expedition entrance");
            if (Occupied(q))
                return L("Personne ou charge sur place", "Someone or something is in the way");
            if (S.Sites.Any(b => !b.Ruin && NeedsDoor(b.Kind) && Entry(b.Kind, b.Tile) == q))
                return L("Laisser le seuil libre", "Keep the doorway clear");
            if (q == Bridge - 1 || q == Bridge + 4 || q == Bridge + 63 || q == Bridge + 68)
                return L("Accès au pont", "Bridge approach");
        }
        if (k == Kind.Mill && !cells.Any(c => Water(c + 1) || Water(c - 1)))
            return L("Le moulin doit toucher une berge", "Build the mill on a riverbank");
        if (NeedsDoor(k) && (Blocked(Entry(k, t)) || Y(t) >= 62))
            return L("Entrée obstruée", "Entrance blocked");
        if (k != Kind.Bridge && !Connected(k, t, cells))
            return L("Risque d’enfermement • prévoir une porte", "No way out • Add a gate");
        if (S.Wood < cfg.Wood || S.Stone < cfg.Stone)
            return Shortfall(cfg);
        return "";
    }
    public string Shortfall(Blueprint cfg)
    {
        int wood = Math.Max(0, cfg.Wood - S.Wood), stone = Math.Max(0, cfg.Stone - S.Stone);
        if (wood + stone == 0)
            return "";
        return L("Il manque ", "Need ") + Materials(wood, stone);
    }
    public string Materials(int wood, int stone) =>
        (wood > 0 ? L($"{wood} bois", $"{wood} wood") : "")
        + (wood > 0 && stone > 0 ? L(" et ", " and ") : "")
        + (stone > 0 ? L(stone == 1 ? "1 pierre" : $"{stone} pierres", $"{stone} stone") : "");
    // Une porte, même verrouillée, reste ouvrable. Les accès permanents et chaque personne
    // doivent garder un itinéraire vers un lieu sûr sur leur rive.
    bool Connected(Kind kind, int tile, int[] cells)
    {
        Span<byte> pass = stackalloc byte[Count];
        for (int i = 0; i < Count; i++)
            pass[i] = (byte)(Blocked(i) && Sites[i]?.Kind != Kind.Gate ? 0 : 1);
        if (kind != Kind.Gate)
            foreach (int q in cells)
                pass[q] = 0;
        Span<int> queue = stackalloc int[Count];
        int start = 0, end = 0;
        foreach (int n in new[] { Fire + 64, Id(54, 31) })
        {
            if (pass[n] != 1)
                return false;
            pass[n] = 2;
            queue[end++] = n;
        }
        while (start < end)
        {
            int p = queue[start++];
            foreach (int d in Steps)
            {
                int i = p + d;
                if (!Adj(p, i) || pass[i] != 1)
                    continue;
                pass[i] = 2;
                queue[end++] = i;
            }
        }
        foreach (var p in Points.Keys)
            if (pass[p + 64] != 2)
                return false;
        foreach (var b in S.Sites)
            if (!b.Ruin && NeedsDoor(b.Kind) && pass[Entry(b.Kind, b.Tile)] != 2)
                return false;
        if (NeedsDoor(kind) && pass[Entry(kind, tile)] != 2)
            return false;
        if (H.Room == Place.Valley && pass[H.Tile] != 2)
            return false;
        foreach (var a in S.People)
            if (!a.Away && pass[a.Tile] != 2)
                return false;
        foreach (var a in S.Foes)
            if (a.Room == Place.Valley && !a.Flying && pass[a.Tile] != 2)
                return false;
        foreach (int q in cells)
            foreach (int step in Steps)
                if (pass[q + step] == 2)
                    return true;
        return false;
    }
    public Site PlanSite(Kind k, int tile)
    {
        var refusal = Refusal(k, tile);
        if (refusal != "")
        {
            Say(refusal);
            return null;
        }
        var cfg = Rules.Buildings[k];
        S.Wood -= cfg.Wood;
        S.Stone -= cfg.Stone;
        var b = Add(k, tile, 1, false);
        Changed();
        // An explicit order takes priority over routine repairs. Do not
        // interrupt another build or leave a burning hearth unattended.
        if (!S.People.Any(a => a.Hired && !a.Away && a.Job == Job.Build && a.Target < 0 && a.Wound == 0 && Reach(a, tile)))
        {
            var builder = S.People.Where(a => a.Hired && !a.Away && a.Wound == 0 && a.Job == Job.Build &&
                a.Target >= 0 && Sites[a.Target] is { Done: true, Kind: not Kind.Fire } && Reach(a, tile))
                .MinBy(a => Distance(a.Tile, tile));
            if (builder != null)
                Release(builder);
        }
        Say(L($"{NameOf(cfg)} • matériaux réservés", $"{NameOf(cfg)} • Materials reserved"), 2);
        Sound("bois");
        return b;
    }
    public int Needed(Site b) => Rules.Buildings[b.Kind].Seconds * Hz;
    public void Build(Site b, int units)
    {
        if (b == null || b.Done || units < 1)
            return;
        var cfg = Rules.Buildings[b.Kind];
        int full = Needed(b), previous = b.Progress;
        b.Progress = Math.Min(full, b.Progress + units);
        b.UsedWood = cfg.Wood * b.Progress / full;
        b.UsedStone = cfg.Stone * b.Progress / full;
        b.Hp = Math.Min(cfg.Life, b.Hp + cfg.Life * b.Progress / full - cfg.Life * previous / full);
        if (b.Progress < full)
            return;
        b.Done = true;
        Cues.Add(new(Effect.Build, Px(b.Tile), Py(b.Tile), Place.Valley, S.Tick));
        b.Hp = Math.Min(b.Hp, cfg.Life);
        if (b.Kind == Kind.Bridge)
        {
            S.Lift = 0;
            S.Raised = S.Closing = false;
            Redirect();
        }
        if (b.Kind == Kind.Mill)
            S.Mill = Mill.Timber;
        ReleaseSite(b);
        Changed();
        Say(L($"{NameOf(cfg)} • travaux terminés", $"{NameOf(cfg)} • Construction complete"));
        Sound("fini");
    }
    void ReleaseSite(Site b)
    {
        foreach (var a in S.People)
            if (a.Target == b.Tile || a.Tower == b.Id)
                Release(a);
        if (H.Work != Work.None && H.Focus == b.Tile)
            Stop();
    }
    public void Cancel(Site b)
    {
        if (b == null || b.Done || b.Kind is Kind.Hall or Kind.Store || !S.Sites.Contains(b))
            return;
        var c = Rules.Buildings[b.Kind];
        int w = c.Wood - b.UsedWood, s = c.Stone - b.UsedStone;
        S.Wood += w;
        S.Stone += s;
        S.LostWood += b.UsedWood;
        S.LostStone += b.UsedStone;
        ReleaseSite(b);
        S.Sites.Remove(b);
        Changed();
        Say(w + s == 0 ? L("Annulé • Matériaux déjà utilisés", "Canceled • All materials already used")
            : L("Annulé • Retour en stock   ", "Canceled • Refunded   ") + Materials(w, s));
    }
    public void Salvage(Site b)
    {
        if (!b.Ruin || b.Kind == Kind.Fire || !S.Sites.Contains(b))
            return;
        bool permanent = b.Kind is Kind.Hall or Kind.Store;
        if (permanent && Foot(b.Kind, b.Tile).Any(Occupied))
        {
            Say(L("Libérez la ruine pour reconstruire", "Clear the ruins to rebuild"));
            return;
        }
        int value = permanent || b.UsedWood == 0 ? 0 : Math.Max(1, b.UsedWood / 2);
        if (value > 0 && H.Cargo != Item.None)
        {
            Say(L("Libérez vos bras pour récupérer le bois", "Free your hands to salvage Wood"));
            return;
        }
        if (value > 0)
        {
            H.Cargo = Item.Wood;
            H.Count = value;
        }
        if (permanent)
        {
            b.Done = false;
            b.Progress = b.UsedWood = b.UsedStone = 0;
            b.Hp = 1;
        }
        else
            S.Sites.Remove(b);
        Changed();
        Say(permanent ? L("Bois réemployé • reconstruction lancée", "Wood reused • Rebuilding") : value > 0 ? L("Bois récupéré • à rapporter au dépôt", "Wood salvaged • Return to the Storehouse") : L("Débris dégagés", "Debris cleared"));
    }
    public void Repair(Site b, int units)
    {
        if (b == null || !b.Live || b.Hp >= Max(b))
            return;
        b.RepairTicks += units * (S.Tools ? 2 : 1);
        if (b.RepairTicks >= 6)
        {
            int hp = b.RepairTicks / 6;
            b.Hp = Math.Min(Max(b), b.Hp + hp);
            b.RepairTicks %= 6;
            if (b.Hp >= Max(b))
            {
                b.RepairTicks = 0;
                Say(L($"{NameOf(b.Kind)} • en état", $"{NameOf(b.Kind)} • Fully repaired"));
                if (H.Work == Work.Repair && H.Focus == b.Tile)
                    Stop();
            }
        }
    }
    public void Damage(Site b, int hit)
    {
        if (b == null || b.Ruin)
            return;
        int before = b.Hp;
        b.Hp = Math.Max(0, b.Hp - hit);
        if (hit > 0)
            Cues.Add(new(b.Hp == 0 ? Effect.Breach : Effect.Hurt, Px(b.Tile), Py(b.Tile), Place.Valley, S.Tick, before - b.Hp));
        if (b.Kind == Kind.Fire && hit > 0)
        {
            S.Alert = 2 * Hz;
            S.LastWarning = Fire;
        }
        if (b.Hp / 24 != before / 24)
            maps.Clear();
        if (b.Hp > 0)
            return;
        if (!b.Done)
        {
            var c = Rules.Buildings[b.Kind];
            S.Wood += c.Wood - b.UsedWood;
            S.Stone += c.Stone - b.UsedStone;
        }
        b.Done = true;
        S.Today.Fallen++;
        if (b.Kind == Kind.Store)
        {
            S.Wood /= 2;
            S.Food /= 2;
        }
        if (b.Kind == Kind.Fire)
            S.Result = Result.Lost;
        if (b.Kind == Kind.Tower)
            foreach (var worker in S.People.Where(a => a.AssignedTower == b.Id))
                worker.AssignedTower = 0;
        ReleaseSite(b);
        Changed();
        Say(L($"Brèche ouverte • {NameOf(b.Kind)}", $"Breach • {NameOf(b.Kind)}"));
        Sound("alarme", true);
    }
    public void Gate(Site b)
    {
        if (b is not { Live: true, Kind: Kind.Gate })
            return;
        if (!b.Locked && Occupied(b.Tile))
        {
            Say(L("Quelqu’un est dans le passage", "Someone is in the way"));
            return;
        }
        b.Locked = !b.Locked;
        Changed();
        Say(b.Locked ? L("Porte verrouillée", "Gate locked") : L("Porte ouverte aux alliés", "Gate open to allies"));
    }
    public int Isolated => S.People.Count(p => OnSide(p.Tile)) + (H.Room == Place.Valley && OnSide(H.Tile) ? 1 : 0);
    // Le centre d’une unité peut être sur la berge tandis que ses pieds touchent encore le bois.
    static bool OnDeck(Body a)
    {
        int left = Px(Bridge) - 8, top = Py(Bridge) - 8;
        return a.X + 4 >= left && a.X - 4 < left + 4 * Tile && a.Y + 3 >= top && a.Y - 3 < top + 2 * Tile;
    }
    public bool Crossing => H.Room == Place.Valley && OnDeck(H) || S.People.Any(a => !a.Away && OnDeck(a)) ||
        S.Foes.Any(a => a.Room == Place.Valley && !a.Flying && OnDeck(a));
    public void Winch()
    {
        if (Sites[Bridge]?.Live != true)
            return;
        if (S.Closing)
        {
            S.Closing = false;
            Say(L("Levage annulé", "Bridge lift canceled"));
            return;
        }
        if (!S.Raised && Crossing)
        {
            S.Closing = true;
            Say(L("Passage occupé • levage en attente", "Waiting for the bridge to clear"));
            return;
        }
        S.Raised = !S.Raised;
        Changed();
        Say(S.Raised ? L("Pont relevé", "Bridge raised") : L("Descente du tablier", "Lowering the bridge"));
        Sound("bois");
        if (S.Raised)
            Redirect();
    }
    public const int LiftSteps = 24;
    void BridgeStep()
    {
        if (S.Closing && !Crossing)
        {
            S.Closing = false;
            Winch();
        }
        if (S.Raised)
            S.Lift = Math.Min(LiftSteps, S.Lift + 1);
        else if (S.Lift > 0 && --S.Lift == 0)
        {
            Changed();
            Say(L("Route du hameau rouverte", "Road to the hamlet reopened"));
            Sound("fini");
        }
    }
    public void Caravan()
    {
        if (!Open || !S.Trading || S.People.Any(p => p.Task == Errand.Caravan))
            return;
        int departure = Id(53, 32);
        var a = Recruit("Convoi", 5, Job.Wood, Blocked(departure) ? Id(54, 31) : departure, Errand.Caravan);
        a.Cargo = Item.Wood;
        a.Count = Rules.ConvoyWood;
        Say(L("Le convoi a quitté le hameau", "The caravan has left the hamlet"));
    }
}
