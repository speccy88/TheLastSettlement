using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

static partial class Tests
{
    // Les essais ciblés isolent un jalon. Le parcours natif, lui, commence toujours au jour 1.
    static Valley Chapter(int day)
    {
        var v = New();
        var s = v.S;
        s.Day = day;
        s.Campaign = day > 5;
        s.Wood = 99;
        s.Stone = 99;
        s.Rubies = 8;
        v.Schedule();
        return v;
    }
    static Site Finish(Valley v, Kind k, int tile)
    {
        var b = v.PlanSite(k, tile);
        Check(b != null, $"Plan {k} refusé • {v.S.Hint}");
        v.Build(b, v.Needed(b));
        Check(b.Live, $"Inachevé • {k}");
        return b;
    }
    static void CampaignTests()
    {
        Test("Passage à la campagne, mêmes stocks, identifiants et tâches", () =>
        {
            var v = Short();
            var s = v.S;
            int wood = s.Wood, hp = v.Hearth.Hp, t = s.Tick;
            var ids = s.People.Select(a => (a.Id, a.Job)).ToArray();
            Check(v.ContinueCampaign() && s.Campaign && s.Day == 6 && s.Clock == 0, "transition");
            Check(s.Wood == wood && v.Hearth.Hp == hp && s.Tick == t && s.People.Select(a => (a.Id, a.Job)).SequenceEqual(ids), "mutation de la colonie");
            Check(!v.ContinueCampaign() && s.Day == 6, "double transition");
            Same(v, Reload(v), "reprise J6");
        });
        Test("Jour 8 • maillet, forge, trempe et affûtage", () =>
        {
            var v = Chapter(7);
            var s = v.S;
            int t = Id(32, 35);
            s.Tools = true;
            Check(v.PlanSite(Kind.Smithy, t) == null, "trop tôt");
            s.Day = 8;
            s.Tools = false;
            Check(v.PlanSite(Kind.Smithy, t) == null, "sans outils");
            s.Tools = true;
            var b = Finish(v, Kind.Smithy, t);
            int cost = rules.Buildings[Kind.Smithy].Stone;
            Check(s.Stone == 99 - cost, "coût");
            s.Rubies = 0;
            v.Forge(b, true);
            Check(!s.Tempered, "achat gratuit");
            s.Rubies = 2 * rules.ForgePrice;
            v.Forge(b, true);
            v.Forge(b, true);
            v.Forge(b, false);
            Check(v.SwordPower == rules.Sword + rules.SwordGain && s.Rubies == 0 && s.Blades && b.Active > 0, "améliorations");
            Idle(v);
            Stand(v, 26, 35);
            v.Start(Work.Harvest, Id(25, 35));
            Run(v, rules.ManualSeconds * Hz);
            Check(v.H.Count == rules.WoodYield + 1, "hache améliorée");
            v.Damage(b, 8);
            v.Repair(b, 6);
            Check(b.Hp == v.Max(b) - 6, "maillet");
            Same(v, Reload(v), "forge non persistée");
        });
        Test("Jour 12 • dérivation, scierie et meule", () =>
        {
            var v = Chapter(12);
            var s = v.S;
            Check(v.Locked(Kind.Mill) != "", "Iris absente");
            s.Trading = true;
            Check(v.Refusal(Kind.Mill, Id(32, 35)).Contains("berge"), "moulin sans eau");
            var b = Finish(v, Kind.Mill, Id(37, 42));
            Check(v.MillActive && v.Locked(Kind.Mill) != "", "moulin double");
            var a = s.People[2];
            int w = s.Wood;
            void Load(Item i, int n)
            {
                a.Cargo = i;
                a.Count = n;
                v.Deliver(a);
                v.Deliver(a);
            }
            Load(Item.Wood, 3);
            Check(s.Wood == w + 3 + rules.MillYield, "scierie");
            int food = s.Food;
            v.Divert(Mill.Flour);
            Load(Item.Food, 2);
            Check(s.Food == food + 2 + rules.MillYield, "meule");
            v.Divert(Mill.Off);
            Load(Item.Food, 2);
            Check(!v.MillActive && s.Milled == 2 * rules.MillYield, "vanne");
            v.Divert(Mill.Timber);
            v.Damage(b, 9999);
            Load(Item.Wood, 3);
            Check(!v.MillActive && s.Milled == 2 * rules.MillYield, "dérivation dans les ruines");
        });
        Test("Jours 15 à 20 • deux chefs, plan de pierre et bastion autonome", () =>
        {
            var v = Chapter(15);
            var s = v.S;
            Check(s.Waves.Sum(g => g.Roles.Count(r => r == Role.Chief)) == 2, "chefs du grand siège");
            Check(v.Locked(Kind.Keep) != "", "plan trop tôt");
            s.Day = 20;
            Check(v.Locked(Kind.Keep) != "", "sans le plan du siège");
            s.KeepPlan = true;
            v.Schedule();
            v.S.People.Clear();
            v.Enter(Place.Mine);
            var b = Finish(v, Kind.Keep, Id(32, 35));
            var stone = Finish(v, Kind.RockWall, Id(28, 37));
            Check(v.Blocked(stone.Tile) && v.Opaque(stone.Tile) && stone.Hp > rules.Buildings[Kind.Wall].Life, "rempart");
            v.Dusk();
            Run(v, rules.DuskSeconds * Hz);
            var f = v.Spawn(Role.Breaker, Id(32, 40));
            f.Stun = 500;
            Run(v, Hz);
            Check(f.Hp == f.MaxHp - rules.KeepDamage && b.Active > 0, "aucun tir autonome");
            var copy = Reload(v);
            Run(v, Hz);
            Run(copy, Hz);
            Same(v, copy, "baliste après sauvegarde");
        });
        Test("Jour 30 • escorte physique, gardiens, trois sceaux et retour", () =>
        {
            var v = Chapter(30);
            var s = v.S;
            var companion = s.People[1];
            v.Enlist(companion);
            v.Enlist(companion);
            v.Enlist(companion);
            v.Depart();
            Check(!s.Expedition, "départ à distance");
            Stand(v, 31, 27);
            v.Depart();
            Check(v.H.Room == Place.Source && s.Party.Count == 1 && s.Foes.Count == 3 && !companion.Away, "départ ou téléportation");
            v.H.MoveTo(Valley.Seals[0]);
            v.Seal(0);
            Check(s.Seals == 0, "sceau sans combat");
            v.H.MoveTo(Id(32, 31));
            Run(v, Hz * 10, new(Hit: true));
            Check(s.Foes.Count == 0 && companion.Away && s.People.Count(a => !a.Away) == 2, "répartition des gardes");
            for (int i = 0; i < 3; i++)
            {
                v.H.MoveTo(Valley.Seals[i]);
                v.Use(v.Focus());
                Check(s.Sealed == (i == 2) && s.Result == Result.Running, "victoire hâtive");
            }
            var r = Reload(v);
            Run(v, Hz * 7);
            Run(r, Hz * 7);
            Same(v, r, "retour divergent");
            Check(!companion.Away && s.Party.Count == 0 && s.Seals == 7, "compagnon perdu");
            v.Damage(v.Hearth, 999);
            Check(s.Result == Result.Lost, "victoire sans foyer");
        });
        Test("Jour 30 • le dernier siège seul ne suffit pas", () =>
        {
            var v = Chapter(30);
            var s = v.S;
            v.Dusk();
            s.Clock = v.NightStart;
            s.Spawned = s.Waves.Count;
            Run(v, Hz * 3);
            Check(s.Result == Result.Running, "victoire sans sceaux");
            s.Seals = 7;
            s.Sealed = true;
            v.Tick();
            Check(s.Result == Result.Won, "victoire refusée");
        });
    }
}
