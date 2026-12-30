using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

static partial class Tests
{
    static void PassageTests()
    {
        Test("Cloche sur deux rives et convoi en attente après relance", () =>
        {
            var v = Chapter(7);
            Idle(v);
            Finish(v, Kind.Bridge, Bridge);
            v.S.Trading = true;
            v.Caravan();
            var worker = v.S.People[1];
            worker.MoveTo(Id(48, 34));
            int wood = v.S.Wood;
            Check(v.Isolated == 2, "compte avant levage");
            v.Winch();
            v.Bell(Order.Recall);
            Run(v, 8 * Hz);
            Check(v.Isolated == 2 && Valley.OnSide(worker.Tile) && v.S.Convoys == 0 && v.S.Wood == wood, "rappel instantané");
            var restored = Reload(v);
            v.Winch();
            restored.Winch();
            Run(v, 30 * Hz);
            Run(restored, 30 * Hz);
            Same(v, restored, "reprise du convoi en attente");
            Check(!Valley.OnSide(worker.Tile) && v.Isolated == 0 && v.S.Convoys == 1 && v.S.Wood == wood + 6, "retour et livraison");
        });
        Test("Le treuil attend les deux pieds sur la berge", () =>
        {
            var v = New();
            Idle(v);
            Finish(v, Kind.Bridge, Bridge);
            v.H.X = Px(Bridge) - 9;
            v.H.Y = Py(Bridge);
            Check(v.Walkable(v.H.X, v.H.Y) && !Deck(v.H.Tile), "condition de départ");
            v.Winch();
            Check(v.Open && v.S.Closing, "tablier levé sous le pied");
            Run(v, 4, new(-1, 0));
            Check(!v.Open && v.S.Raised && v.Walkable(v.H.X, v.H.Y) && v.H.X < Px(Bridge) - 15, "rive inaccessible");
        });
        Test("Chantier à la sortie du hameau, convoi et escorte libres", () =>
        {
            var v = Chapter(7);
            Idle(v);
            Finish(v, Kind.Bridge, Bridge);
            Finish(v, Kind.Wall, Id(53, 32));
            Finish(v, Kind.Wall, Id(51, 34));
            v.S.Trading = true;
            v.Caravan();
            Stand(v, 50, 34);
            v.Visit(Special.Family);
            Check(v.S.People.All(a => !v.Blocked(a.Tile)), "apparition au milieu des pieux");
            Stand(v, 29, 34);
            Run(v, Hz * 24);
            Check(v.S.Convoys == 1 && v.S.Today.Saved == 2, "convoi ou escorte bloqué");
        });
        Test("Pont relevé, brèche dans une enceinte à l’est puis retour par le sud", () =>
        {
            var v = Chapter(4);
            Idle(v);
            Finish(v, Kind.Bridge, Bridge);
            int t = Id(47, 34);
            var f = v.Spawn(Role.Claw, t);
            int id = f.Id;
            foreach (int d in new[] { -1, 64, -64 })
                Finish(v, Kind.Wall, t + d);
            var gate = Finish(v, Kind.Gate, t + 1);
            v.Gate(gate);
            v.Winch();
            Run(v, 3 * Hz);
            Check(v.S.Sites.Any(b => b.Kind is Kind.Wall or Kind.Gate && b.Hp < v.Max(b)), "assaillant bloqué devant la clôture");
            var w = Reload(v);
            Run(v, 40 * Hz);
            Run(w, 40 * Hz);
            Check(v.S.Sites.Any(b => b.Ruin) && f.Id == id && !Valley.OnSide(f.Tile) && f.Detour == 0, "détour interrompu");
            Same(v, w, "détour divergent après relance");
        });
        Test("Une repousse ne condamne pas le seuil d’une nouvelle tour", () =>
        {
            var v = New();
            Idle(v);
            var n = v.Nodes[Id(26, 36)];
            n.Left = 0;
            n.Regrow = 3;
            v.Changed();
            var tower = Finish(v, Kind.Tower, n.Tile - 64);
            Run(v, 4);
            Check(n.Left == 0 && !v.Blocked(n.Tile) && n.Regrow > 0, "entrée envahie par un buisson");
            v.Damage(tower, 1000);
            Run(v, Hz * 11);
            Check(n.Left == 1 && v.Blocked(n.Tile), "repousse après destruction");
        });
        Test("Retour après une chute si la case de ralliement est verrouillée", () =>
        {
            var v = New();
            Idle(v);
            var gate = Finish(v, Kind.Gate, Fire + 64);
            v.Gate(gate);
            v.Enter(Place.Mine);
            v.H.Hp = 0;
            v.H.Down = 1;
            v.Tick();
            Check(v.H.Room == Place.Valley && v.H.Hp > 0 && v.Walkable(v.H.X, v.H.Y), "retour dans une porte verrouillée");
            Check(Valley.Dist(v.H, Fire) <= 32 * 32 && gate.Locked, "foyer éloigné ou verrou forcé");
        });
    }
}
