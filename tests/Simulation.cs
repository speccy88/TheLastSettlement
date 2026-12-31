using System.Text.Json;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
static partial class Tests
{
    static readonly Rules rules = Rules.Read(Path.Combine(AppContext.BaseDirectory, "equilibre.json"));
    static int failed, passed;
    static void Check(bool ok, string why)
    {
        if (!ok)
            throw new InvalidOperationException(why);
    }
    static void Test(string title, Action run)
    {
        try
        {
            run();
            Console.WriteLine("OK  " + title);
            passed++;
        }
        catch (Exception ex) { Console.WriteLine($"ÉCHEC {title}\n{ex}"); failed++; }
    }
    static Valley New() => new(rules);
    static Valley Reload(Valley v) => new(rules, restore: JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(v.S)));
    static void Run(Valley v, int ticks, Intent input = default)
    {
        for (int i = 0; i < ticks; i++)
            v.Tick(input);
    }
    static void Idle(Valley v)
    {
        v.Bell(Order.Recall);
    }
    static void Same(Valley a, Valley b, string why) => Check(JsonSerializer.Serialize(a.S) == JsonSerializer.Serialize(b.S), why);
    static void CheckSite(Valley v, Kind kind, int t)
    {
        var b = v.PlanSite(kind, t);
        Check(b != null, $"{kind} {X(t)},{Y(t)} • {v.S.Hint}");
    }
    static void Stand(Valley v, int x, int y)
    {
        v.H.MoveTo(Id(x, y));
    }
    static void Opening(Valley v, bool tower)
    {
        if (tower)
        {
            CheckSite(v, Kind.Tower, Id(31, 35));
            for (int x = 26; x <= 31; x++)
                CheckSite(v, Kind.Wall, Id(x, 37));
            Check(v.S.Wood == 0 && v.S.Stone == 0, "coût tour + 6");
        }
        else
        {
            CheckSite(v, Kind.House, Id(32, 35));
            CheckSite(v, Kind.Gate, Id(29, 37));
            Check(v.S.Wood == 0 && v.S.Stone == 2, "coût maison + porte");
        }
        Run(v, Hz * 105);
        Check(v.S.Sites.All(b => b.Live), "chantiers non terminés");
        Check(v.Reserved(Item.Wood) == 0 && v.Reserved(Item.Stone) == 0, "solde travaux");
        if (tower)
            v.Assign(v.S.People[2], Job.Guard);
        else
        {
            v.Assign(v.S.People[1], Job.Guard);
            v.Gate(v.Sites[Id(29, 37)]);
        }
    }
    static void Main(string[] args)
    {
        if (args is ["--identite", string folder])
        {
            ExportIdentity(folder);
            return;
        }
        Test("État initial et carte déterministe", () =>
        {
            var a = New();
            var s = a.S;
            Check(s.Wood == 12 && s.Stone == 4 && s.Food == 8 && s.Rubies == 0 && a.Residents == 3 && a.Beds == 3 && a.Hearth.Hp == 300, "départ");
            Same(a, New(), "non déterministe");
            Check(!JsonSerializer.Serialize(s.Nodes).Equals(JsonSerializer.Serialize(new Valley(rules, 33).S.Nodes)), "graine sans effet");
            foreach (int seed in Enumerable.Range(1, 48))
            {
                var w = new Valley(rules, seed);
                foreach (int t in w.Points.Keys)
                    Check(w.Distance(Valley.OnSide(t) ? Id(54, 31) : Fire + 64, t + 64) < 1000, $"seuil {t} inaccessible");
            }
        });
        Test("Travail réel, réservations et restauration pendant le transport", () =>
        {
            var v = New();
            var s = v.S;
            foreach (var a in s.People)
                v.Assign(a, Job.Wood);
            Run(v, Hz * 2);
            Check(s.People.Select(a => a.Target).Distinct().Count() == 3, "réservation double");
            Run(v, Hz * 27);
            Check(s.Wood == 12, "gain avant livraison");
            int i = 0;
            while (++i < 15 * Hz && s.People.All(p => p.Cargo != Item.Wood))
                v.Tick();
            Check(s.People.Any(a => a.Cargo == Item.Wood), "aucune charge");
            var r = Reload(v);
            Run(v, Hz * 8);
            Run(r, Hz * 8);
            Same(v, r, "livraison différente au chargement");
            Check(s.Wood == 21 && s.Deliveries == 3, "crédit multiple ou absent");
            Check(s.Nodes.Count(n => n.Item == Item.Wood && n.Left == 0) == 3, "souches");
        });
        Test("Coupe manuelle, interruption, charge au sol puis dépôt", () =>
        {
            var v = New();
            Idle(v);
            Stand(v, 26, 35);
            var t = Id(25, 35);
            v.H.Dir = 1;
            Check(v.Focus().Tile == t, "cible de la coupe");
            v.Use(v.Focus());
            Run(v, Hz);
            v.Tick(new(0, -1));
            Check(v.Nodes[t].Owner == 0 && v.H.Cargo == Item.None, "annulation du travail");
            v.Start(Work.Harvest, t);
            Run(v, 3 * Hz);
            Check(v.S.Wood == 12 && v.H.Count == 3, "charge");
            v.Drop(v.H);
            Check(v.S.Bags.Count == 1, "charge au sol");
            v.H.Dir = 0;
            v.Use(v.Focus());
            Check(v.S.Bags.Count == 0 && v.H.Count == 3, "ramassage");
            Stand(v, 23, 33);
            Run(v, 30);
            v.Enter(Place.Mine);
            Run(v, 5 * Hz);
            v.H.MoveTo(Valley.Exit);
            v.Use(v.Focus());
            Check(v.H.Room == Place.Valley && v.S.Wood == 15 && v.Nodes[t].Left == 0, "retour de grotte");
        });
        Test("Annulation intégrale et partielle, pas de double débit", () =>
        {
            var v = New();
            int t = Id(31, 35);
            var b = v.PlanSite(Kind.Tower, t);
            Check(v.S.Wood == 6 && v.S.Stone == 0, "réservation");
            Check(v.PlanSite(Kind.Tower, t) == null, "superposition");
            v.Cancel(b);
            v.Cancel(b);
            Check(v.S.Wood == 12 && v.S.Stone == 4 && !v.Blocked(t), "remboursement");
            b = v.PlanSite(Kind.Tower, t);
            v.Build(b, v.Needed(b) / 2);
            v.Cancel(b);
            Check(v.S.Wood == 9 && v.S.Stone == 2, "solde après consommation");
        });
        Test("Seuils, unité, clôture avec porte et brèche", () =>
        {
            var v = New();
            Check(v.Refusal(Kind.Wall, Home + 64) != "" && v.Refusal(Kind.Wall, v.H.Tile) != "", "seuil ou corps");
            foreach (int d in new[] { 1, -1, 64 })
            {
                var b = v.PlanSite(Kind.Wall, v.H.Tile + d);
                Check(b != null, v.S.Hint);
                v.Build(b, 999);
            }
            int up = v.H.Tile - 64;
            Check(v.Refusal(Kind.Wall, up) != "", "enfermement");
            var gate = v.PlanSite(Kind.Gate, up);
            Check(gate != null, v.S.Hint);
            v.Build(gate, 999);
            Check(!v.Blocked(up) && v.Blocked(up, true), "porte alliée");
            v.Gate(gate);
            Check(v.Blocked(up), "verrou");
            int tile = v.H.Tile + 64;
            Check(!v.Clear(v.H.X, v.H.Y, v.H.X, v.H.Y + 36), "tir à travers mur");
            Run(v, 12, new(0, 1));
            Check(v.H.Tile != tile, "traversée du mur");
            v.Damage(v.Sites[tile], 500);
            Check(!v.Blocked(tile) && !v.Blocked(tile, true) && v.Clear(v.H.X, v.H.Y, v.H.X, v.H.Y + 36), "brèche");
            Run(v, 7, new(0, 1));
            Check(v.H.Tile == tile, "entrée dans la brèche");
        });
        Test("Tour vide puis archer, y compris en visée par-dessus son poste", () =>
        {
            var v = New();
            var tower = v.PlanSite(Kind.Tower, Id(31, 35));
            v.Build(tower, 999);
            var f = v.Spawn(Role.Breaker, Id(31, 40));
            f.Stun = 500;
            Run(v, 2 * Hz);
            Check(f.Hp == f.MaxHp, "tour automatique");
            v.Assign(v.S.People[1], Job.Guard);
            Run(v, 6 * Hz);
            Check(f.Hp < f.MaxHp, "archer sans tir");
        });
        Test("Maison, escorte, affectation et repas", () =>
        {
            var v = New();
            v.Visit(Special.Cart);
            Run(v, 4 * Hz);
            Check(v.S.People.Last().Task == Errand.Waiting && v.Residents == 3, "limite des lits");
            var h = v.PlanSite(Kind.House, Id(32, 35));
            v.Build(h, 9999);
            v.Tick();
            var a = v.S.People.Last();
            Check(v.Residents == 4 && a.Hired && v.Beds == 5, "lit du survivant");
            Run(v, Hz * 40);
            Check(a.Progress > 0 || a.Cargo != Item.None || v.S.Today.Food > 0, "travail");
            int food = v.S.Food;
            v.Dusk();
            Check(v.S.Food == food - 4, "repas");
            v.Assign(a, Job.Guard);
            Check(a.Job == Job.Guard, "reconversion");
        });
        Test("Pont, attente, commerce et réorientation sans perte", () =>
        {
            var v = New();
            var b = v.PlanSite(Kind.Bridge, Bridge);
            Check(b != null, v.S.Hint);
            Run(v, 40 * Hz);
            Check(v.Open && v.Reach(v.H, Id(51, 34)), "tablier");
            Stand(v, 50, 34);
            v.Visit(Special.Family);
            Stand(v, 29, 34);
            Run(v, 15 * Hz);
            Check(v.S.Trading, "charpentière absente");
            Idle(v);
            int before = v.S.Wood;
            v.Caravan();
            v.Caravan();
            Check(v.Isolated >= 1 && v.S.People.Count(a => a.Task == Errand.Caravan) == 1, "convoi");
            for (int i = 0; i < 10 * Hz && !v.Crossing; i++)
                v.Tick();
            Check(v.Crossing, "aucune traversée");
            v.Winch();
            Check(v.Open && v.S.Closing, "fermeture prématurée");
            Run(v, 25 * Hz);
            Check(!v.Open && v.S.Raised && v.S.Convoys == 1 && v.S.Wood == before + 6, $"convoi {v.S.Convoys} bois {v.S.Wood} départ {before}");
            Check(!v.Reach(v.H, Id(51, 34)), "traversée impossible");
            v.S.Day = 4;
            v.Schedule();
            int planned = v.S.Waves.Sum(g => g.Roles.Length);
            Check(v.S.Waves.All(g => g.Roles.All(r => v.Route(g, r) != "E" || r == Role.Wing)), "ordre alternatif");
            v.Dusk();
            Run(v, Hz * 68);
            Check(v.S.SpawnSerial == planned, "perte de vague");
        });
        Test("Secret, deux salles sous la mine et sortie intérieure", () =>
        {
            var v = New();
            v.Visit(Special.Cache);
            Check(!v.S.Cache, "secret prématuré");
            v.Visit(Special.Cave);
            v.H.MoveTo(Valley.Door);
            v.Use(v.Focus());
            Check(v.H.Room == Place.Vault && v.S.Foes.Count == 2, "caveau");
            v.H.MoveTo(Valley.Chest);
            v.Use(v.Focus());
            Check(!v.S.Tools, "coffre protégé");
            Run(v, 5 * Hz, new(Hit: true));
            v.Use(v.Focus());
            Check(v.S.Tools, "coffre fermé");
            v.H.MoveTo(Valley.Lever);
            v.Use(v.Focus());
            v.Use(v.Focus());
            Check(v.S.Passage && v.H.Room == Place.Valley, "sortie");
            v.Visit(Special.Cache);
            Check(v.MaxLife == 130, "secret non ouvert");
        });
        Test("Même siège et mêmes dégâts après sauvegarde et 20 s dans la mine", () =>
        {
            var v = New();
            v.Enter(Place.Mine);
            v.Dusk();
            // Des ouvriers blessés n'abattent pas le premier assaillant avant la mesure.
            foreach (var p in v.S.People)
            {
                p.Wound = 60 * Hz;
                p.Hp = 0;
            }
            Run(v, Hz * 34);
            var stored = v.S.Foes.Single();
            int start = stored.Y;
            var r = Reload(v);
            Run(v, 20 * Hz);
            Run(r, 20 * Hz);
            Check(stored.Y < start && v.S.Spawned == 2 && v.S.Foes.Any(f => f.Id == stored.Id), $"ex {stored.Id} y={start}→{stored.Y}, PV {stored.Hp} apparus={v.S.Spawned} tués={v.S.Today.Kills} foyer={v.Hearth.Hp}");
            Check(v.Hearth.Hp < 300, "siège arrêté");
            Same(v, r, "divergence après relance");
            v.H.MoveTo(Valley.Exit);
            v.Use(v.Focus());
            Check(v.H.Room == Place.Valley && v.S.Spawned == 2, "vague dupliquée");
        });
        Test("Défaite et délai de récupération du héros isolé", () =>
        {
            var v = New();
            v.S.People.Clear();
            v.H.Cargo = Item.Wood;
            v.H.Count = 3;
            v.H.Hp = 1;
            v.Spawn(Role.Claw, v.H.Tile + 1);
            v.Tick();
            Check(v.H.Down > 0, "pas de chute");
            Run(v, Hz * 9);
            Check(v.H.Hp > 0 && v.S.Bags.Count > 0, "réapparition");
            v.Enter(Place.Mine);
            v.Dusk();
            Run(v, Hz * 150);
            Check(v.S.Result == Result.Lost && v.Hearth.Hp == 0, "aucune défaite");
            var w = New();
            Check(w.Hearth.Hp == 300 && w.S.Clock == 0, "redémarrage");
        });
        Test("Logement et porte • première défense complète", () =>
        {
            var v = New();
            Opening(v, false);
            v.Bell(Order.Defend);
            Run(v, Hz * 200, new(Hit: true));
            Check(v.S.Result == Result.Morning, $"échec {v.S.Result} restants {v.S.Foes.Count}");
        });
        Test("Tour et six sections • cinq sièges consécutifs", () =>
        {
            var v = Short();
            Check(v.S.Result == Result.Five && v.S.BossSlain && v.S.TotalKills == 33 && v.Hearth.Hp > 0, "fin du jeu court");
            Check(v.S.Tick >= Hz * 1100 && v.S.Tick < Hz * 1410, "durée");
            Same(v, Reload(v), "victoire non persistée");
        });
        CampaignTests();
        RobustnessTests();
        PassageTests();
        ExperienceTests();
        Console.WriteLine($"Résultat : {passed} réussis, {failed} échecs");
        Environment.ExitCode = failed;
    }
    static Valley Short()
    {
        var v = New();
        Opening(v, true);
        for (int d = 1; d <= 5; d++)
        {
            for (int i = 0; i < Hz * 300 && v.S.Result == Result.Running; i++)
            {
                int move = d == 5 && v.NightTick >= Hz * 47 && v.NightTick < Hz * 47 + 22 ? 1 : 0;
                v.Tick(new(0, move, true));
            }
            Console.WriteLine($"  N{d} {v.S.Result}, foyer {v.Hearth.Hp}, {v.S.Today.Kills} éliminés, durée {v.S.Tick / (double)Hz:F1}s");
            if (d < 5)
            {
                Check(v.S.Result == Result.Morning, $"N{d} • {v.S.Result} {string.Join(',', v.S.Foes.Select(f => $"{f.Role}({f.X},{f.Y})"))}");
                v.Resume();
            }
        }
        return v;
    }
}
