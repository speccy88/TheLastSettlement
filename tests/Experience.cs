using System.Text.Json;
using TheLastSettlement.Colonie;
using TheLastSettlement.Rendu;
using static TheLastSettlement.Colonie.Plan;

static partial class Tests
{
    static void ExperienceTests()
    {
        Test("Les pertes et les soins ont des signes distincts et dix chiffres lisibles", () =>
        {
            var impacts = new Impacts();
            var hit = impacts.Image(Effect.Strike, 28);
            var gain = impacts.Image(Effect.Heal, 28);
            Check(hit == impacts.Image(Effect.Strike, 28), "image recréée à chaque trame");
            Check(hit.Get(1, 3) == hit.Get(2, 3) && hit.Get(2, 3) == hit.Get(3, 3)
                && hit.Get(2, 2) != hit.Get(2, 3), "moins");
            Check(gain.Get(2, 2) == gain.Get(2, 3) && gain.Get(2, 3) == gain.Get(1, 3), "plus");
            Check(Enumerable.Range(10, 10).Select(i => string.Join(",", impacts.Image(Effect.Strike, i).Data))
                .Distinct().Count() == 10, "chiffres confondus");
        });
        Test("Les nombres des deux combattants laissent l’axe libre et restent visibles au bord", () =>
        {
            var impacts = new Impacts();
            foreach (int width in new[] { 390, 428, 520 })
            {
                impacts.BeginFrame();
                var l = impacts.Position(Effect.Strike, 200, 120, 3, width, 240, 13);
                var r = impacts.Position(Effect.Hurt, 200, 120, 3, width, 240, 13);
                var l2 = impacts.Position(Effect.Strike, 200, 120, 3, width, 240, 13);
                Check(l.Value.x + 13 < 200 && r.Value.x > 200, "personnage masqué");
                Check(l2.Value.y + 8 < l.Value.y, "nombres superposés");
                Check(impacts.Position(Effect.Strike, 0, 55, 1, width, 240, 13).Value.x >= 0, "bord gauche");
                Check(impacts.Position(Effect.Hurt, width - 1, 38, 5, width, 240, 13).Value.x + 13 < width, "bord droit");
                Check(impacts.Position(Effect.Hurt, 70, 120, 19, width, 240, 13) == null, "expiration");
            }
        });
        Test("Les deux plans du premier jour se réservent pièce par pièce, se rechargent et s’annulent", () =>
        {
            foreach (var plan in new[] { FirstPlans.Defense, FirstPlans.Rescue })
            {
                var v = New();
                foreach (var item in plan)
                {
                    Check(!item.Placed(v), "déjà présent");
                    CheckSite(v, item.Kind, item.Tile);
                    Check(item.Placed(v) && v.Sites[item.Tile] is { Done: false, Progress: 0 }, "travaux anticipés");
                    Check(v.PlanSite(item.Kind, item.Tile) == null, "doublon");
                }
                v = Reload(v);
                Check(v.S.Wood == 0 && v.S.Stone == (plan == FirstPlans.Rescue ? 2 : 0), "coût du plan");
                foreach (var item in plan.Reverse())
                {
                    Check(item.Placed(v), "perdu à la reprise");
                    v.Cancel(v.Sites[item.Tile]);
                    Check(!item.Placed(v), "annulation");
                }
                Check(v.S.Tick == 0 && v.S.Wood == rules.InitialWood && v.S.Stone == rules.InitialStone, "temps et stock");
            }
        });
        Test("Le passage d’un habitant n’autorise ni collision ni placement automatique", () =>
        {
            var v = New();
            var item = FirstPlans.Defense.Single(p => p.Tile == Id(28, 37));
            Run(v, 73);
            Check(v.CrossingSite(item.Kind, item.Tile)?.Name == "Silas", "ouvrier attendu");
            Check(v.PlanSite(item.Kind, item.Tile) == null, "site occupé");
            for (int i = 0; i < 2 * Hz && v.CrossingSite(item.Kind, item.Tile) != null; i++)
                v.Tick();
            Check(!item.Placed(v) && v.S.Wood == rules.InitialWood, "confirmation requise");
            CheckSite(v, item.Kind, item.Tile);
            Check(v.S.Wood == rules.InitialWood - 1, "coût après passage");
        });
        Test("Les directions annoncées concordent avec les renforts sur les 30 journées", () =>
        {
            foreach (int seed in new[] { 731, 17, 9011 })
            {
                var v = new Valley(rules, seed);
                v.S.Wood = v.S.Stone = 99;
                Finish(v, Kind.Bridge, Bridge);
                foreach (bool raised in new[] { false, true })
                {
                    if (raised)
                        v.Winch();
                    for (int day = 1; day <= 30; day++)
                    {
                        v.S.Day = day;
                        v.Schedule();
                        foreach (bool english in new[] { true, false })
                        {
                            v.English = english;
                            string forecast = v.Forecast(day);
                            Check(forecast != "" && forecast == v.Routes(), $"directions {seed} J{day}");
                            if (day == 4)
                                Check(forecast.Contains(english ? "East" : "Est") == !raised, "accès est du briseur");
                        }
                    }
                }
                Check(v.Forecast(0) == "" && v.Forecast(31) == "", "prévision hors campagne");
            }
        });
        Test("Cliquer le sol ne sélectionne pas la personne ou le pin voisin", () =>
        {
            var v = New();
            Stand(v, 26, 35);
            v.H.Dir = 1; // Face the tree, not the berry bush immediately south.
            var w = v.S.People[2];
            w.MoveTo(v.H.Tile);
            var tree = Id(25, 35);
            Choice Point(int x, int y) => v.Focus(pointerX: x, pointerY: y);
            Check(Point(w.X, w.Y - 12).Type == Target.Worker, "portrait");
            Check(Point(Px(tree), Py(tree) - 28).Type == Target.Resource, "cime");
            Check(Point(w.X + 14, w.Y + 5).Type == Target.None && Point(w.X, w.Y - 25).Type == Target.None, "sol libre");
            Check(v.Focus(1).Tile == tree, "cible clavier");
        });
        Test("Un bâtiment à plusieurs cases n’occupe qu’une place dans le choix de la cible", () =>
        {
            var v = New();
            Stand(v, 23, 33);
            v.H.Dir = 2;
            foreach (var w in v.S.People)
                w.MoveTo(Id(30, 37));
            Check(v.Focus().Type == Target.Site && !v.Focus().Multiple, "réserve seule");
            v.S.People[0].MoveTo(v.H.Tile);
            var first = v.Focus();
            var next = v.Focus(1);
            Check(first.Multiple && next.Multiple && first.Type != next.Type && v.Focus(2) == first, "cycle des deux cibles");
        });
        Test("La parade ne se réarme pas en martelant la touche", () =>
        {
            var v = New();
            v.Tick(new(Shield: true));
            Check(v.H.ParryWindow == 6 && v.H.ParryRest == 19, "fenêtre initiale");
            v.Tick();
            v.Tick(new(Shield: true));
            Check(v.H.ParryWindow == 0 && v.H.ParryRest == 17 && v.H.Shield, "blocage seul");
            var w = Reload(v);
            Run(w, 17);
            w.Tick(new(Shield: true));
            Check(w.H.ParryWindow == 6 && w.H.ParryRest == 19, "parade suivante");
        });
        Test("Un bouclier ou une récolte désarme la frappe préparée", () =>
        {
            foreach (bool shield in new[] { false, true })
            {
                var v = New();
                Stand(v, 26, 35);
                v.H.Cool = 5;
                v.Tick(new(Pressed: true));
                if (shield)
                    v.Tick(new(Shield: true));
                else
                    v.Start(Work.Harvest, Id(25, 35));
                Run(v, 8);
                Check(v.H.Swing == 0 && v.H.Cool == 0 && v.H.QueuedStrike == 0, "frappe intempestive");
            }
        });
        Test("Une seule alarme à la tombée de la nuit puis une par vague", () =>
        {
            for (int day = 1; day <= 30; day++)
            {
                var v = New();
                v.S.Day = day;
                v.Schedule();
                int bells = 0;
                v.Audio = (cue, alert) => { if (cue == "alarme" && alert) bells++; };
                v.S.Clock = v.NightStart;
                v.Tick();
                Check(bells == 1 && v.S.Spawned == 1, $"nuit {day}, {bells} alarmes pour la première vague");
                v.Tick();
                Check(bells == 1, $"nuit {day}, alarme répétée");
                v.S.Clock = v.NightStart + v.S.Waves[1].At;
                v.Tick();
                Check(bells == 2 && v.S.Spawned == 2, $"nuit {day}, deuxième vague sans alarme");
            }
        });
        Test("Les sons simultanés de même nature ne s’additionnent pas", () =>
        {
            var v = New();
            List<string> heard = [];
            v.Audio = (cue, _) => heard.Add(cue);
            v.Sound("tir");
            v.Sound("impact");
            v.Sound("alarme", true);
            v.Sound("tir");
            v.Sound("impact");
            v.Sound("alarme", true);
            Check(heard.SequenceEqual(["tir", "impact", "alarme"]), "sons superposés ou masqués");
            v.Tick();
            heard.Clear();
            v.Sound("impact");
            v.Sound("alarme", true);
            Check(heard.SequenceEqual(["impact", "alarme"]), "pas suivant silencieux");
            v.Sound("cloche", true);
            v.Sound("cloche", true);
            Check(heard.Count == 4, "les ordres du joueur doivent rester audibles en pause");
        });
        Test("L’alerte du foyer expire même en l’absence d’assaillant", () =>
        {
            var v = New();
            v.Damage(v.Hearth, 23);
            Check(v.S.Alert == Hz * 2 && v.S.LastWarning == Fire, "alerte initiale");
            Run(v, Hz * 2 - 1);
            Check(v.S.Alert == 1 && v.Cues.Count == 0, "alerte ou effet oublié");
            v = Reload(v);
            v.Tick();
            Check(v.S.LastWarning == -1 && v.S.Alert == 0, "alerte persistante");
        });
        Test("Après un ordre de rappel, la bûche rejoint toujours le feu", () =>
        {
            var v = New();
            var a = v.S.People[0];
            v.Bell(Order.Recall);
            Check(a.Cargo == Item.Fuel && v.DropOff(a) == Fire, "livraison au mauvais lieu");
            Run(v, 6 * Hz);
            Check(a.Cargo == Item.None && v.S.Wood == rules.InitialWood, "bûche du foyer égarée");
        });
        Test("Le bilan d’annulation déduit les matériaux déjà utilisés une seule fois", () =>
        {
            var v = New();
            var b = v.PlanSite(Kind.Tower, Id(31, 35));
            v.Build(b, v.Needed(b) / 2);
            int wood = v.S.Wood + v.Reserved(Item.Wood), stone = v.S.Stone + v.Reserved(Item.Stone);
            v.Cancel(b);
            v.Cancel(b);
            Check(v.S.Wood == wood && v.S.Stone == stone && v.S.Wood + v.S.LostWood == rules.InitialWood &&
                v.S.Stone + v.S.LostStone == rules.InitialStone, "double remboursement");
        });
        Test("Rejouer le dernier jour après une défaite sans toucher au point de reprise", () =>
        {
            var v = Chapter(30);
            Finish(v, Kind.Tower, Id(31, 35));
            v.S.People[1].Cargo = Item.Food;
            v.S.People[1].Count = 2;
            v.S.Effects = 2;
            var dawn = v.DawnSnapshot();
            var snapshot = JsonSerializer.Serialize(dawn);
            v.S.Alarms = 1;
            Run(v, 90);
            v.Damage(v.Hearth, 900);
            Check(v.CanRetry(dawn), "aube absente");
            var restored = new Valley(rules, restore: v.Retry(dawn));
            Check(restored.S.Day == 30 && restored.S.Campaign && restored.S.Alarms == 1 && restored.S.Clock == 0 &&
                restored.S.People[1].Cargo == Item.Food && restored.S.Sites.Count == 4, "état restauré");
            Run(restored, 90);
            Check(JsonSerializer.Serialize(dawn) == snapshot && v.S.Result == Result.Lost, "alias du point de reprise");
            Check(!v.CanRetry(Chapter(29).DawnSnapshot()) && !v.CanRetry(null) && !restored.CanRetry(dawn), "reprise invalide");
            dawn.Seed++;
            Check(v.Retry(dawn) == null, "graine différente");
        });
        Test("Toutes les destinations ont un itinéraire praticable sur cinq graines", () =>
        {
            foreach (int seed in new[] { 731, 1, 913, 4554, 88 })
            {
                var v = new Valley(rules, seed);
                foreach (int dest in v.Points.Keys.Append(Fire).Append(Bridge).Append(Depot))
                {
                    var route = v.TrailTo(v.H.Tile, dest);
                    Check(route.Reachable && route.Steps[0] == v.H.Tile, $"départ {seed} {dest}");
                    Check(route.Steps.All(t => !v.Blocked(t)), "case bloquée");
                    for (int i = 1; i < route.Steps.Length; i++)
                        Check(Valley.Adj(route.Steps[i - 1], route.Steps[i]), "saut");
                    Check(v.Distance(route.Steps.Last(), route.Goal) <= 1, "arrivée trop loin");
                }
            }
        });
        Test("La boussole suit les deux rives et le treuil", () =>
        {
            var v = New();
            int target = Id(50, 33);
            var a = v.TrailTo(v.H.Tile, target);
            Check(a.Crossing && a.Goal == Bridge - 1, "rive ouest");
            Finish(v, Kind.Bridge, Bridge);
            var b = v.TrailTo(v.H.Tile, target);
            Check(!b.Crossing && b.Steps.Any(Deck) && b.Steps.All(t => !v.Blocked(t)), "pont");
            v.Winch();
            var c = v.TrailTo(Id(50, 34), Fire);
            Check(c.Crossing && c.Goal == Bridge + 4 && !c.Steps.Any(Deck), "rive est");
            Check(!v.TrailTo(-1, Fire).Reachable && !v.TrailTo(Fire, -1).Reachable, "hors limites");
        });
        Test("Livraison au foyer après la destruction de la réserve", () =>
        {
            var v = New();
            v.H.Count = 3;
            v.H.Cargo = Item.Wood;
            v.English = true;
            Check(v.DropOff(v.H) == Depot && v.DeliveryTip(v.H).Contains("storehouse"), "réserve");
            v.Damage(v.Sites[Depot], 999);
            Check(v.DropOff(v.H) == Fire && v.DeliveryTip(v.H).Contains("fire"), "foyer");
            v.H.MoveTo(Fire + 64);
            v.Tick();
            Check(v.H.Count == 0 && v.S.Today.Wood == 3 && v.Cues.Any(c => c.Type == Effect.Delivery), "dépôt");
        });
        Test("Les affectations identiques ne détruisent pas la récolte en cours", () =>
        {
            var v = New();
            Run(v, Hz * 12);
            var worker = v.S.People[1];
            int progress = worker.Progress, target = worker.Target;
            Check(progress > 0 && target >= 0, "travail attendu");
            v.Assign(worker, worker.Job);
            v.Bell(Order.Work);
            Check(worker.Target == target && worker.Progress == progress && v.Nodes[target].Owner == worker.Id, "réservation perdue");
        });
        Test("Une tour commandée passe avant le rapiéçage de la maison", () =>
        {
            var v = New();
            Run(v, Hz * 8);
            Check(v.S.People[0].Target == Home, "maison en entretien");
            var tower = v.PlanSite(Kind.Tower, Id(31, 35));
            Run(v, Hz * 6);
            Check(tower.Progress > 0 && v.S.People[0].Target == tower.Tile, "tour ignorée");
            v.Cancel(tower);
            Check(v.S.People[0].Target < 0 && !v.Blocked(tower.Tile), "annulation");
        });
        Test("Le garde se souvient de sa tour à la reprise, au rappel et à l’aube", () =>
        {
            var v = Chapter(8);
            var tower = Finish(v, Kind.Tower, Id(31, 35));
            var other = Finish(v, Kind.Tower, Id(27, 35));
            Check(v.PostGuard(v.S.People[2], tower) && !v.PostGuard(v.S.People[1], tower), "deux gardes");
            v.Assign(v.S.People[1], Job.Guard);
            v.Bell(Order.Recall);
            v = Reload(v);
            v.S.Result = Result.Morning;
            v.Resume();
            Run(v, 7 * Hz);
            Worker a = v.S.People[2];
            Check(v.Posted(a) && a.Tower == tower.Id && v.S.People[1].Tower == other.Id, "poste oublié");
            v.Damage(v.Sites[tower.Tile], 999);
            Check(a.AssignedTower == 0 && !v.Posted(a), "tour fantôme");
        });
        Test("Parade de face puis contre-attaque et délai de récupération", () =>
        {
            var v = New();
            Idle(v);
            v.H.Dir = 3;
            var f = v.Spawn(Role.Claw, v.H.Tile + 1);
            v.Tick(new(Shield: true));
            Check(f.Stun >= 20 && v.H.Hp == v.MaxLife && v.Cues.Any(c => c.Type == Effect.Parry), "parade");
            var w = Reload(v);
            v.Tick(new(Hit: true));
            w.Tick(new(Hit: true));
            Same(v, w, "contre-attaque à la reprise");
            Check(f.Hp <= f.MaxHp - rules.Sword - 12, "bonus de riposte");
        });
        Test("Bouclier maintenu et mouvement diagonal", () =>
        {
            var v = New();
            v.H.Dir = 3;
            Run(v, 8, new(Shield: true));
            var foe = v.Spawn(Role.Claw, v.H.Tile + 1);
            v.Tick(new(Shield: true));
            Check(v.H.Hp == v.MaxLife - 2 && foe.Stun == 0, "blocage après délai");
            v.S.Foes.Clear();
            v.H.MoveTo(Id(30, 39));
            int x = v.H.X, y = v.H.Y;
            Run(v, Hz, new(1, 1, Shield: true));
            Check(Sq(v.H.X - x, v.H.Y - y) is >= 1300 and <= 1521, "vitesse diagonale");
        });
        Test("Une frappe légèrement anticipée n’est pas perdue ni répétée", () =>
        {
            var v = New();
            v.H.Cool = 5;
            v.Tick(new(Pressed: true));
            Check(v.H.QueuedStrike == 4 && v.H.Swing == 0, "mémoire de frappe");
            var w = Reload(v);
            Run(v, 4);
            Run(w, 4);
            Same(v, w, "frappe après reprise");
            Check(v.H.Swing == 10 && v.H.QueuedStrike == 0, "coup manquant");
            Run(v, 16);
            Check(v.H.Swing == 0 && v.H.Cool == 0, "deuxième coup involontaire");
        });
        Test("Le chef suit sa ligne annoncée et s’arrête contre le bois", () =>
        {
            var v = Chapter(5);
            Idle(v);
            var wall = Finish(v, Kind.Wall, Id(29, 37));
            var f = v.Spawn(Role.Chief, Id(29, 39));
            f.Rage = 0;
            v.Tick();
            var (x, y) = v.RushEnd(f);
            Check(f.Warning == Valley.TellTicks && At(x, y) == wall.Tile, "signal trop long");
            Run(v, Valley.TellTicks + 2);
            var w = Reload(v);
            Run(w, 15);
            Run(v, 15);
            Same(w, v, "charge après reprise");
            Check(wall.Hp == v.Max(wall) - 30 && f.Stun > 0 && f.Y > y && v.H.Hp == v.MaxLife, "impact contre la palissade");
        });
        Test("Textes en anglais, conseils éphémères et sauvegardes bilingues", () =>
        {
            var v = New();
            v.English = true;
            Check(v.NameOf(Kind.Tower) == "Watchtower" && v.Label(Job.Guard) == "Guard", "menu anglais");
            Check(rules.Buildings.Values.All(b => !string.IsNullOrWhiteSpace(b.EnglishName)) &&
                rules.Enemies.Values.All(b => !string.IsNullOrWhiteSpace(b.EnglishName)) &&
                rules.Campaign.Values.All(c => !string.IsNullOrWhiteSpace(c.EnglishName)), "traduction manquante");
            v.S.Wood = 0;
            v.S.Stone = 2;
            Check(v.Shortfall(rules.Buildings[Kind.Tower]) == "Need 6 wood and 2 stone", "déficit");
            Check(v.Materials(1, 0) == "1 wood" && v.Materials(0, 3) == "3 stone", "remboursement d’une seule ressource");
            v.Say("A new day");
            var w = Reload(v);
            Check(w.S.HintEnglish && !w.English && w.Label(Job.Guard) == "Garde", "langue dans la sauvegarde");
            Check(w.Cues.Count == 0, "effet chargé deux fois");
        });
    }
}
