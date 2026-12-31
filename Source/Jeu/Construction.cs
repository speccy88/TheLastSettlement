using TheLastSettlement.Colonie;
using TheLastSettlement.Rendu;
using Triforge.Api;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    readonly Stack<Site> history = new();
    string previewMessage = "";
    bool onBlueprint;
    Site LastPlan()
    {
        while (history.TryPeek(out var b))
        {
            if (!b.Done && v.Sites[b.Tile] == b)
                return b;
            history.Pop();
        }
        return null;
    }
    void Undo()
    {
        if (LastPlan() is not Site b)
            return;
        history.Pop();
        v.Cancel(b);
        lastBuilt = -1;
        lockAction = true;
        mouseBuild = false;
        Sound("bois", false);
        if (trace)
            Log($"Annulation {b.Kind} {X(b.Tile)},{Y(b.Tile)}");
    }
    void UndoButton(int x, int y)
    {
        if (LastPlan() is not Site b)
            return;
        var cfg = rules.Buildings[b.Kind];
        string key = menu == Page.Wheel && S.Campaign ? "U" : Controls("U", Game.Controls.Controller(Buttons.Y)?.Name ?? "X");
        Button(x, y, 280, 44, key + L("  Annuler", "  Undo") + "   •   " + v.NameOf(cfg), false, Undo);
    }
    void PlanButton(int x, int y, int w)
    {
        string key = device == Device.Mouse ? "" : PlanKey + "   ";
        Button(x, y, w, 44, key + (planned ? L("Reprendre", "Resume") : "Pause"), planned, TogglePlan);
    }
    void Preview()
    {
        var p = view.P;
        onBlueprint = v.Sites[cursor] is { Done: false } b && b.Kind == tool && history.Contains(b);
        previewMessage = onBlueprint ? "" : Reason;
        bool ok = previewMessage == "";
        uint color = onBlueprint ? Paysage.Gold : ok ? Paysage.Mint : Paysage.Hurt;
        var cfg = rules.Buildings[tool];
        int x0 = Valley.Left(tool, cursor, cfg.Width) * 16 - view.Ox, y0 = Valley.Top(tool, cursor, cfg.Height) * 16 - view.Oy;
        int w = cfg.Width * 16, h = cfg.Height * 16;
        // The dotted ring is the nominal reach. Trees and solid walls still
        // block individual shots, and the archer stands on a free approach.
        if (tool is Kind.Tower or Kind.Keep && ok)
        {
            int radius = tool == Kind.Tower ? rules.TowerRange : rules.KeepRange;
            int ox = x0 + w / 2, oy = y0 + h / 2;
            for (int k = 0; k < 108; k++)
            {
                double angle = k * Math.Tau / 108;
                int xp = ox + (int)(Math.Cos(angle) * radius), yp = oy + (int)(Math.Sin(angle) * radius);
                p.Disc(xp, yp, 2, 2, Paysage.Ink, 153);
                p.Disc(xp, yp, 1, 1, k % 3 == 0 ? Paysage.Cream : Paysage.Mint);
            }
        }
        for (int j = 0; j < cfg.Height; j++)
            for (int i = 0; i < cfg.Width; i++)
            {
                int x = x0 + i * 16, y = y0 + j * 16;
                p.Box(x, y, 16, 16, color, ok ? 81 : 110);
                p.Edge(x, y, 16, 16, color);
                if (!ok)
                    for (int a = 2; a < 15; a++)
                        for (int r = 2; r < 15; r++)
                            if ((a + r) % 6 == 1)
                                p.Dot(x + a, y + r, C(0x731d38), 195);
            }
        if (!onBlueprint)
            p.Draw(Model(tool), x0 + w / 2 - 56, y0 + h - 74, ok ? 184 : 79);
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                int x = x0 + i * (w - 1), y = y0 + j * (h - 1);
                p.Box(x - i * 5 - 2, y - 2, 10, 5, Paysage.Ink);
                p.Box(x - 2, y - j * 5 - 2, 5, 10, Paysage.Ink);
                p.Box(x - i * 5 - 1, y - 1, 8, 3, color);
                p.Box(x - 1, y - j * 5 - 1, 3, 8, color);
            }
        if (!ok)
        {
            int u = x0 + w / 2, r = y0 + h / 2;
            for (int i = -4; i <= 4; i++)
            {
                p.Box(u + i - 1, r + i - 1, 3, 3, Paysage.Cream);
                p.Box(u + i - 1, r - i - 1, 3, 3, Paysage.Cream);
            }
        }
        if (Valley.NeedsDoor(tool))
        {
            int e = Valley.Entry(tool, cursor), ex = Px(e) - view.Ox, ey = Py(e) - view.Oy;
            p.Box(ex - 6, ey - 6, 13, 13, Paysage.Ink, 144);
            p.Edge(ex - 7, ey - 7, 15, 15, Paysage.Gold);
            p.Line(ex - 4, ey + 2, ex, ey - 2, Paysage.Cream);
            p.Line(ex, ey - 2, ex + 4, ey + 2, Paysage.Cream);
        }
    }
    void SiteTools()
    {
        int cx = width / 2, y = height - 108;
        var b = rules.Buildings[tool];
        string why = previewMessage;
        var ink = onBlueprint ? Sun : why == "" ? Sage : Rust;
        Frame(cx - 257, y, 514, 94, ink);
        Text(v.NameOf(tool), cx - 238, y + 10, 23, Sun, false, 215);
        ResourceIcon(cx + 34, y + 23, 0);
        Text($"{b.Wood}", cx + 52, y + 11, 22, S.Wood < b.Wood ? Rust : Ivory);
        ResourceIcon(cx + 100, y + 23, 1);
        Text($"{b.Stone}", cx + 118, y + 11, 22, S.Stone < b.Stone ? Rust : Ivory);
        Text($"{b.Seconds} s", cx + 175, y + 11, 21, Faint);
        bool fence = tool == Kind.Wall || tool == Kind.RockWall;
        string action = onBlueprint ? L("Chantier placé", "Blueprint placed") :
            ActionKey + (fence ? L("   Maintenir pour tracer", "   Hold to draw a line") : L("   Poser", "   Place"));
        Text(why != "" ? why : action, cx, y + 39, 21, ink, true, 480);
        string note = tool is Kind.Tower or Kind.Keep ? L("Pointillés   •   Portée indicative", "Dotted line   •   Approximate range")
            : Valley.NeedsDoor(tool) ? L("Seuil en or   •   À garder libre", "Keep the gold doorway clear")
            : UseOf(tool);
        Text(note, cx, y + 65, 18, Faint, true, 480);
        PlanButton(width - 197, y + 2, 182);
        Button(width - 197, y + 50, 182, 44, AttackKey + L("  Roue", "  Wheel"), false, Back);
        UndoButton(15, y + 50);
        if (LastPlan() is Site prior)
        {
            var cfg = rules.Buildings[prior.Kind];
            var w = cfg.Wood - prior.UsedWood;
            var stone = cfg.Stone - prior.UsedStone;
            Frame(15, y + 7, 280, 39, Harbor);
            Text(w + stone == 0 ? L("Matériaux déjà utilisés", "No materials left to refund")
                : L("Retour   ", "Refund   ") + v.Materials(w, stone), 155, y + 16, 20, Sage, true, 258);
        }
    }
}
