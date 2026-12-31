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
        {
            Flat(x + 4, y + 4, w - 8, h - 8, Sea);
            Flat(x + 6, y + 5, w - 12, 2, new Color(54, 102, 96));
            Flat(x + 6, y + h - 7, w - 12, 2, new Color(17, 50, 58));
        }
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                Flat(x + 3 + i * (w - 8), y + 3 + j * (h - 8), 2, 2, edge);
                if (h < 150 || w < 380)
                    continue;
                // A stepped brass corner on the large panels.
                int u = x + i * (w - 1), r = y + j * (h - 1);
                int dx = 1 - 2 * i, dy = 1 - 2 * j;
                Flat(u + 8 * dx - 3, r + 8 * dy - 3, 7, 7, Brass);
                Flat(u + 8 * dx - 1, r + 8 * dy - 1, 3, 3, Ivory);
                Flat(u + 16 * dx - 8, r + 6 * dy - 1, 17, 2, edge);
                Flat(u + 6 * dx - 1, r + 16 * dy - 8, 2, 17, edge);
                Flat(u + 29 * dx - 1, r + 6 * dy - 1, 3, 3, Brass);
                Flat(u + 6 * dx - 1, r + 29 * dy - 1, 3, 3, Brass);
            }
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
    void Button(int x, int y, int w, int h, string str, bool hot, Action act, int index = -1)
    {
        Frame(x, y, w, h, hot ? Sun : new Color(93, 114, 111), hot);
        if (hot && index >= 0)
            for (int i = 0; i < 4; i++)
                Flat(x + 16 + i * 2, y + h / 2 - 7 + i * 2, 2, 14 - i * 4, i < 2 ? Sun : Ivory);
        Text(str, x + w / 2, y + (h - 23) / 2, 22, hot ? Sun : Ivory, true, w - (index >= 0 ? 58 : 22));
        var hit = Rect(x, y, w, h);
        buttons.Add((hit, act));
        if (index >= 0)
            choices.Add((hit, index));
    }
    void Setup(UiPainter p)
    {
        ui = p;
        uiScale = Math.Min(p.Width / 1120f, p.Height / 700f);
        width = (int)(p.Width / uiScale);
        height = (int)(p.Height / uiScale);
        buttons.Clear();
        choices.Clear();
    }
    Toile titleImage, sky;
    int titleTime;
    void Title(UiPainter p)
    {
        Setup(p);
        int z = Math.Max(1, Math.Min(p.Width / 390, p.Height / 219));
        int w = (p.Width + z - 1) / z, h = (p.Height + z - 1) / z;
        if (titleImage == null || titleImage.W != w || titleImage.H != h)
        {
            titleImage = Frontispice.Val(w, h);
            sky = new Toile(w, h);
        }
        if (!reducedMotion)
            Frontispice.Evening(titleImage, sky, ++titleTime);
        p.Pixels(w, h, (reducedMotion ? titleImage : sky).Data, new(0, 0, w * z, h * z));
        int cx = width / 2;
        menuPoint = p.GamePoint(0, 0);
        menuScale = (p.GamePoint(256, 256) - menuPoint) / 256;
        if (!quickStart)
            LanguageSwitch(width - 192, 23);
        Text(L("Les cinq premières nuits", "The First Five Nights"), cx, height - 69, 27, Sun, true);
        Text(L("Entrée   /   Start     •     Choisir une partie", "Enter   /   Start     •     Choose a save slot"), cx, height - 36, 21, Ivory, true);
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
        if (PanelActive)
        {
            Panel();
            return;
        }
        int cx = width / 2;
        Supplies();
        TimeAndFire();
        Objective();
        if (menu == Page.Wheel)
        {
            Wheel();
            return;
        }
        if (menu == Page.Build)
        {
            SiteTools();
            return;
        }
        Interactions();
        if (view.A.Missing.Count > 0)
            Text(L("Version de développement • motifs de substitution", "Development build • Placeholder graphics"), cx, 103, 20, Rust, true);
    }
    void Supplies()
    {
        Frame(13, 12, 356, 44, Brass);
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
        buttons.Add((Rect(286, 12, 83, 44), () => Show(Page.Team)));
        Vitality();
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
    void Panel()
    {
        var opts = MenuItems();
        int cx = width / 2;
        if (menu == Page.Layout)
        {
            LayoutControls(opts);
            return;
        }
        Flat(0, 0, width + 1, height + 1, new Color(4, 11, 22, 157));
        if (S.Result != Result.Running && menu is not (Page.Restart or Page.Retry))
        {
            Report(opts);
            return;
        }
        if (menu == Page.Map)
        {
            Map(opts);
            return;
        }
        if (menu == Page.Team)
        {
            Villagers(opts);
            return;
        }
        if (menu == Page.Inventory)
        {
            Journal(opts);
            return;
        }
        if (menu == Page.Help)
        {
            Guide(opts);
            return;
        }
        if (menu == Page.Tips && FirstDay)
        {
            FirstNight(opts);
            return;
        }
        if (menu == Page.Bell)
        {
            BellPanel(opts);
            return;
        }
        int lines = desc == "" ? 0 : desc.Split('\n').Length;
        int step = Math.Min(47, Math.Max(27, (height - 162 - lines * 28) / Math.Max(1, opts.Count)));
        int h = 116 + lines * 28 + opts.Count * step, w = menu is Page.Person or Page.Tips ? 742 : 602;
        int y = (height - h) / 2;
        Frame(cx - w / 2, y, w, h, Sun);
        if (menu == Page.Person)
        {
            var portrait = view.A.Person(who.Look, 0, 0);
            ui.Pixels(portrait.W, portrait.H, portrait.Data, Rect(cx - w / 2 + 42, y + 16, 60, 50));
        }
        Text(header, cx, y + 21, 34, Sun, true, w - 56);
        y += 72;
        if (desc != "")
        {
            int lineNumber = 0;
            foreach (string line in desc.Split('\n'))
            {
                var ink = menu == Page.Person && ++lineNumber == lines && who.Hired ? Sage : Ivory;
                Text(line, cx, y, 22, ink, true, w - 44);
                y += 28;
            }
        }
        y += 13;
        for (int i = 0; i < opts.Count; i++)
        {
            var (str, act) = opts[i];
            Button(cx - w / 2 + 44, y, w - 88, step - 5, str, sel == i, act, i);
            y += step;
        }
    }
}
