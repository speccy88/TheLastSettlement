using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement.Colonie;

public sealed partial class Valley
{
    public static readonly int Exit = Id(32, 36), Door = Id(32, 27), Chest = Id(32, 29), Lever = Id(38, 34), Bed = Id(27, 30);
    public static bool Inside(Place p, int t)
    {
        int i = X(t), j = Y(t);
        if (i is < 25 or > 39 || j is < 27 or > 36)
            return false;
        if (p == Place.Source)
            return true;
        if (p == Place.Hall)
            return !(j <= 29 && i is < 29 or > 35 || j == 32 && i is 30 or 31 or 32 or 33);
        return !(i is 28 or 36 && j is 30 or 33 || p == Place.Mine && j is 31 or 32 && i is >= 31 and <= 35);
    }
    public static bool InRange(int x, int y, int t, int r = 25) => Sq(Px(t) - x, Py(t) - y) <= r * r;
    public bool Walkable(int x, int y)
    {
        for (int i = -4; i <= 4; i += 8)
            for (int j = -3; j <= 3; j += 6)
            {
                int t = At(x + i, y + j);
                if (H.Room == Place.Valley ? Blocked(t) : !Inside(H.Room, t))
                    return false;
            }
        return true;
    }
    public void Stop()
    {
        if (H.Work == Work.Harvest && Nodes[H.Focus]?.Owner == H.Id)
            Nodes[H.Focus].Owner = 0;
        H.Work = Work.None;
        H.Effort = 0;
        H.Focus = 0;
    }
    public int WorkTotal => H.Work switch
    {
        Work.Harvest => Rules.ManualSeconds * Hz / (S.Axe && Nodes[H.Focus]?.Item == Item.Wood ? 2 : 1),
        Work.Build => Needed(Sites[H.Focus]),
        Work.Repair => Max(Sites[H.Focus]),
        _ => 0
    };
    public int WorkNow => H.Work switch
    {
        Work.Harvest => H.Effort,
        Work.Build => Sites[H.Focus].Progress,
        Work.Repair => Sites[H.Focus].Hp,
        _ => 0
    };
    void HeroStep(Intent input)
    {
        if (H.Flash > 0)
            H.Flash--;
        if (H.Cool > 0)
            H.Cool--;
        if (H.Swing > 0)
            H.Swing--;
        if (H.Down > 0)
        {
            var help = H.Room == Place.Valley ? S.People.FirstOrDefault(a => a.Hired && !a.Away && a.Wound == 0 && Dist(a, H) < 38 * 38 && Clear(a.X, a.Y, H.X, H.Y)) : null;
            if (help != null && H.Down <= 6 * Hz)
            {
                H.Down = 0;
                Say(L($"{help.Name} vous a relevé", $"{help.Name} helped you up"));
            }
            else if (--H.Down == 0)
            {
                if (H.Room != Place.Valley)
                {
                    H.Room = Place.Valley;
                    H.MoveTo(Landing(H.Outside));
                }
                Drop(H);
                H.MoveTo(Landing(Fire + 64));
                Say(L("Retour au foyer • charge laissée sur place", "Back at the fire • You dropped your load"));
            }
            if (H.Down == 0)
            {
                H.Hp = MaxLife / 2;
                Pulse(Effect.Heal, H, H.Hp);
                H.Flash = 2 * Hz;
            }
            return;
        }
        if (Phase == Phase.Day && S.Tick % 60 == 0)
            H.Hp = Math.Min(MaxLife, H.Hp + 1);
        if (H.ParryRest > 0)
            H.ParryRest--;
        if (H.ParryWindow > 0)
            H.ParryWindow--;
        if (input.Shield && !H.Shield && H.Swing == 0 && H.ParryRest == 0)
        {
            H.ParryWindow = 6;
            H.ParryRest = 19;
        }
        H.Shield = input.Shield && H.Swing == 0;
        if (!H.Shield)
            H.ParryWindow = 0;
        if (H.Shield)
            H.QueuedStrike = 0;
        else if (input.Pressed && H.Cool is > 0 and <= 4)
            H.QueuedStrike = H.Cool;
        if (input.Dx != 0 || input.Dy != 0)
        {
            Stop();
            int dx = Math.Sign(input.Dx), dy = Math.Sign(input.Dy);
            H.Dir = Facing(dx, dy);
            H.Walk++;
            H.Pace += H.Shield ? (dx * dy != 0 ? 27 : 38) : dx * dy != 0 ? 55 : 78;
            int n = H.Pace / Hz;
            H.Pace %= Hz;
            for (int i = 0; i < n; i++)
            {
                if (Walkable(H.X + dx, H.Y))
                    H.X += dx;
                if (Walkable(H.X, H.Y + dy))
                    H.Y += dy;
            }
        }
        else
            H.Walk = 0;
        if ((input.Hit || input.Pressed || H.QueuedStrike > 0) && !H.Shield && H.Cool <= 0)
        {
            H.QueuedStrike = 0;
            Stop();
            H.Swing = 10;
            H.Cool = Rules.SwordCooldown;
            Sound("lame");
            var target = Nearest(H, 29, H.Room == Place.Valley);
            if (target != null)
            {
                H.Dir = Facing(target.X - H.X, target.Y - H.Y);
                foreach (var f in S.Foes)
                {
                    if (f.Detour > 0 || f.Room != H.Room || f.Hp <= 0 || Dist(f, H) > 30 * 30)
                        continue;
                    if (H.Room == Place.Valley && !Clear(H.X, H.Y, f.X, f.Y))
                        continue;
                    int dx = f.X - H.X, dy = f.Y - H.Y;
                    int toward = H.Dir switch
                    {
                        0 => dy,
                        1 => -dx,
                        2 => -dy,
                        _ => dx
                    };
                    if (toward >= -6)
                        Hit(f, SwordPower + (f.Stun > 0 ? 12 : 0));
                }
            }
        }
        if (H.Work == Work.Harvest)
        {
            if (Nodes[H.Focus] is not { Left: > 0 } n || n.Owner != H.Id)
            {
                Stop();
                return;
            }
            if (++H.Effort >= WorkTotal)
                Harvest(H, n);
            else if (H.Effort % 20 == 1)
                Sound("bois");
        }
        else if (H.Work != Work.None)
        {
            var b = Sites[H.Focus];
            if (b == null || b.Ruin)
            {
                Stop();
                return;
            }
            if (S.Tick % 22 == 0)
                Sound("bois");
            if (H.Work == Work.Build)
                Build(b, 3);
            else
                Repair(b, 3);
        }
        if (H.Room == Place.Valley && H.Walk > 0)
        {
            for (int i = S.Bags.Count - 1; i >= 0; i--)
            {
                var bag = S.Bags[i];
                if (bag.Item != Item.Ruby || Dist(H, bag.Tile) > 12 * 12)
                    continue;
                S.Rubies += bag.Count;
                Pulse(Effect.Gem, H, bag.Count, Item.Ruby);
                S.Bags.RemoveAt(i);
                Sound("piece");
            }
        }
        if (H.Room == Place.Valley && H.Cargo != Item.None)
        {
            int dest = H.Cargo == Item.Fuel ? Fire : StoreAt;
            if (Dist(H, dest) <= 22 * 22 || AtDepot(dest))
                Deliver(H);
        }
    }
    bool AtDepot(int dest) => dest == Depot && Math.Abs(H.X - Px(Depot)) <= 32 && Math.Abs(H.Y - Py(Depot)) <= 19;
    public Choice Focus(int index = 0, int? pointerX = null, int? pointerY = null)
    {
        Choice pick = default;
        int best = int.MaxValue;
        bool multiple = false;
        List<(int score, Choice candidate)> other = index > 0 ? new() : null;
        Choice Resolve()
        {
            if (!multiple)
                return pick;
            if (other != null)
            {
                // A building may occupy several tiles. Keep the best tile of
                // each object so the next press always selects a different one.
                var objects = other.OrderBy(item => item.score).Select(item => item.candidate)
                    .DistinctBy(c => (c.Type, c.Id)).ToArray();
                pick = objects[index % objects.Length];
            }
            return pick with
            {
                Multiple = true
            };
        }
        void Test(Target type, int id, int t, string text, int bonus = 0, int radius = 25, int? x = null, int? y = null)
        {
            int dx = (x ?? Px(t)) - H.X, dy = (y ?? Py(t)) - H.Y;
            int d = Sq(dx, dy);
            if (d > radius * radius)
                return;
            int front = H.Dir switch
            {
                0 => dy,
                1 => -dx,
                2 => -dy,
                _ => dx
            };
            int v = d - front * 11 - bonus;
            if (pointerX is int px && pointerY is int py)
            {
                // A nearby object should respond only when its sprite or
                // footprint was clicked. The floor still means "walk here".
                int u = px - (x ?? Px(t)), r = py - (y ?? Py(t));
                int above = type switch
                {
                    Target.Worker => 18,
                    Target.Resource when Nodes[t]?.Item == Item.Wood => 34,
                    Target.Point or Target.Lever or Target.Chest => 20,
                    Target.Site when Sites[t]?.Kind is Kind.Tower or Kind.Hall or Kind.House or Kind.Keep => 26,
                    Target.Site => 13,
                    _ => 9
                };
                if (Math.Abs(u) > 9 || r > 8 || r < -above)
                    return;
                v = Sq(u, r + Math.Max(0, above - 8) / 2) - (type == Target.Worker ? 25 : 0);
            }
            Choice candidate = new(type, id, t, text);
            multiple |= pick.Type != Target.None && (type != pick.Type || id != pick.Id);
            other?.Add((v, candidate));
            if (v >= best)
                return;
            best = v;
            pick = candidate;
        }
        if (H.Room != Place.Valley)
        {
            Test(Target.Leave, 0, Exit, H.Room == Place.Vault ? L("Revenir à la galerie", "Back to the mine") : L("Sortir", "Exit"));
            if (H.Room == Place.Source)
            {
                for (int i = 0; i < Seals.Length; i++)
                    if ((S.Seals & (1 << i)) == 0)
                        Test(Target.Seal, i, Seals[i], L("Éteindre la pierre de faille", "Seal the rift stone"));
            }
            if (H.Room == Place.Hall)
                Test(Target.Bed, 0, Bed, L("Repos • 1 ration", "Rest • 1 ration"));
            if (H.Room == Place.Mine)
                Test(Target.Door, 0, Door, L("Descendre dans le caveau", "Enter the vault"));
            if (H.Room == Place.Vault)
            {
                if (!S.Tools)
                    Test(Target.Chest, 0, Chest, L("Coffre des carriers", "Miners’ chest"));
                Test(Target.Lever, 0, Lever, S.Passage ? L("Raccourci du camp", "Shortcut to camp") : L("Débloquer le passage", "Unlock the passage"));
            }
            return Resolve();
        }
        foreach (var a in S.People)
            if (!a.Away && a.Task is not (Errand.Caravan or Errand.Returning))
                Test(Target.Worker, a.Id, a.Tile, $"{a.Name} • " + (a.Wound > 0 ? L("Soigner", "Heal") : a.Hired ? Label(a.Job) : a.Task == Errand.Waiting ? L("Un lit requis", "Needs a bed") : L("En escorte", "Following you")), -30, 23, a.X, a.Y);
        foreach (var b in S.Bags)
            Test(Target.Bag, b.Id, b.Tile, L($"Ramasser • {b.Count} {Label(b.Item)}", $"Pick up • {b.Count} {Label(b.Item)}"), 130, 18);
        foreach (var (t, p) in Points)
        {
            string text = p switch
            {
                Special.Cave => L("Entrer dans la mine", "Enter the mine"),
                Special.Shack => S.AxeFound ? L("Abri vide", "Empty shelter") : L("Fouiller l’abri", "Search the shelter"),
                Special.Family => S.Family ? L("Famille secourue", "Family rescued") : L("Secourir la famille", "Rescue the family"),
                Special.Market => L("Échanger des rubis", "Trade rubies"),
                Special.Cart => S.Seeds ? L("Chariot vide", "Empty cart") : L("Fouiller le chariot", "Search the cart"),
                Special.Cache => S.Cache ? L("Stèle ouverte", "Seal broken") : S.Tools ? L("Briser le sceau", "Break the seal") : L("Il faut le pic de la mine", "Requires the pickaxe from the mine"),
                _ => S.Day == 30 && !S.Sealed ? L("Vers la source", "To the source") : S.Passage ? L("Descendre par le passage", "Enter the passage") : L("Verrouillé de l’intérieur", "Locked from inside")
            };
            Test(Target.Point, (int)p, t, text);
        }
        for (int j = Y(H.Tile) - 2; j <= Y(H.Tile) + 2; j++)
            for (int i = X(H.Tile) - 2; i <= X(H.Tile) + 2; i++)
            {
                int q = Id(i, j);
                if (q < 0)
                    continue;
                if (Nodes[q] is { Left: > 0 } n)
                    Test(Target.Resource, q, q, n.Owner != 0 && n.Owner != H.Id ? L("Déjà réservé", "Already claimed") : n.Item switch
                    {
                        Item.Wood => L("Abattre le pin", "Chop down the pine"),
                        Item.Stone => L("Extraire de la pierre", "Mine Stone"),
                        _ => L("Cueillir des baies", "Pick berries")
                    });
                if (Sites[q] is Site b)
                {
                    string label = NameOf(b.Kind);
                    if (b.Ruin)
                        label = b.Kind is Kind.Hall or Kind.Store ? L("Reconstruire avec les débris", "Rebuild from debris") : L("Récupérer les débris", "Salvage debris");
                    else if (!b.Done)
                        label += L(" • chantier", " • Under construction");
                    else if (b.Kind == Kind.Bridge)
                        label = S.Closing ? L("Annuler le levage", "Cancel bridge lift") : S.Raised ? L("Abaisser le pont", "Lower the bridge") : L("Lever le pont", "Raise the bridge");
                    else if (b.Kind == Kind.Hall)
                        label = L("Entrer • maison commune", "Enter the Town Hall");
                    else if (b.Kind == Kind.Gate)
                        label = b.Locked ? L("Déverrouiller", "Unlock") : L("Verrouiller", "Lock");
                    else if (b.Kind == Kind.Fire)
                        label = L("Foyer • cloche", "Fire • Bell");
                    Test(Target.Site, b.Id, q, label, 10);
                }
                else if (Deck(q))
                    Test(Target.Site, 0, q, L("Planifier le pont-levis", "Plan the drawbridge"));
            }
        return Resolve();
    }
    public void Start(Work action, int t)
    {
        if (H.Down > 0)
            return;
        Stop();
        if (action == Work.Harvest)
        {
            var n = Nodes[t];
            if (n == null || n.Owner != 0 || n.Left <= 0)
            {
                Say(L("Déjà réservé", "Already claimed"));
                return;
            }
            if (H.Cargo != Item.None)
            {
                Say(DeliveryTip(H));
                return;
            }
            n.Owner = H.Id;
        }
        else if (Sites[t] == null || Sites[t].Ruin)
            return;
        H.Work = action;
        H.QueuedStrike = 0;
        H.Focus = t;
        H.Dir = Facing(Px(t) - H.X, Py(t) - H.Y);
    }
    public void Use(Choice c)
    {
        if (H.Down > 0)
            return;
        if (H.Work != Work.None)
        {
            Stop();
            return;
        }
        switch (c.Type)
        {
            case Target.Seal:
                Seal(c.Id);
                break;
            case Target.Resource:
                Start(Work.Harvest, c.Tile);
                break;
            case Target.Bag:
                var bag = S.Bags.Find(b => b.Id == c.Id);
                if (bag == null)
                    return;
                if (bag.Item == Item.Ruby)
                {
                    S.Rubies += bag.Count;
                    Say(L($"+{bag.Count} rubis", $"+{bag.Count} Rubies"));
                }
                else if (H.Cargo != Item.None)
                {
                    Say(L("Les bras sont pleins", "Your hands are full"));
                    return;
                }
                else
                {
                    H.Cargo = bag.Item;
                    H.Count = bag.Count;
                }
                S.Bags.Remove(bag);
                Sound("fini");
                break;
            case Target.Site:
                if (c.Id == 0)
                {
                    PlanSite(Kind.Bridge, Bridge);
                    return;
                }
                var b = Sites[c.Tile];
                if (b == null)
                    return;
                if (b.Ruin)
                {
                    Salvage(b);
                    return;
                }
                if (!b.Live)
                {
                    Start(Work.Build, b.Tile);
                    return;
                }
                if (b.Kind == Kind.Hall)
                    Enter(Place.Hall);
                else if (b.Kind == Kind.Gate)
                    Gate(b);
                else if (b.Kind == Kind.Bridge)
                    Winch();
                else if (b.Hp < Max(b))
                    Start(Work.Repair, b.Tile);
                break;
            case Target.Point:
                Visit((Special)c.Id);
                break;
            case Target.Bed:
                if (S.Food > 0 && H.Hp < MaxLife)
                {
                    H.Hp = MaxLife;
                    S.Food--;
                    Say(L("Repos • santé rétablie", "Rested • Health restored"));
                }
                else
                    Say(S.Food == 0 ? L("Pas de vivres", "No food") : L("En pleine forme", "Full health"));
                break;
            case Target.Leave:
                if (H.Room == Place.Vault)
                {
                    H.Room = Place.Mine;
                    H.MoveTo(Door + 64);
                }
                else
                    Outside(H.Outside);
                break;
            case Target.Door:
                H.Room = Place.Vault;
                H.MoveTo(Exit - 64);
                if (!S.VaultAwake)
                {
                    S.VaultAwake = true;
                    Spawn(Role.Watcher, Id(31, 30), Place.Vault);
                    Spawn(Role.Watcher, Id(34, 30), Place.Vault);
                }
                break;
            case Target.Chest:
                if (S.Foes.Any(f => f.Room == Place.Vault && f.Hp > 0))
                {
                    Say(L("Éliminez les sentinelles", "Defeat the sentries"));
                    return;
                }
                if (!S.Tools)
                {
                    S.Tools = true;
                    S.Rubies += 3 + Pick(9, 4, 3);
                    Sound("fini");
                    Say(L("Pic et maillet • réparations doublées", "Pickaxe and mallet • Double repairs"), 5);
                }
                break;
            case Target.Lever:
                if (!S.Passage)
                {
                    S.Passage = true;
                    Say(L("Le passage du camp est ouvert", "Shortcut to camp unlocked"));
                    Sound("fini");
                }
                else
                    Outside(Id(31, 27));
                break;
            default:
                Say(L("Approchez-vous d’un objet", "Move closer to interact"));
                break;
        }
    }
    public void Visit(Special point)
    {
        switch (point)
        {
            case Special.Cave:
                Enter(Place.Mine);
                break;
            case Special.Hatch:
                if (S.Passage)
                    Enter(Place.Vault);
                else
                    Say(L("Verrouillé depuis la mine", "Locked from the mine"));
                break;
            case Special.Shack:
                if (!S.AxeFound)
                {
                    S.AxeFound = S.Axe = true;
                    S.Rubies += 2;
                    Say(L("Hache d’acier • coupe deux fois plus rapide", "Steel axe • Chop twice as fast"));
                    Sound("fini");
                }
                break;
            case Special.Cart:
                if (S.Seeds)
                    return;
                S.Seeds = true;
                S.Rubies += 2 + Pick(1, 5, 3);
                Recruit("Maël", 5, Job.Food, H.Tile, Errand.Escort);
                Say(L("Semences • +2 à la ferme. Guidez Maël au feu", "Seeds • +2 per harvest. Lead Maël to the fire"), 5);
                break;
            case Special.Family:
                if (S.Family)
                    return;
                S.Family = true;
                Recruit("Iris", 1, Job.Build, H.Tile, Errand.Escort).Carpenter = true;
                Recruit("Jo", 4, Job.Stone, Blocked(Id(51, 34)) ? H.Tile : Id(51, 34), Errand.Escort);
                Say(L("Iris et Jo vous suivent • retour au foyer", "Iris and Jo are following • Return to the fire"), 5);
                break;
            case Special.Cache:
                if (S.Cache)
                    return;
                if (!S.Tools)
                {
                    Say(L("Le pic est dans la mine au nord", "Find the pickaxe in the northern mine"));
                    return;
                }
                S.Cache = true;
                H.Hp += 30;
                S.Rubies += 4;
                Say(L("Ambre de Saule • +30 santé maximum", "Willow amber • +30 max health"), 4);
                Sound("fini");
                break;
        }
    }
    public void Buy(bool kit)
    {
        int cost = kit ? 4 : 2;
        if (S.Rubies < cost)
        {
            Say(L("Rubis insuffisants", "Not enough rubies"));
            return;
        }
        S.Rubies -= cost;
        if (kit)
        {
            S.Wood += 4;
            S.Stone += 2;
            Say(L("Matériel • +4 bois et +2 pierres", "Supplies • +4 Wood and +2 Stone"));
        }
        else
        {
            S.Food += 5;
            Say(L("Réserves • +5 vivres", "Provisions • +5 Food"));
        }
        Sound("fini");
    }
    void TraceRoom()
    {
        Trace?.Invoke($"Salle {H.Room} t={S.Tick} foyer={Hearth.Hp} groupes={S.Spawned} • " + string.Join(" ", S.Foes.Select(f => $"#{f.Id}({f.X},{f.Y},{f.Hp})")));
    }
    public void Enter(Place p)
    {
        H.Outside = H.Tile;
        H.Room = p;
        H.MoveTo(Exit - 64);
        H.Dir = 2;
        TraceRoom();
        Say(p == Place.Hall ? L("Maison commune • repos à gauche", "Town Hall • Rest on the left") : p == Place.Mine ? L("La galerie descend vers le nord", "Head north to go deeper") : L("Caveau des carriers", "Miners’ vault"), 3);
    }
    // Un verrou, une repousse ou un chantier peut avoir changé le passage en notre absence.
    int Landing(int tile) => !Blocked(tile) ? tile :
        Enumerable.Range(0, Count).Where(t => !Blocked(t) && OnSide(t) == OnSide(tile)).MinBy(t => D2(t, tile));
    void Outside(int tile)
    {
        H.Room = Place.Valley;
        H.MoveTo(Landing(tile));
        H.Dir = 0;
        TraceRoom();
    }
    void CaveEnemy(Foe f)
    {
        if (f.Room == Place.Source)
        {
            RiftFight(f);
            return;
        }
        if (H.Room != f.Room)
            return;
        if (Dist(H, f) > 17 * 17)
        {
            int x = f.X, y = f.Y;
            Advance(f, H.X, H.Y, 31);
            if (!Inside(f.Room, f.Tile))
            {
                f.X = x;
                f.Y = y;
                f.X += Math.Sign(Px(Exit) - x);
            }
        }
        else if (f.Cool == 0)
        {
            Hurt(H, 8, f);
            f.Cool = 45;
        }
    }
}
