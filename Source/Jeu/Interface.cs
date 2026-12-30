using Item = TheLastSettlement.Colonie.Item;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
using TheLastSettlement.Colonie;
using TheLastSettlement.Rendu;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;
namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    static readonly Color Coal = new(17, 25, 38), Wood = new(60, 44, 43), Sun = new(255, 206, 111), Ivory = new(255, 243, 210),
        Sage = new(148, 228, 185), Sea = new(31, 71, 73), Rust = new(255, 123, 92), Faint = new(180, 200, 189);
    UiPainter ui;
    float uiScale;
    int width, height;
    Rectangle Rect(int x, int y, int w, int h) => new((int)(x * uiScale), (int)(y * uiScale), Math.Max(1, (int)((x + w) * uiScale) - (int)(x * uiScale)), Math.Max(1, (int)((y + h) * uiScale) - (int)(y * uiScale)));
    void Flat(int x, int y, int w, int h, Color col)
    {
        if (w > 0 && h > 0)
            ui.Fill(Rect(x, y, w, h), col);
    }
    void Frame(int x, int y, int w, int h, Color edge, bool active = false)
    {
        Flat(x + 3, y + 5, w - 6, h - 2, new Color(9, 12, 27, 145));
        Flat(x + 2, y, w - 4, h, Coal);
        Flat(x, y + 2, w, h - 4, Coal);
        Flat(x + 5, y + 2, w - 10, 1, edge);
        Flat(x + 5, y + h - 3, w - 10, 1, edge);
        Flat(x + 2, y + 5, 1, h - 10, edge);
        Flat(x + w - 3, y + 5, 1, h - 10, edge);
        if (active)
            Flat(x + 4, y + 4, w - 8, h - 8, Sea);
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
                Flat(x + 3 + i * (w - 8), y + 3 + j * (h - 8), 2, 2, edge);
    }
    void Text(string str, int x, int y, int size = 18, Color? col = null, bool center = false, int max = 1000)
    {
        if (string.IsNullOrEmpty(str))
            return;
        var font = size > 31 ? UiTextSize.Title : size > 22 ? UiTextSize.Large : UiTextSize.Normal;
        var m = ui.Measure(str, font);
        float k = Math.Min(size * uiScale / Math.Max(1, m.Y), max * uiScale / Math.Max(1, m.X));
        float left = x * uiScale - (center ? m.X * k / 2 : 0);
        ui.Text(str, left, y * uiScale, col ?? Ivory, font, k);
    }
    void Button(int x, int y, int w, int h, string str, bool hot, Action act)
    {
        Frame(x, y, w, h, hot ? Sun : new Color(93, 114, 111), hot);
        Text(str, x + w / 2, y + (h - 23) / 2, 22, hot ? Sun : Ivory, true, w - 22);
        buttons.Add((Rect(x, y, w, h), act));
    }
    void Setup(UiPainter p)
    {
        ui = p;
        uiScale = Math.Min(p.Width / 1120f, p.Height / 700f);
        width = (int)(p.Width / uiScale);
        height = (int)(p.Height / uiScale);
        buttons.Clear();
    }
    Toile titleImage;
    void Title(UiPainter p)
    {
        Setup(p);
        int z = Math.Max(1, Math.Min(p.Width / 390, p.Height / 219));
        int w = (p.Width + z - 1) / z, h = (p.Height + z - 1) / z;
        if (titleImage == null || titleImage.W != w || titleImage.H != h)
            titleImage = Frontispice.Val(w, h);
        p.Pixels(w, h, titleImage.Data, new(0, 0, w * z, h * z));
        int cx = width / 2;
        Text("Les cinq premières nuits", cx, height - 69, 27, Sun, true);
        Text("Entrée   /   Start     •     Choisir une partie", cx, height - 36, 21, Ivory, true);
    }
    void Preview()
    {
        var p = view.P;
        bool ok = Reason.Length == 0;
        uint color = ok ? Paysage.Mint : Paysage.Hurt;
        int sx = X(cursor) * 16 - view.Ox, sy = Y(cursor) * 16 - view.Oy;
        var cfg = rules.Buildings[tool];
        int x0 = Valley.Left(tool, cursor, cfg.Width) * 16 - view.Ox, y0 = Valley.Top(tool, cursor, cfg.Height) * 16 - view.Oy;
        for (int y = 0; y < cfg.Height; y++)
            for (int x = 0; x < cfg.Width; x++)
            {
                p.Box(x0 + x * 16, y0 + y * 16, 16, 16, color, 72);
                p.Edge(x0 + x * 16, y0 + y * 16, 16, 16, color);
            }
        p.Draw(view.A[Motifs.Key(tool)], x0 + cfg.Width * 8 - 56, y0 + cfg.Height * 16 - 74, 133);
        int e = Valley.Entry(tool, cursor), ex = Px(e) - view.Ox, ey = Py(e) - view.Oy;
        p.Edge(ex - 7, ey - 7, 15, 15, Paysage.Gold);
        p.Line(ex - 4, ey + 2, ex, ey - 2, Paysage.Cream);
        p.Line(ex, ey - 2, ex + 4, ey + 2, Paysage.Cream);
        p.Edge(sx, sy, 16, 16, Paysage.Cream);
    }
    void Indicate()
    {
        if (H.Down > 0 || H.Work != Work.None)
            return;
        var c = Current;
        if (c.Type == Target.None)
            return;
        int x = Px(c.Tile) - view.Ox - 8, y = Py(c.Tile) - view.Oy - 8;
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                view.P.Box(x + 12 * i, y + 15 * j, 4, 1, Paysage.Gold);
                view.P.Box(x + 15 * i, y + 12 * j, 1, 4, Paysage.Gold);
            }
    }
    void Hud(UiPainter p)
    {
        Setup(p);
        if (menu is not (Page.None or Page.Wheel or Page.Build) || S.Result != Result.Running)
        {
            Panel();
            return;
        }
        int cx = width / 2;
        bool battle = v.Phase == Phase.Night;
        Frame(13, 12, 356, 44, new Color(135, 125, 86));
        ResourceIcon(30, 34, 0);
        Text($"{S.Wood}", 48, 23, 22);
        ResourceIcon(100, 34, 1);
        Text($"{S.Stone}", 118, 23, 22);
        ResourceIcon(167, 34, 2);
        Text($"{S.Food}", 185, 23, 22);
        ResourceIcon(234, 34, 3);
        Text($"{S.Rubies}", 250, 23, 22);
        ResourceIcon(298, 34, 4);
        Text($"{v.Residents}/{v.Beds}", 312, 23, 20, Ivory, false, 51);
        buttons.Add((Rect(13, 12, 356, 44), () => Show(Page.Inventory)));
        Frame(13, 61, 183, 37, Wood);
        Text("Vie", 26, 68, 19, Rust);
        Flat(61, 74, 76, 8, new Color(68, 41, 54));
        Flat(61, 74, H.Hp * 76 / v.MaxLife, 8, Rust);
        Text($"{H.Hp}", 147, 68, 19, Ivory);
        buttons.Add((Rect(13, 61, 183, 37), () => Show(Page.Pause)));
        int xx = width - 270;
        Frame(xx, 12, 257, 70, battle ? Rust : Sun);
        int secs = S.Clock / Hz;
        int hour = Math.Min(23, 6 + secs * 12 / rules.DaySeconds);
        int minute = secs * 720 / rules.DaySeconds % 60;
        string phase = v.Phase switch
        {
            Phase.Day => $"{hour:00} h {minute:00}",
            Phase.Dusk => $"Soir  {Math.Max(0, -v.NightTick / Hz)} s",
            _ => $"Siège  {v.NightTick / Hz} s"
        };
        Text($"Nuit {S.Day}/{(S.Campaign ? 30 : 5)}", xx + 14, 21, 20, Sun, false, 102);
        Text(phase, xx + 120, 21, 21, battle ? Rust : Ivory);
        Text("Foyer", xx + 14, 46, 19, Ivory);
        Flat(xx + 74, 53, 94, 8, Wood);
        Flat(xx + 74, 53, 94 * v.Hearth.Hp / rules.Hearth, 8, Sun);
        Text($"{v.Hearth.Hp}", xx + 183, 45, 20, Sun);
        buttons.Add((Rect(xx, 12, 257, 70), () => Show(Page.Bell)));
        int top = (width + 99) / 2;
        if (planned)
        {
            Frame(top - 182, 12, 364, 37, Sage);
            Text("Planification   •   Espace / Start pour jouer", top, 19, 21, Sage, true, 344);
        }
        else if (v.Phase != Phase.Day || S.Alert > 0)
        {
            int count = S.Foes.Count(f => f.Room == Colonie.Place.Valley);
            string text = v.Phase == Phase.Dusk ? "Approches   " + v.Routes() : $"{count} {(count == 1 ? "ennemi" : "ennemis")}    •    " + (S.Spawned < S.Waves.Count ? "Renforts   " + v.Routes() : "Dernier groupe");
            if (H.Room != Colonie.Place.Valley)
                text = "! Sortie au sud   •   " + text;
            if (S.Day == 30 && !S.Sealed && S.Spawned == S.Waves.Count && !S.Foes.Any(f => f.Room == Colonie.Place.Valley))
                text = "Fermez la source • trappe au nord";
            Frame(top - 220, 12, 440, 38, Rust);
            Text(text, top, 20, 21, Sun, true, 416);
        }
        else if (S.Campaign && S.Clock < Hz * 10 && !planned)
        {
            Frame(top - 188, 12, 376, 39, Sun);
            Text(v.ChapterName, top, 20, 21, Sun, true, 355);
        }
        if (menu == Page.Wheel)
        {
            Wheel();
            return;
        }
        if (menu == Page.Build)
        {
            var b = rules.Buildings[tool];
            string why = Reason;
            Frame(cx - 300, height - 97, 600, 83, why == "" ? Sage : Rust);
            Text($"{b.Name}     {b.Wood} bois    {b.Stone} pierres     •     {b.Seconds} s", cx, height - 87, 21, Sun, true);
            Text(why != "" ? why : $"{ActionKey}   Poser    •    Seuil en or    •    {AttackKey}   Retour", cx, height - 56, 21, why != "" ? Rust : Ivory, true);
            return;
        }
        if (H.Room == Colonie.Place.Valley)
            Button(13, height - 54, 165, 40, "C  /  RT    Bâtir", false, () => Show(Page.Wheel));
        else
            Button(13, height - 54, 165, 40, "I    Sac", false, () => Show(Page.Inventory));
        Button(width - 175, height - 54, 162, 40, "Entrée   Menu", false, () => Show(Page.Pause));
        var target = Current;
        string status = H.Down > 0 ? $"Secours   {H.Down / Hz + 1} s" : H.Work != Work.None ? $"Travail en cours    •    {ActionKey}   Arrêter" :
            H.Cargo != Item.None && target.Type is Target.None or Target.Resource ?
            $"{H.Count} {Valley.Label(H.Cargo)}   •   Retour {(v.StoreAt == Depot ? "à la réserve" : "au foyer")}" :
            target.Type != Target.None ? ActionKey + "   " + target.Label :
            S.Tick < Hz * 15 ? $"Stick / flèches    •    {AttackKey}   Épée    •    H   Guide" : "";
        if (status != "")
        {
            Frame(cx - 240, height - 54, 480, 40, Sea);
            Text(status, cx, height - 45, 21, Ivory, true, 448);
        }
        if (S.HintLife > 0)
        {
            int pos = battle ? 59 : height - 102;
            if (H.Room != Colonie.Place.Valley && H.Y - view.Oy > view.P.H * 2 / 3)
                pos = 67;
            Frame(cx - 247, pos, 494, 39, Wood);
            Text(S.Hint, cx, pos + 8, 21, Sun, true, 468);
        }
        if (view.A.Missing.Count > 0)
            Text("Version de développement • motifs de substitution", cx, 95, 20, Rust, true);
    }
    void ResourceIcon(int x, int y, int type)
    {
        switch (type)
        {
            case 0:
                Flat(x - 7, y - 4, 17, 10, new Color(161, 83, 49));
                Flat(x - 6, y - 4, 14, 3, Sun);
                Flat(x + 5, y - 3, 5, 7, new Color(250, 164, 84));
                Flat(x + 6, y, 3, 3, Wood);
                break;
            case 1:
                Flat(x - 8, y - 3, 17, 10, new Color(109, 123, 142));
                Flat(x - 5, y - 7, 10, 9, Faint);
                Flat(x - 4, y - 6, 5, 3, Ivory);
                break;
            case 2:
                Flat(x - 7, y - 4, 14, 11, Rust);
                Flat(x - 5, y - 6, 10, 15, Rust);
                Flat(x, y - 10, 6, 4, Sage);
                Flat(x - 5, y - 3, 3, 3, Ivory);
                break;
            case 3:
                Flat(x - 6, y - 6, 12, 12, new Color(43, 150, 202));
                Flat(x - 3, y - 9, 6, 18, new Color(77, 220, 243));
                Flat(x - 4, y - 4, 3, 5, Ivory);
                break;
            default:
                Flat(x - 4, y - 8, 8, 8, Sun);
                Flat(x - 7, y + 2, 14, 6, Sage);
                break;
        }
    }
    void Wheel()
    {
        int cx = width / 2, cy = height / 2;
        Flat(0, 0, width, height, new Color(2, 12, 25, 91));
        for (int i = 0; i < 8; i++)
        {
            int index = i;
            double a = i * Math.PI / 4;
            int x = cx + (int)(225 * Math.Sin(a)), y = cy - (int)(154 * Math.Cos(a));
            string label = i == 6 ? "Habitants" : i == 7 ? "Cloche" : rules.Buildings[(Kind)i].Name;
            Button(x - 78, y - 25, 156, 50, label, wheel == i, () => Pick(index));
        }
        Frame(cx - 122, cy - 42, 244, 84, Sun);
        Text(wheel < 6 ? $"{rules.Buildings[(Kind)wheel].Wood} bois   •   {rules.Buildings[(Kind)wheel].Stone} pierres" : wheel == 6 ? "Métiers" : "Ordres", cx, cy - 27, 23, Sun, true);
        Text($"{ActionKey}   Choisir", cx, cy + 5, 20, Ivory, true);
        if (S.Campaign)
            Button(cx - 169, cy + 215, 338, 48, Bind(Buttons.Y) + "   Ateliers et remparts", false, () => Show(Page.Plans));
    }
    void Panel()
    {
        var opts = MenuItems();
        int cx = width / 2;
        Flat(0, 0, width + 1, height + 1, new Color(4, 11, 22, 157));
        if (menu == Page.Map)
        {
            Map();
            return;
        }
        int lines = desc == "" ? 0 : desc.Split('\n').Length;
        int step = Math.Min(47, Math.Max(27, (height - 162 - lines * 28) / Math.Max(1, opts.Count)));
        int h = 116 + lines * 28 + opts.Count * step, w = menu is Page.Help or Page.Tips ? 702 : 602;
        int y = (height - h) / 2;
        Frame(cx - w / 2, y, w, h, Sun);
        Text(header, cx, y + 21, 34, Sun, true, w - 56);
        y += 72;
        if (desc != "")
            foreach (string line in desc.Split('\n'))
            {
                Text(line, cx, y, 22, Ivory, true, w - 44);
                y += 28;
            }
        y += 13;
        for (int i = 0; i < opts.Count; i++)
        {
            var (str, act) = opts[i];
            Button(cx - w / 2 + 44, y, w - 88, step - 5, str, sel == i, act);
            y += step;
        }
    }
    void Map()
    {
        int x = width / 2 - 467, y = height / 2 - 270;
        Frame(x, y, 934, 540, Sun);
        Text("Val de Saule", x + 31, y + 22, 32, Sun);
        if (S.Campaign)
            Text(v.Objective, x + 500, y + 23, 19, Sage, false, 411);
        for (int j = 0; j < 64; j++)
            for (int i = 0; i < 64; i++)
            {
                int t = Plan.Id(i, j);
                Color color = Water(t) ? new Color(48, 113, 154) : Trail(t) ? new Color(162, 134, 84) : new Color(59, 114, 77);
                if (v.Nodes[t] is { Left: > 0 } n)
                    color = n.Item switch
                    {
                        Item.Wood => new Color(27, 71, 58),
                        Item.Food => new Color(169, 111, 65),
                        _ => Faint
                    };
                if (v.Sites[t] is { Ruin: false } b)
                    color = b.Kind == Kind.Fire ? Rust : Ivory;
                Flat(x + 30 + i * 7, y + 67 + j * 7, 7, 7, color);
            }
        foreach (var (t, k) in v.Points)
        {
            Flat(x + 28 + X(t) * 7, y + 65 + Y(t) * 7, 12, 12, Coal);
            Flat(x + 30 + X(t) * 7, y + 67 + Y(t) * 7, 8, 8, Sun);
        }
        foreach (var f in S.Foes.Where(f => f.Room == Colonie.Place.Valley))
            Flat(x + 29 + X(f.Tile) * 7, y + 66 + Y(f.Tile) * 7, 9, 9, Rust);
        int q = H.Room == Colonie.Place.Valley ? H.Tile : H.Outside;
        Flat(x + 27 + X(q) * 7, y + 64 + Y(q) * 7, 14, 14, Coal);
        Flat(x + 30 + X(q) * 7, y + 67 + Y(q) * 7, 8, 8, Sage);
        int yy = y + 70;
        foreach (string line in new[] { "NORD    Les deux salles de la mine", S.Tools ? "Pic et maillet obtenus" : "Vaincre les sentinelles du caveau", "OUEST    L’abri des Pins", S.AxeFound ? "Hache retrouvée" : "Explorer la lisière au nord-ouest", "EST    Le hameau", S.Trading ? "Convoi le matin si le pont est ouvert" : "Réparer le pont et ramener la famille", "SUD    Le chariot", S.Seeds ? "Les semences renforcent les récoltes" : "Escorter Maël jusqu’au feu", "Or   Sites     •    Menthe   Vous     •    Rouge   Siège" })
        {
            Text(line, x + 506, yy, 21, (yy - y - 70) % 84 == 0 ? Sun : Ivory, false, 406);
            yy += 42;
        }
        Button(x + 507, y + 458, 394, 48, "Retour", true, () => Show(Page.None));
    }
}
