using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

static partial class Tests
{
    static void RobustnessTests()
    {
        Test("Sélection d’une cible voisine malgré un habitant devant le joueur", () =>
        {
            var v = New();
            Stand(v, 26, 35);
            v.H.Dir = 1;
            var worker = v.S.People[2];
            worker.MoveTo(v.H.Tile);
            Check(v.Focus().Type == Target.Worker, "priorité de proximité");
            Check(v.Focus(1).Tile == Id(25, 35) && v.Focus(1).Type == Target.Resource, "accès à la cible suivante");
            Check(v.Focus(3) == v.Focus(), "tour complet des cibles");
        });
        Test("Crépuscule anticipé, pénurie, cueillette manuelle et commerce", () =>
        {
            var v = New();
            Idle(v);
            var s = v.S;
            var a = s.People[2];
            a.RationDebt = 1;
            s.Food = 0;
            int rate = v.Productivity(a), before = s.Tick;
            v.Dusk();
            v.Dusk();
            Check(s.Tick == before && s.Wood == 12 && s.Stone == 4 && s.Today.Missing == 3 && v.Productivity(a) < rate, "saut ou faim");
            Stand(v, 26, 35);
            v.Start(Work.Harvest, Id(26, 36));
            Run(v, Hz * rules.ManualSeconds);
            Check(v.H.Cargo == Item.Food && s.Food == 0, "cueillette à jeun");
            Stand(v, 23, 33);
            v.Tick();
            Check(s.Food == rules.FoodYield, "dépôt");
            s.Rubies = 6;
            v.Buy(false);
            v.Buy(true);
            v.Buy(false);
            Check(s.Food == rules.FoodYield + 5 && s.Rubies == 0 && s.Wood == 16 && s.Stone == 6, "échange");
            s.Result = Result.Morning;
            v.Resume();
            v.Dusk();
            Check(s.Today.Meals == 3 && v.Productivity(a) == 100, "rétablissement");
        });
        Test("Chantier détruit, débris, reconstruction de la réserve", () =>
        {
            var v = New();
            var s = v.S;
            var b = v.PlanSite(Kind.Gate, Id(30, 34));
            Check(b != null, s.Hint);
            v.Damage(b, 99);
            Check(s.Wood == 12, "solde de chantier perdu");
            v.Salvage(b);
            Check(v.H.Count == 0 && !v.Blocked(b.Tile), "bois créé ou débris bloquants");
            var wall = Finish(v, Kind.Wall, Id(30, 34));
            v.Damage(wall, 500);
            v.Salvage(wall);
            Check(v.H.Count == 1, "pieux perdus");
            v.Drop(v.H);
            var store = v.Sites[Depot];
            v.Damage(store, 500);
            Check(v.StoreAt == Fire && s.Wood == 5, "pillage");
            v.Salvage(store);
            v.Cancel(store);
            Check(v.Sites[Depot] == store && !store.Done, "disparition de la réserve");
            v.Build(store, v.Needed(store));
            Check(v.StoreAt == Depot, "réserve perdue");
        });
        Test("Treuil à mi-course, détour d’une créature isolée et vol libre", () =>
        {
            var v = New();
            Idle(v);
            Finish(v, Kind.Bridge, Bridge);
            var u = v.Spawn(Role.Claw, Id(63, 34));
            u.Hp -= 4;
            int id = u.Id;
            var wing = v.Spawn(Role.Wing, Id(46, 35));
            int x = wing.X;
            v.Winch();
            Run(v, 12);
            Check(v.S.Lift == 12 && !v.Open && u.Detour > 0, "treuil ou réorientation");
            var r = Reload(v);
            Run(v, 6 * Hz);
            Run(r, 6 * Hz);
            Same(v, r, "levage divergent");
            Check(u.Id == id && u.Hp == u.MaxHp - 4 && u.Detour == 0 && Y(u.Tile) >= 62 && !Valley.OnSide(u.Tile), "perte ou duplication");
            Check(wing.X < x - 8 * 16 && wing.Detour == 0, "vol bloqué");
            v.Winch();
            Run(v, Valley.LiftSteps - 1);
            Check(!v.Open, "traversée pendant la descente");
            v.Tick();
            Check(v.Open && v.Reach(v.H, Id(51, 34)), "réouverture");
        });
        Test("Bouclier et remise sur pied sans perte de charge", () =>
        {
            var v = New();
            Idle(v);
            var f = v.Spawn(Role.Claw, v.H.Tile + 1);
            v.Tick(new(Shield: true));
            Check(v.H.Hp == rules.HeroLife - 2, "bouclier");
            v.H.Flash = 0;
            v.H.Hp = 1;
            f.Cool = 0;
            v.H.Count = 3;
            v.H.Cargo = Item.Wood;
            v.Tick();
            Check(v.H.Down > 0, "chute");
            v.S.Foes.Clear();
            v.S.People[0].MoveTo(v.H.Tile);
            Run(v, 3 * Hz);
            Check(v.H.Down == 0 && v.H.Hp > 0 && v.H.Count == 3, "secours");
        });
        Test("Version inconnue refusée sans réinitialisation", () =>
        {
            var v = New();
            v.S.Version = 99;
            bool refused = false;
            try
            {
                Reload(v);
            }
            catch (InvalidDataException) { refused = true; }
            Check(refused && v.S.Version == 99, "version de sauvegarde");
        });
    }
}
