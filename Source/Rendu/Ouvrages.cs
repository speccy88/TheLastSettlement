using System.Text.Json;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;
using static TheLastSettlement.Rendu.Paysage;
namespace TheLastSettlement.Rendu;
public sealed partial class Motifs
{
    public static readonly uint Umber = C(0x502e31), Cedar = C(0x9d5030), Honey = C(0xe29448), Pine = C(0xffc46a);
    public static void Log(Toile p, int x, int y, int w, int h)
    {
        p.Box(x, y, w, h, Umber);
        p.Box(x + 1, y + 1, w - 2, h - 2, Cedar);
        if (w > h)
            p.Box(x + 1, y + 1, w - 2, 1, Honey);
        else
            p.Box(x + 1, y + 1, 1, h - 2, Honey);
        p.Dot(x + 1, y + 1, Pine);
    }
    public static void Crate(Toile p, int x, int y)
    {
        Log(p, x - 6, y - 10, 12, 11);
        p.Box(x - 4, y - 8, 8, 7, Umber);
        p.Box(x - 3, y - 7, 6, 5, Cedar);
        p.Line(x - 4, y - 2, x + 3, y - 8, Honey);
        p.Box(x - 5, y - 11, 10, 1, Pine);
    }
    static void Glass(Toile p, int x, int y)
    {
        p.Box(x - 5, y - 6, 11, 13, Umber);
        p.Box(x - 4, y - 5, 9, 10, Honey);
        p.Box(x - 3, y - 4, 7, 8, C(0x293853));
        p.Box(x - 2, y - 3, 5, 5, C(0x67979b));
        p.Box(x - 3, y, 8, 1, Umber);
        p.Box(x, y - 4, 1, 9, Umber);
        Log(p, x - 6, y + 5, 13, 3);
    }
    static void Diag(Toile p, int x, int y, int dx, int dy)
    {
        for (int j = 0; j < 4; j++)
            p.Line(x + j, y, x + j + dx, y + dy, j == 1 ? Honey : j == 2 ? Cedar : Umber);
    }
    public static string Key(Kind kind, bool damaged = false) => kind + (damaged ? ".bris" : "");
    void Buildings(string dir)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "assemblages.json")));
        foreach (var recipe in json.RootElement.GetProperty("recettes").EnumerateObject())
        {
            var k = Enum.Parse<Kind>(recipe.Name);
            var p = new Toile(112, 84);
            const int x = 56, y = 74;
            foreach (var piece in recipe.Value.EnumerateArray())
            {
                var part = this[piece[1].GetString()] ?? throw new InvalidDataException("Motif inconnu : " + piece[1]);
                var m = part.Resize(piece[4].GetInt32(), piece[5].GetInt32());
                if (k is not (Kind.Farm or Kind.Bridge or Kind.Fire))
                    m = m.Map(c => G(c) > 119 && G(c) > R(c) * 1.55 && G(c) > B(c) * 1.55 ? 0 : c);
                if (piece[0].GetString() == "toit" && k != Kind.Tower)
                    m = m.Map(c => k == Kind.Hall ? Tone(c, 37, 7, -6) : k == Kind.House ? Tone(c, -26, 12, 18) : Tone(c, 14, 7, -8));
                p.Draw(m, x + piece[2].GetInt32(), y + piece[3].GetInt32());
            }
            if (k is Kind.Hall or Kind.House)
            {
                bool hall = k == Kind.Hall;
                int w = hall ? 38 : 26, h = hall ? 55 : 43;
                for (int i = -1; i <= 1; i += 2)
                {
                    Log(p, x + i * (w - 2) - 2, y - 23, 5, 21);
                    Glass(p, x + i * (hall ? 23 : 17), y - (hall ? 12 : 10));
                }
                Log(p, x - w, y - (hall ? 26 : 23), w * 2, 4);
                // Lit de bardeaux, cornières, cheminée et cloche.
                for (int j = 1; j <= 3; j++)
                {
                    int v = y - h + j * (hall ? 6 : 4);
                    for (int i = -w + 5 + (j % 2) * 4; i < w - 7; i += 8)
                    {
                        p.Box(x + i, v, 7, 1, Ink, 74);
                        p.Box(x + i, v - 1, 6, 1, Gold, 50);
                        p.Box(x + i + 6, v - 4, 1, 4, Ink, 64);
                    }
                }
                Log(p, x - w + 2, y - h, 2 * w - 4, 4);
                p.Box(x - w + 8, y - h - 8, 10, 17, Ink);
                p.Box(x - w + 9, y - h - 6, 8, 14, C(0x845656));
                for (int i = 0; i < 4; i++)
                    p.Box(x - w + 9, y - h - 5 + i * 4, 7, 1, C(0xc08067));
                p.Box(x - w + 6, y - h - 10, 14, 5, Ink);
                p.Box(x - w + 7, y - h - 9, 12, 3, C(0x998176));
                if (hall)
                {
                    Diag(p, x - 11, y - 24, 10, -11);
                    Diag(p, x - 1, y - 35, 10, 11);
                    Log(p, x - 10, y - 25, 22, 4);
                    p.Box(x - 3, y - 29, 7, 5, Umber);
                    p.Box(x - 2, y - 29, 5, 4, Gold);
                    p.Box(x - 3, y - 26, 7, 1, Cream);
                    p.Dot(x, y - 24, Honey);
                }
            }
            if (k == Kind.Tower)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    Log(p, x + i * 12 - 3, y - 45, 6, 44);
                    Diag(p, x + i * 10 - 2, y - 3, -i * 20, -23);
                }
                for (int j = 0; j < 5; j++)
                    Log(p, x - 18, y - 48 + 4 * j, 36, 5);
                Log(p, x - 18, y - 49, 36, 5);
                Log(p, x - 18, y - 31, 36, 5);
                for (int i = -1; i <= 1; i += 2)
                {
                    Log(p, x + 15 * i - 2, y - 51, 6, 22);
                    Log(p, x + 4 * i - 1, y - 29, 3, 30);
                }
                for (int j = 0; j < 7; j++)
                    p.Box(x - 4, y - 2 - j * 4, 9, 1, Pine);
                Log(p, x + 13, y - 61, 3, 20);
                p.Box(x + 15, y - 61, 11, 7, C(0x8d2c3a));
                p.Box(x + 15, y - 60, 8, 4, C(0xea5543));
            }
            if (k == Kind.Store)
            {
                for (int i = -1; i <= 1; i += 2)
                    Log(p, x + i * 21 - 2, y - 24, 5, 25);
                Log(p, x - 25, y - 25, 50, 4);
                Crate(p, x + 13, y - 2);
            }
            if (k == Kind.Gate)
            {
                p.Box(x - 7, y - 16, 14, 16, 0);
                Log(p, x - 8, y - 23, 4, 23);
                Log(p, x + 4, y - 23, 4, 23);
                Log(p, x - 9, y - 24, 18, 5);
                p.Box(x - 3, y - 24, 6, 6, Ink);
                p.Box(x - 2, y - 23, 4, 4, Gold);
            }
            cache[Key(k)] = p;
            var damaged = p.Cut(0, 0, p.W, p.H);
            if (k is Kind.Hall or Kind.House)
            {
                int u = x + (k == Kind.Hall ? 15 : 10), v = y - (k == Kind.Hall ? 41 : 32), w = k == Kind.Hall ? 15 : 10;
                for (int i = -w; i <= w; i++)
                {
                    int r = w - Math.Abs(i) / 2 - Hash(i / 3, 2) % 5;
                    damaged.Box(u + i, v - r, 1, r * 2, Umber);
                    damaged.Box(u + i, v - r + 2, 1, r * 2 - 3, Ink);
                    if (i % 6 == 0)
                        Log(damaged, u + i, v - r - 1, 3, Math.Max(4, r));
                }
                Diag(damaged, u - w, v + w - 2, w, -w + 2);
                Diag(damaged, u + 1, v + w - 5, 7, -10);
                Log(damaged, u - 7, v + 8, 20, 4);
                damaged.Box(u - 2, v - 12, 3, 8, Cedar);
                for (int i = 0; i < 6; i++)
                    damaged.Box(x - 26 + i * 3, y - 6 + Hash(i, 4) % 8, 5, 2, Honey);
            }
            else if (k == Kind.Wall)
            {
                damaged.Box(x - 6, y - 24, 9, 12, 0);
                Diag(damaged, x - 6, y - 8, 9, -7);
            }
            else
            {
                Diag(damaged, x - 7, y - 2, 11, -14);
                damaged.Line(x + 3, y - 13, x + 8, y - 16, Ink);
            }
            cache[Key(k, true)] = damaged;
        }
    }
}
public sealed partial class Paysage
{
    public (int x, int y) Anchor(Valley v, Site b)
    {
        var cfg = v.Rules.Buildings[b.Kind];
        return (Valley.Left(b.Kind, b.Tile, cfg.Width) * 16 + cfg.Width * 8 - Ox, (Valley.Top(b.Kind, b.Tile, cfg.Height) + cfg.Height) * 16 - Oy);
    }
    void Building(Valley v, Site b)
    {
        var (x, y) = Anchor(v, b);
        var cfg = v.Rules.Buildings[b.Kind];
        var k = b.Kind;
        if (b.Ruin)
        {
            for (int i = 0; i < 7; i++)
            {
                int u = x - 10 + Hash(i, x + Ox) % 19, j = y - 9 + Hash(i, 1) % 8;
                P.Disc(u, j, 5, 2, Ink, 115);
                P.Box(u - 4, j - 2, 7, 2, Motifs.Cedar);
                P.Box(u - 4, j - 3, 5, 1, Motifs.Honey);
            }
            return;
        }
        if (!b.Done)
        {
            int w = cfg.Width * 16, h = cfg.Height * 16, x0 = x - w / 2;
            P.Box(x0, y - h, w, h, Gold, 40);
            for (int d = 0; d < w; d += 6)
            {
                P.Box(x0 + d, y - h, 3, 1, Gold);
                P.Box(x0 + d, y - 1, 3, 1, Gold);
            }
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++)
                    Motifs.Log(P, x0 + 1 + i * (w - 5), y - 8 - j * (h - 5), 4, 8);
            if (b.Progress > 0)
            {
                for (int i = 0; i < w; i += 12)
                {
                    Motifs.Log(P, x0 + i, y - 16, 4, 16);
                    P.Line(x0 + i, y - 14, x0 + Math.Min(w - 1, i + 11), y - 3, Motifs.Honey);
                }
                Motifs.Log(P, x0, y - 8, w, 5);
                if (b.Progress * 2 > v.Needed(b))
                    Motifs.Log(P, x0, y - 15, w, 4);
                if (w > 16)
                    Motifs.Crate(P, x - 5, y - 2);
            }
            Bar(x, y - h - 11, w, b.Progress, v.Needed(b), Gold);
            return;
        }
        if (k == Kind.Fire)
        {
            Hearth(x, y - 8);
            return;
        }
        bool broken = b.Hp < v.Max(b) * 3 / 4;
        bool behind = k != Kind.Wall && v.H.Y - Oy < y && v.H.Y - Oy >= y - 58 && Math.Abs(v.H.X - Ox - x) < cfg.Width * 8 + 13;
        if (k != Kind.Bridge)
            P.Disc(x, y - 3, cfg.Width * 8 + 3, 6, Shadow, 90);
        if (k == Kind.Wall)
        {
            for (int i = -1; i <= 1; i += 2)
                if (v.Sites[b.Tile + i * 64] is { Kind: Kind.Wall or Kind.Gate, Live: true })
                    Motifs.Log(P, x - 3, y + (i < 0 ? -30 : -14), 6, 17);
        }
        P.Draw(A[Motifs.Key(k, broken)], x - 56, y - 74, behind && k != Kind.Bridge ? 96 : 256);
        if (k >= Kind.Smithy)
            Workshop(v, b, x, y);
        if (k == Kind.Gate && b.Locked)
        {
            Motifs.Log(P, x - 6, y - 14, 12, 14);
            P.Box(x - 2, y - 10, 5, 4, Gold);
        }
        if (k == Kind.Store)
        {
            for (int i = 0; i < Math.Min(5, (v.S.Wood + 2) / 3); i++)
                Bundle(x - 13, y - i * 3 - 3, Item.Wood);
            for (int i = 0; i < Math.Min(3, (v.S.Stone + 1) / 2); i++)
                Bundle(x, y - 3 - i * 4, Item.Stone);
            for (int i = 0; i < Math.Min(3, (v.S.Food + 3) / 4); i++)
                Bundle(x + 12, y - 6 - i * 4, Item.Food);
        }
        if (k == Kind.Farm)
        {
            for (int j = 0; j < 4; j++)
                for (int i = 0; i < 4; i++)
                {
                    int u = x - 26 + i * 9, r = y - 8 - j * 10;
                    P.Disc(u, r, 4, 2, Motifs.Umber);
                    int h = 2 + b.Growth / (v.Rules.WorkSeconds * Hz * 20);
                    P.Box(u, r - h, 2, h, C(0x355137));
                    P.Line(u - 3, r - h, u, r - 2, C(0x6cab39));
                    P.Box(u, r - h, 4, 2, h > 4 ? Gold : C(0x94c952));
                }
            P.Feet(A["Poule" + (Frame / 18 % 2)], x + 11 + Frame / 20 % 8, y - 14);
        }
        if (k == Kind.House)
        {
            int count = v.Residents - (v.S.Sites.Any(z => z.Kind == Kind.Hall && z.Live) ? v.Rules.InitialBeds : 0) -
                v.S.Sites.Count(z => z.Kind == Kind.House && z.Live && z.Id < b.Id) * 2;
            for (int i = 0; i < 2; i++)
                P.Box(x - 19 + i * 34, y - 13, 4, 5, i < count ? Gold : Shadow);
        }
        if (k == Kind.Hall && b.Hp >= v.Max(b) * 3 / 4)
        {
            for (int i = 0; i < 4; i++)
            {
                int offset = (Frame / 5 + i * 7) % 27;
                P.Disc(x - 25 + offset / 3, y - 64 - offset, 1 + offset / 6, 1 + offset / 7, C(0xf5dfbf), 100 - offset * 3);
            }
        }
        if (k == Kind.Bridge)
        {
            // Onze madriers articulés autour de la culée ouest. Le paysage reste visible entre les deux rives.
            double angle = v.S.Lift * 1.40 / Valley.LiftSteps;
            int span = (int)Math.Round(64 * Math.Cos(angle)), lift = (int)Math.Round(38 * Math.Sin(angle));
            int pivot = x - 32;
            for (int i = 10; i >= 0; i--)
            {
                int u = pivot + i * span / 11, dy = y - 30 - i * lift / 11;
                int w = Math.Max(3, (i + 1) * span / 11 - i * span / 11);
                Motifs.Log(P, u, dy, w, 29);
                P.Dot(u + 1, dy + 2, Cream);
                P.Dot(u + 1, dy + 26, Cream);
            }
            for (int i = 0; i < 2; i++)
            {
                int j = y - i * 30;
                P.Line(pivot, j - 17, pivot + span - 2, j - 3 - lift, Ink);
                for (int d = 0; d < 12; d++)
                    P.Dot(pivot + (span - 2) * d / 12, j - 17 + (14 - lift) * d / 12, C(0xb5b0a4));
                Motifs.Log(P, pivot - 1, j - 17, 5, 18);
            }
            int ax = pivot + 1, ay = y - 18;
            P.Disc(ax, ay, 6, 6, Ink);
            P.Disc(ax, ay, 4, 4, Motifs.Honey);
            int tx = ax + (int)(Math.Cos(angle * 7) * 7), ty = ay + (int)(Math.Sin(angle * 7) * 7);
            P.Line(ax, ay, tx, ty, Cream);
            P.Disc(tx, ty, 1, 1, Ink);
        }
        if (b.Hp < v.Max(b) && (v.Phase == Phase.Night || broken))
            Bar(x, y + 2, Math.Min(cfg.Width * 16, 32), b.Hp, v.Max(b), C(0xff8750));
    }
    void Bar(int x, int y, int width, int value, int max, uint tint)
    {
        P.Box(x - width / 2 - 1, y - 1, width + 2, 4, Ink);
        P.Box(x - width / 2, y, Math.Clamp(value * width / Math.Max(1, max), 0, width), 2, tint);
    }
    public void Bundle(int x, int y, Item item)
    {
        if (item == Item.Stone)
        {
            P.Disc(x, y - 1, 6, 4, Ink);
            P.Disc(x, y - 2, 5, 3, C(0x8893a2));
            P.Box(x - 2, y - 5, 4, 1, Cream);
        }
        else if (item == Item.Food)
        {
            P.Disc(x, y - 2, 5, 4, Ink);
            P.Box(x - 4, y - 4, 9, 4, Motifs.Honey);
            P.Disc(x - 2, y - 5, 2, 2, C(0xd24439));
            P.Disc(x + 2, y - 5, 2, 2, C(0xddba42));
        }
        else if (item == Item.Ruby)
            P.Feet(A["Rubis0"], x, y);
        else
        {
            Motifs.Log(P, x - 7, y - 5, 14, 6);
            P.Disc(x + 5, y - 3, 3, 3, Motifs.Umber);
            P.Disc(x + 5, y - 3, 2, 2, Motifs.Pine);
            P.Dot(x + 5, y - 3, Motifs.Honey);
        }
    }
}
