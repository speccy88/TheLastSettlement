using static TheLastSettlement.Colonie.Plan;
namespace TheLastSettlement.Colonie;

public sealed partial class Valley
{
    public void Release(Worker a)
    {
        if (a.Target >= 0 && Nodes[a.Target] is Resource node && node.Owner == a.Id)
            node.Owner = 0;
        a.Progress = a.Tower = a.Rest = 0;
        a.Next = a.Target = a.Goal = -1;
        a.Walk = 0;
    }
    public void Assign(Worker a, Job job)
    {
        if (!a.Hired)
            return;
        if (a.Job == job && a.Intro == 0)
        {
            Say($"{a.Name} • {Label(job)}");
            return;
        }
        Release(a);
        a.Intro = 0;
        a.AssignedTower = 0;
        a.Job = job;
        Say($"{a.Name} • {Label(job)}");
    }
    public Worker Watchman(Site tower) => S.People.Find(a => a.Tower == tower.Id || a.AssignedTower == tower.Id);
    public bool PostGuard(Worker a, Site tower)
    {
        if (tower is not { Live: true, Kind: Kind.Tower } || Sites[tower.Tile] != tower || a == null || !a.Hired ||
            a.Away || a.Wound > 0 || !S.People.Contains(a) || Watchman(tower) != null || !Reach(a, tower.Tile))
            return false;
        Release(a);
        a.Intro = 0;
        a.Job = Job.Guard;
        a.AssignedTower = tower.Id;
        Say(a.Name + (S.Order == Order.Recall ? L(" • En attente de la fin du rappel", " • Waiting for recall to end")
            : a.Cargo != Item.None ? L(" • Rejoint la tour après livraison", " • Will take watch after delivery")
            : L(" • En route vers la tour", " • Heading to the tower")));
        return true;
    }
    public void Bell(Order order)
    {
        foreach (var a in S.People.Where(a => a.Hired))
        {
            if (order != S.Order || a.Intro != 0)
                Release(a);
            a.Intro = 0;
        }
        S.Order = order;
        Say($"{Label(order)}" + (Isolated > 0 && !Open ? L($" • {Isolated} à l’est", $" • {Isolated} on the east bank") : ""));
        Sound("cloche", true);
    }
    public void Drop(Carrier a)
    {
        if (a.Cargo == Item.None)
            return;
        S.Bags.Add(new(NewId(), a.Tile, a.Cargo, a.Count));
        a.Cargo = Item.None;
        a.Count = 0;
    }
    public void Deliver(Carrier a)
    {
        if (a.Count < 1 || a.Cargo == Item.None)
            return;
        if (S.Campaign && a is Worker { Task: Errand.Resident } && MillActive &&
            (a.Cargo == Item.Wood && S.Mill == Mill.Timber || a.Cargo == Item.Food && S.Mill == Mill.Flour))
        {
            a.Count += Rules.MillYield;
            S.Milled += Rules.MillYield;
        }
        switch (a.Cargo)
        {
            case Item.Wood:
                S.Wood += a.Count;
                S.Today.Wood += a.Count;
                break;
            case Item.Stone:
                S.Stone += a.Count;
                S.Today.Stone += a.Count;
                break;
            case Item.Food:
                S.Food += a.Count;
                S.Today.Food += a.Count;
                break;
            case Item.Ruby:
                S.Rubies += a.Count;
                break;
            case Item.Fuel:
                S.Today.Supplies++;
                break;
        }
        if (a.Cargo != Item.Fuel)
            Pulse(Effect.Delivery, a, a.Count, a.Cargo);
        if (a is Worker { Task: Errand.Caravan })
        {
            S.Convoys++;
            Say(L($"Convoi arrivé • +{a.Count} bois", $"Caravan arrived • +{a.Count} Wood"));
        }
        if (a == H)
        {
            Say(L($"Livraison • +{a.Count} {Label(a.Cargo)}", $"Delivered • +{a.Count} {Label(a.Cargo)}"), 2);
            Sound("fini");
        }
        if (a.Cargo != Item.Fuel)
            S.Deliveries++;
        a.Cargo = Item.None;
        a.Count = 0;
    }
    public void Harvest(Carrier a, Resource n)
    {
        if (a.Cargo != Item.None || n.Left <= 0 || n.Owner != a.Id)
            return;
        a.Cargo = n.Item;
        a.Count = n.Item switch
        {
            Item.Wood => Rules.WoodYield,
            Item.Stone => Rules.StoneYield,
            _ => Rules.FoodYield
        };
        if (S.Blades && n.Item is Item.Wood or Item.Stone)
            a.Count++;
        n.Left--;
        n.Owner = 0;
        if (n.Left == 0)
        {
            if (n.Item == Item.Food)
                n.Regrow = 75 * Hz;
            Changed();
        }
        if (a == H)
        {
            Stop();
            Say(DeliveryTip(a));
            Sound("bois");
        }
    }
    public int DropOff(Carrier a) => a.Cargo == Item.Fuel ? Fire : StoreAt;
    public string DeliveryTip(Carrier a) => $"{a.Count} {Label(a.Cargo)}   •   " + (DropOff(a) == Depot
        ? L("Apportez à la réserve", "Take to the storehouse")
        : L("Apportez au foyer", "Take to the fire"));
    void Supper()
    {
        S.Supper = true;
        int need = 0;
        foreach (var a in S.People.Where(a => a.Hired))
        {
            if (S.Food > 0)
            {
                S.Food--;
                S.Today.Meals++;
                a.RationDebt = Math.Max(0, a.RationDebt - 2);
            }
            else
            {
                need++;
                a.RationDebt = Math.Min(4, a.RationDebt + 1);
            }
        }
        S.Today.Missing = need;
        Say(need > 0 ? L($"Manque de vivres • {need} à jeun", $"Food shortage • {need} hungry") : L("Crépuscule • dernière cloche avant l’assaut", "Dusk • Last bell before the siege"), 5);
        Sound("cloche", true);
    }
    public int Readiness(Worker a) => Math.Max(55, 100 - a.RationDebt * 12);
    public int Productivity(Worker a) => Math.Max(40, 100 - a.RationDebt * 15);
    void WorkStep(Worker a)
    {
        if (a.Flash > 0)
            a.Flash--;
        if (a.Cool > 0)
            a.Cool--;
        if (a.Swing > 0)
            a.Swing--;
        if (a.Wound > 0)
        {
            if (--a.Wound == 0)
            {
                a.Hp = 36;
                Say(L($"{a.Name} reprend son poste", $"{DisplayName(a)} is back on duty"));
            }
            return;
        }
        if (S.Expedition && S.Party.Contains(a.Id) && (!S.Sealed || a.Away))
        {
            Companion(a);
            return;
        }
        if (a.Task == Errand.Escort)
        {
            int goal = Fire;
            if (!Reach(a, Fire))
            {
                Shelter(a);
                return;
            }
            if (H.Room == Place.Valley && Dist(H, Fire) > 52 * 52 && Reach(a, H.Tile))
            {
                if (Dist(a, H) > 20 * 20)
                    Travel(a, H.Tile, 53);
                else
                    a.Walk = 0;
                return;
            }
            if (!Travel(a, goal, 48) && Dist(a, Fire) > 24 * 24)
                return;
            a.Task = Errand.Waiting;
            if (a.Carpenter)
                S.Trading = true;
            S.Today.Saved++;
            Release(a);
        }
        if (a.Task == Errand.Waiting)
        {
            if (Residents >= Beds)
            {
                a.Walk = 0;
                return;
            }
            a.Task = Errand.Resident;
            Say(L($"{a.Name} s’installe • {Residents} vivres au soir", $"{a.Name} moved in • {Residents} Food at dusk"));
        }
        if (a.Task == Errand.Returning)
        {
            if (Reach(a, Id(54, 31)) && Travel(a, Id(54, 31), 40))
                S.People.Remove(a);
            return;
        }
        if (a.Task == Errand.Caravan)
        {
            if (!Reach(a, StoreAt))
            {
                Shelter(a);
                return;
            }
            if (Travel(a, StoreAt, 36))
            {
                Deliver(a);
                S.People.Remove(a);
            }
            return;
        }
        if (a.Intro != 0)
        {
            if (a.Intro == 1)
            {
                if (Travel(a, Fire, 30))
                {
                    Deliver(a);
                    a.Intro = 0;
                    Release(a);
                }
            }
            else if (a.Intro == 2)
            {
                a.Dir = 1;
                a.Swing = 4;
                if (S.Tick >= Hz * 4)
                {
                    a.Intro = 0;
                    Hearth.Hp = Math.Min(Max(Hearth), Hearth.Hp + 1);
                }
            }
            else if (Travel(a, Id(28, 38), 31))
            {
                a.Intro = 0;
                Release(a);
            }
            return;
        }
        if (a.Cargo != Item.None)
        {
            int dest = a.Cargo == Item.Fuel ? Fire : StoreAt;
            if (!Reach(a, dest))
            {
                Shelter(a);
                return;
            }
            if (Travel(a, dest, 37))
            {
                Deliver(a);
                Release(a);
            }
            return;
        }
        if (a.Job == Job.Guard && S.Order != Order.Recall)
        {
            Guard(a);
            return;
        }
        if (S.Order != Order.Work || Phase == Phase.Night)
        {
            if (a.Target >= 0)
                Release(a);
            if (!Reach(a, Fire))
            {
                Shelter(a);
                return;
            }
            if (S.Order == Order.Defend)
            {
                Defend(a, false);
                return;
            }
            if (Phase == Phase.Night)
                Melee(a, 7);
            int shelter = Sites[Home]?.Live == true ? Entry(Kind.Hall, Home) : Fire;
            if (Dist(a, shelter) > 21 * 21)
                Travel(a, shelter, 43);
            else
                a.Walk = 0;
            return;
        }
        if (a.Rest > 0)
        {
            a.Rest--;
            return;
        }
        if (a.Target == -1)
        {
            a.Target = FindWork(a);
            if (a.Target < 0)
            {
                a.Rest = Hz;
                a.Walk = 0;
                return;
            }
        }
        if (!Reach(a, a.Target))
        {
            Release(a);
            a.Rest = Hz;
            return;
        }
        if (!Travel(a, a.Target, 42))
            return;
        a.Walk = 0;
        if (S.Tick % 22 == 0)
            a.Swing = 8;
        int rate = Productivity(a);
        if (Sites[a.Target] is Site b)
        {
            if (b.Ruin)
            {
                Release(a);
                return;
            }
            if (a.Job == Job.Build)
            {
                int amount = (a.Carpenter ? 2 : 1) * (S.Tick * rate / 100 - (S.Tick - 1) * rate / 100);
                if (!b.Done)
                    Build(b, amount);
                else if (b.Hp < Max(b))
                    Repair(b, amount);
                else
                    Release(a);
                return;
            }
            if (!b.Live || b.Kind != Kind.Farm)
            {
                Release(a);
                return;
            }
            b.Growth += rate;
            if (b.Growth >= Rules.WorkSeconds * Hz * 100)
            {
                a.Cargo = Item.Food;
                a.Count = Rules.FarmYield + (S.Seeds ? 2 : 0);
                b.Growth = 0;
                Release(a);
            }
            return;
        }
        var n = Nodes[a.Target];
        if (n == null || n.Owner != a.Id || n.Left <= 0)
        {
            Release(a);
            return;
        }
        a.Progress += rate;
        if (a.Progress >= Rules.WorkSeconds * Hz * 100)
        {
            Harvest(a, n);
            Release(a);
        }
    }
    int FindWork(Worker a)
    {
        bool Free(int t) => !S.People.Any(p => p != a && p.Target == t);
        if (a.Job == Job.Build)
        {
            var site = S.Sites.Where(b => !b.Ruin && (!b.Done || b.Hp < Max(b)) && Free(b.Tile))
                .OrderBy(b => b.Done ? b.Kind == Kind.Fire ? 1 : 2 : 0).ThenBy(b => b.Id).FirstOrDefault(b => Reach(a, b.Tile));
            return site?.Tile ?? -1;
        }
        if (a.Job == Job.Food)
        {
            var farm = S.Sites.FirstOrDefault(b => b.Live && b.Kind == Kind.Farm && Free(b.Tile) && Reach(a, b.Tile));
            if (farm != null)
                return farm.Tile;
        }
        Item type = a.Job == Job.Wood ? Item.Wood : a.Job == Job.Stone ? Item.Stone : Item.Food;
        var n = S.Nodes.Where(n => n.Item == type && n.Left > 0 && n.Owner == 0 && (Open || OnSide(n.Tile) == OnSide(a.Tile)))
            .OrderBy(n => Dist(a, n.Tile)).FirstOrDefault(n => Reach(a, n.Tile));
        if (n == null)
            return -1;
        n.Owner = a.Id;
        return n.Tile;
    }
    void Shelter(Worker a)
    {
        int refuge = Id(53, 31);
        if (OnSide(a.Tile) && Reach(a, refuge))
            Travel(a, refuge, 36);
        else
            a.Walk = 0;
    }
    void Civilians()
    {
        for (int i = S.People.Count - 1; i >= 0; i--)
            WorkStep(S.People[i]);
        foreach (var n in S.Nodes)
        {
            if (n.Regrow > 0 && --n.Regrow == 0)
            {
                // Un buisson bloque le sol comme un pieu. Garder libres les seuils et les chemins.
                if (Occupied(n.Tile) || Sites[n.Tile] != null || !Connected(Kind.Wall, n.Tile, [n.Tile]))
                    n.Regrow = Hz * 10;
                else
                {
                    n.Left = 1;
                    Changed();
                }
            }
        }
    }
}
