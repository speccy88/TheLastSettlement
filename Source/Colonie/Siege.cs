using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement.Colonie;

public sealed partial class Valley
{
    public void Schedule()
    {
        S.Waves.Clear();
        S.Spawned = 0;
        S.SpawnSerial = 0;
        S.BossSlain = false;
        S.Waves.AddRange(RaidFor(S.Day));
    }
    IEnumerable<Group> RaidFor(int day)
    {
        foreach (string raw in day <= 5 ? Rules.Nights[day - 1] : Rules.Campaign[day].Waves)
        {
            var a = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string side = a[1];
            if (day > 1 && S.Seed != 731 && side != "E" && Pick(day, 17, 2) == 1)
                side = side == "S" ? "W" : "S";
            yield return new(int.Parse(a[0]) * Hz, side, a.Skip(2).Select(Enum.Parse<Role>).ToArray());
        }
    }
    string Route(Group g, Role r, int day) => g.Side == "E" && r != Role.Wing && !Open ? (day % 2 == 0 ? "S" : "W") : g.Side;
    public string Forecast(int day) => day is < 1 or > 30 ? "" :
        string.Join(" + ", RaidFor(day).SelectMany(g => g.Roles.Select(r => Side(Route(g, r, day)))).Distinct());
    public string Route(Group g, Role r) => Route(g, r, S.Day);
    public string Routes() => string.Join(" + ", S.Waves.Skip(S.Spawned).SelectMany(g => g.Roles.Select(r => Side(Route(g, r)))).Distinct());
    void Redirect()
    {
        if (!Open && S.Waves.Skip(S.Spawned).Any(g => g.Side == "E" && g.Roles.Any(r => r != Role.Wing)))
            Say(L($"Pont fermé • assaut terrestre dévié vers le {(S.Day % 2 == 0 ? "sud" : "bois ouest")}", $"Bridge raised • Raiders rerouted to the {(S.Day % 2 == 0 ? "south" : "western woods")}"), 5);
    }
    public void Dusk()
    {
        if (Phase != Phase.Day || S.Result != Result.Running)
            return;
        S.Clock = Rules.DaySeconds * Hz;
        Supper();
        Redirect();
    }
    public void Resume()
    {
        if (S.Result != Result.Morning)
            return;
        S.Result = Result.Running;
        S.Day++;
        S.Clock = 0;
        S.Supper = false;
        S.LastWarning = -1;
        S.Alert = 0;
        S.Today = new();
        if (S.Day > 5)
            S.Campaign = true;
        H.Hp = H.Down > 0 ? 0 : Math.Min(MaxLife, H.Hp + 40);
        S.Order = Order.Work;
        foreach (var a in S.People)
        {
            Release(a);
            if (a.Wound == 0)
                a.Hp = 60;
        }
        Schedule();
        Caravan();
        Say(L($"Jour {S.Day} • ", $"Day {S.Day} • ") + (S.Campaign ? ChapterName : L("les travaux reprennent", "Work resumes")), 5);
    }
    void Wave()
    {
        bool nightfall = NightTick == 0;
        int previous = S.Spawned;
        if (nightfall)
        {
            Say(L("La cloche sonne • défendez le foyer !", "The bell rings • Defend the fire!"), 4);
            S.Alert = Hz * 4;
        }
        while (S.Spawned < S.Waves.Count && S.Waves[S.Spawned].At <= NightTick)
        {
            var wave = S.Waves[S.Spawned++];
            var directions = new HashSet<string>();
            foreach (Role r in wave.Roles)
            {
                var side = Route(wave, r);
                directions.Add(Side(side));
                int offset = (S.SpawnSerial++ % 3) - 1;
                int t = side switch
                {
                    "S" => Id(29 + offset, 63),
                    "E" => Id(63, 34 + offset),
                    "W" => Id(0, 35 + offset),
                    _ => Id(27 + offset, 0)
                };
                Spawn(r, t);
            }
            Say(L($"Assaut {S.Spawned}/{S.Waves.Count} • ", $"Wave {S.Spawned}/{S.Waves.Count} • ") + string.Join(" + ", directions), 3);
            S.Alert = Hz * 3;
        }
        // The first wave usually arrives on the very tick that starts the night.
        if (nightfall || S.Spawned != previous)
            Sound("alarme", true);
    }
    public Foe Spawn(Role r, int t, Place room = Place.Valley)
    {
        var cfg = Rules.Enemies[r == Role.Watcher ? Role.Claw : r];
        int hp = cfg.Life;
        var f = new Foe { Id = NewId(), Role = r, MaxHp = hp, Hp = hp, Room = room, Rage = 65 };
        f.MoveTo(t);
        S.Foes.Add(f);
        Trace?.Invoke($"N{S.Day} {S.Clock / Hz}s {r} #{f.Id} ({X(t)},{Y(t)})");
        return f;
    }
    void Dawn()
    {
        S.Today.Damaged = S.Sites.Count(b => !b.Ruin && b.Done && b.Hp < Max(b));
        if (S.Day == 15)
            S.KeepPlan = true;
        S.Result = S.Day switch
        {
            5 => Result.Five,
            30 => Result.Won,
            _ => Result.Morning
        };
        Sound("aube", true);
        S.HintLife = 0;
        Trace?.Invoke($"Aube N{S.Day} {S.Result}, foyer {Hearth.Hp}, éliminés {S.Today.Kills}");
    }
    public void Tick(Intent input = default)
    {
        if (S.Result != Result.Running)
            return;
        S.Tick++;
        while (Cues.Count > 0 && S.Tick - Cues[0].Tick >= Hz)
            Cues.RemoveAt(0);
        if (S.HintLife > 0)
            S.HintLife--;
        if (S.Alert > 0 && --S.Alert == 0)
            S.LastWarning = -1;
        if (Phase != Phase.Day && !S.Supper)
        {
            Supper();
            Redirect();
        }
        if (Phase == Phase.Night)
            Wave();
        HeroStep(input);
        Civilians();
        if (S.Campaign)
            Industry();
        foreach (var f in S.Foes)
            if (f.Hp > 0)
                EnemyStep(f);
        for (int i = S.Shots.Count - 1; i >= 0; i--)
            Projectile(S.Shots[i]);
        S.Foes.RemoveAll(f => f.Hp <= 0);
        BridgeStep();
        if (S.Result != Result.Running)
            return;
        if (Phase == Phase.Night && S.Spawned == S.Waves.Count &&
            S.Foes.All(f => f.Room != Place.Valley) && !S.Shots.Any(s => !s.Ally) && (S.Day != 5 || S.BossSlain) && (S.Day != 30 || S.Sealed))
            Dawn();
        else
            S.Clock++;
    }
    public Foe Nearest(Body a, int range, bool clear = true)
    {
        Foe result = null;
        int d = range * range + 1;
        foreach (var foe in S.Foes)
        {
            if (foe.Hp <= 0 || foe.Detour > 0 || foe.Room != (a == H ? H.Room : Place.Valley))
                continue;
            int k = Dist(a, foe);
            if (k >= d || clear && !Clear(a.X, a.Y, foe.X, foe.Y))
                continue;
            result = foe;
            d = k;
        }
        return result;
    }
    void Guard(Worker a)
    {
        if (a.Tower == 0)
        {
            var tower = S.Sites.Where(b => b.Kind == Kind.Tower && b.Live && (a.AssignedTower == 0 || a.AssignedTower == b.Id) &&
                !S.People.Any(p => p != a && (p.Tower == b.Id || p.AssignedTower == b.Id)) && Reach(a, b.Tile))
                .MinBy(b => Dist(a, b.Tile));
            if (tower != null)
            {
                a.Tower = tower.Id;
                a.Target = tower.Tile;
            }
        }
        if (a.Tower == 0)
        {
            Defend(a, true);
            return;
        }
        if (Sites[a.Target] is not { Live: true, Kind: Kind.Tower } || !Reach(a, a.Target))
        {
            Release(a);
            return;
        }
        if (!Travel(a, a.Target, 46))
            return;
        a.Walk = 0;
        var foe = S.Foes.Where(f => f.Room == Place.Valley && f.Detour == 0 && f.Hp > 0 &&
            Dist(a, f) <= Rules.TowerRange * Rules.TowerRange && Clear(a.X, a.Y, f.X, f.Y, a.Target))
            .MinBy(f => Dist(a, f));
        if (foe == null)
            return;
        a.Dir = Facing(foe.X - a.X, foe.Y - a.Y);
        if (a.Cool > 0)
            return;
        Shoot(a, foe, Rules.TowerDamage, true);
        a.Cool = Rules.TowerInterval * 100 / Readiness(a);
    }
    public bool Posted(Worker a) => a.Tower != 0 && a.Target >= 0 && Distance(a.Tile, a.Target) == 1 && a.Walk == 0;
    void Melee(Worker a, int power)
    {
        var enemy = Nearest(a, 23);
        if (enemy == null || a.Cool > 0)
            return;
        a.Dir = Facing(enemy.X - a.X, enemy.Y - a.Y);
        a.Swing = 9;
        a.Cool = 3200 / Readiness(a);
        Hit(enemy, power);
    }
    void Defend(Worker a, bool guard)
    {
        var f = Nearest(a, guard ? 135 : 74, false);
        if (f != null)
        {
            if (Dist(a, f) > 21 * 21)
            {
                Travel(a, f.Tile, 49);
                return;
            }
            a.Walk = 0;
            Melee(a, guard ? 14 : 7);
        }
        else
        {
            int t = Id(28 + a.Id % 3, 33 + a.Id % 2);
            if (!Reach(a, Fire))
            {
                Shelter(a);
                return;
            }
            if (Blocked(t) || !Reach(a, t))
                t = Fire;
            if (Dist(a, t) >= 12 * 12)
                Travel(a, t, 42);
            else
                a.Walk = 0;
        }
    }
    void Hit(Foe f, int power)
    {
        if (f.Hp <= 0)
            return;
        Pulse(Effect.Strike, f, Math.Min(f.Hp, power));
        f.Hp -= power;
        f.Flash = 6;
        if (f.Hp > 0)
            return;
        if (f.Role == Role.Chief && f.Room == Place.Valley)
            S.BossSlain = true;
        S.TotalKills++;
        S.Today.Kills++;
        if (f.Room == Place.Valley && (!Water(f.Tile) || Deck(f.Tile)) && Pick(f.Id, S.Day, 3) == 0)
        {
            int i = S.Bags.FindIndex(b => b.Item == Item.Ruby && D2(f.Tile, b.Tile) <= 18 * 18);
            if (i < 0)
                S.Bags.Add(new(NewId(), f.Tile, Item.Ruby, 1));
            else
                S.Bags[i] = S.Bags[i] with
                {
                    Count = S.Bags[i].Count + 1
                };
        }
        Sound("impact");
    }
    void Hurt(Body a, int power, Foe attacker = null)
    {
        if (a.Flash > 0 || a.Hp <= 0)
            return;
        if (a == H && attacker != null && H.Shield && H.ParryWindow > 0 && H.Dir == Facing(attacker.X - H.X, attacker.Y - H.Y))
        {
            attacker.Stun = Math.Max(24, attacker.Stun);
            H.ParryWindow = 0;
            H.Flash = 5;
            Say(L("Parade ! Contre-attaquez.", "Parried! Strike back."), 1);
            Sound("parade");
            Pulse(Effect.Parry, H);
            return;
        }
        if (a == H && H.Shield)
        {
            power = Math.Max(1, power / 5);
            Sound("bouclier");
        }
        Pulse(Effect.Hurt, a, Math.Min(a.Hp, power));
        a.Hp = Math.Max(0, a.Hp - power);
        a.Flash = 12;
        if (a == H)
        {
            Stop();
            Sound("impact");
        }
        if (a.Hp > 0)
            return;
        if (a == H)
        {
            H.Down = 8 * Hz;
            H.Shield = false;
            H.ParryWindow = H.ParryRest = H.QueuedStrike = 0;
            H.Swing = 0;
            Say(L("À terre • le siège continue", "You’re down • The siege continues"), 4);
            return;
        }
        var p = (Worker)a;
        if (!p.Away)
            Drop(p);
        Release(p);
        S.Today.Wounds++;
        p.Wound = 22 * Hz;
        if (p.Task == Errand.Caravan)
            p.Task = Errand.Returning;
        Say(L($"{p.Name} est blessé", $"{DisplayName(p)} is wounded"), 2);
    }
    void Shoot(Body a, Body target, int power, bool friend)
    {
        S.Shots.Add(new()
        {
            X = a.X,
            Y = a.Y,
            OriginX = a.X,
            OriginY = a.Y,
            EndX = target.X,
            EndY = target.Y,
            Power = power,
            Source = a.Id,
            Ally = friend,
            Platform = a is Worker archer ? archer.Tower : 0
        });
        if (Dist(H, a) < 230 * 230)
            Sound("tir");
    }
    void Projectile(Arrow s)
    {
        for (int j = 0; j < 4; j++)
        {
            int dx = s.EndX - s.OriginX, dy = s.EndY - s.OriginY;
            int length = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (++s.Moved > length)
            {
                S.Shots.Remove(s);
                return;
            }
            s.X = s.OriginX + dx * s.Moved / length;
            s.Y = s.OriginY + dy * s.Moved / length;
            int t = At(s.X, s.Y);
            if (t < 0 || Opaque(t) && Sites[t]?.Id != s.Platform)
            {
                if (t >= 0 && !s.Ally && Sites[t] != null)
                    Damage(Sites[t], s.Power);
                S.Shots.Remove(s);
                return;
            }
            if (s.Ally)
            {
                foreach (var f in S.Foes)
                    if (f.Room == Place.Valley && f.Detour == 0 && f.Hp > 0 && Sq(f.X - s.X, f.Y - s.Y) < 9 * 9)
                    {
                        Hit(f, s.Power);
                        S.Shots.Remove(s);
                        return;
                    }
            }
            else
            {
                if (H.Room == Place.Valley && H.Hp > 0 && Sq(H.X - s.X, H.Y - s.Y) < 9 * 9)
                {
                    Hurt(H, s.Power);
                    S.Shots.Remove(s);
                    return;
                }
                foreach (var a in S.People)
                    if (!a.Away && a.Hp > 0 && Sq(a.X - s.X, a.Y - s.Y) < 9 * 9)
                    {
                        Hurt(a, s.Power);
                        S.Shots.Remove(s);
                        return;
                    }
                if (Sites[t] is { Live: true, Kind: Kind.Fire } b)
                {
                    Damage(b, s.Power);
                    S.Shots.Remove(s);
                    return;
                }
            }

        }
    }
    void EnemyStep(Foe f)
    {
        if (f.Flash > 0)
            f.Flash--;
        if (f.Cool > 0)
            f.Cool--;
        if (f.Stun > 0)
        {
            f.Stun--;
            return;
        }
        if (f.Room != Place.Valley)
        {
            CaveEnemy(f);
            return;
        }
        var r = f.Role;
        var cfg = Rules.Enemies[r];
        bool breaker = r == Role.Breaker;
        // Un groupe déjà entré à l'est repart par le bord. Son identité, ses dégâts et le
        // délai du détour sont persistés, indépendamment du calendrier des renforts.
        if (f.Detour > 0)
        {
            if (--f.Detour == 0)
            {
                f.MoveTo(Id(29, 63));
                Say(L("Les retardataires débouchent au sud", "Stragglers arriving from the south"));
            }
            return;
        }
        if (!Open && !f.Flying && OnSide(f.Tile))
        {
            int edge = Id(63, 34);
            // Le retour au bord peut lui aussi traverser une enceinte édifiée sur la rive est.
            int retreat = f.Next >= 0 ? f.Next : StepToward(f, edge, true, breaker);
            if (Breach(f, retreat, cfg))
                return;
            if (Travel(f, edge, cfg.Speed, true, breaker))
            {
                f.Detour = 6 * Hz;
                Say(L("Détour des assaillants vers le sud", "Raiders rerouted south"), 4);
            }
            return;
        }
        int target = r == Role.Raider ? StoreAt : Fire;
        if (breaker)
        {
            var nearest = S.Sites.Where(b => !b.Ruin && b.Kind is Kind.Wall or Kind.Gate or Kind.Tower or Kind.Keep or Kind.RockWall &&
                (Open || OnSide(f.Tile) == OnSide(b.Tile))).MinBy(b => Dist(f, b.Tile));
            if (nearest != null)
                target = nearest.Tile;
        }
        if (r == Role.Chief && Charge(f))
            return;
        Body victim = null;
        int range = r == Role.Bow ? 98 : r == Role.Wing ? 65 : r == Role.Chief ? 22 : 26;
        if (H.Room == Place.Valley && H.Hp > 0 && Dist(f, H) <= range * range && Clear(f.X, f.Y, H.X, H.Y))
            victim = H;
        else
            foreach (var a in S.People)
                if (!a.Away && a.Wound == 0 && Dist(f, a) <= range * range && !Posted(a) && Clear(f.X, f.Y, a.X, a.Y))
                {
                    victim = a;
                    break;
                }
        if (victim != null)
        {
            f.Aim = victim.Id;
            if (r == Role.Bow || Dist(f, victim) <= 19 * 19)
            {
                f.Walk = 0;
                f.Dir = Facing(victim.X - f.X, victim.Y - f.Y);
                if (f.Cool == 0)
                {
                    if (r == Role.Bow)
                        Shoot(f, victim, cfg.Damage, false);
                    else
                        Hurt(victim, cfg.Damage, f);
                    f.Cool = cfg.Period;
                }
                return;
            }
            if (f.Flying)
            {
                Advance(f, victim.X, victim.Y, cfg.Speed);
                return;
            }
        }
        f.Aim = Sites[target]?.Id ?? 0;
        if (f.Flying)
        {
            if (Dist(f, target) > 16 * 16)
                Advance(f, Px(target), Py(target), cfg.Speed);
            else
                Strike(f, Sites[target], cfg);
            return;
        }
        if (r == Role.Bow && Dist(f, Fire) < 96 * 96 && Clear(f.X, f.Y, Px(Fire), Py(Fire)))
        {
            f.Walk = 0;
            f.Dir = Facing(Px(Fire) - f.X, Py(Fire) - f.Y);
            if (f.Cool <= 0)
            {
                var center = new Body();
                center.MoveTo(Fire);
                Shoot(f, center, cfg.Damage, false);
                f.Cool = cfg.Period;
            }
            return;
        }
        int next = f.Next >= 0 ? f.Next : StepToward(f, target, true, breaker);
        if (Breach(f, next, cfg))
            return;
        if (next < 0 && Dist(f, target) < 30 * 30)
        {
            Strike(f, Sites[target], cfg);
            return;
        }
        Travel(f, target, cfg.Speed, true, breaker);
    }
    bool Breach(Foe f, int next, Creature cfg)
    {
        if (next < 0 || !Blocked(next, true) || Sites[next] is not Site block)
            return false;
        f.Aim = block.Id;
        Strike(f, block, cfg);
        return true;
    }
    void Strike(Foe f, Site b, Creature cfg)
    {
        if (b == null)
            return;
        f.Walk = 0;
        f.Dir = Facing(Px(b.Tile) - f.X, Py(b.Tile) - f.Y);
        if (f.Cool > 0)
            return;
        Damage(b, f.Role == Role.Breaker && b.Kind is Kind.Wall or Kind.Gate or Kind.Tower or Kind.Keep or Kind.RockWall ? cfg.Damage * 3 : cfg.Damage);
        if (b.Kind == Kind.Fire)
            S.LastWarning = f.Tile;
        f.Cool = cfg.Period;
    }
}
