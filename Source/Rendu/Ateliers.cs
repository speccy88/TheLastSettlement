using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;
namespace TheLastSettlement.Rendu;

public sealed partial class Paysage
{
    public void Workshop(Valley v, Site site, int x, int y)
    {
        void Rock(int u, int r, int w = 9)
        {
            P.Box(u, r, w, 6, Ink);
            P.Box(u + 1, r + 1, w - 1, 5, C(0x65697e));
            P.Box(u + 1, r + 1, w - 2, 3, C(0xa1aaa9));
            P.Box(u + 1, r + 1, w - 3, 1, C(0xdbd7b5));
            P.Dot(u + 2, r + 2, C(0xb8babc));
        }
        switch (site.Kind)
        {
            case Kind.Smithy:
                for (int i = 0; i < 5; i++)
                    Rock(x - 19, y - 43 - i * 5, 11);
                P.Box(x - 20, y - 66, 13, 4, Ink);
                P.Box(x - 19, y - 65, 11, 1, C(0xc7aca0));
                P.Disc(x - 9, y - 12, 9, 11, Ink);
                P.Box(x - 15, y - 15, 13, 9, C(0xbc402c));
                Flame(x - 9, y - 6, Frame, 1);
                Motifs.Log(P, x + 6, y - 11, 12, 12);
                P.Box(x + 7, y - 16, 10, 7, Ink);
                P.Box(x + 2, y - 18, 20, 4, C(0x575067));
                P.Box(x + 1, y - 18, 22, 1, C(0xc7bdab));
                if (site.Active > 0)
                    for (int i = 0; i < 15; i++)
                    {
                        int t = (Frame + i * 3) % 24;
                        P.Dot(x + 12 + (i % 2 == 0 ? -t : t) / 2, y - 19 - t + Hash(i, 0) % 4, i % 2 == 0 ? Gold : C(0xff5429));
                    }
                break;
            case Kind.Mill:
                int ax = x + (X(site.Tile) < Bank(Y(site.Tile)) ? 24 : -24), ay = y - 11;
                P.Disc(ax, ay, 17, 17, Ink);
                P.Disc(ax, ay, 16, 16, Motifs.Cedar);
                P.Disc(ax, ay, 13, 13, C(0x243441));
                for (int i = 0; i < 10; i++)
                {
                    double theta = i * Math.PI / 5 + (v.MillActive ? Frame * .017 : 0);
                    int q = ax + (int)(Math.Cos(theta) * 15), r = ay + (int)(Math.Sin(theta) * 15);
                    P.Line(ax, ay, q, r, Motifs.Honey);
                    P.Line(ax, ay + 1, q, r + 1, Motifs.Cedar);
                    P.Box(q - 2, r - 2, 5, 4, Motifs.Umber);
                    P.Box(q - 1, r - 1, 4, 2, Motifs.Pine);
                    if (v.MillActive)
                        P.Dot(ax + i - 4, ay + 18 + Hash(i, Frame / 5) % 4, C(0xa8e2e9));
                }
                P.Disc(ax, ay, 4, 4, Ink);
                P.Disc(ax, ay, 3, 3, Gold);
                break;
            case Kind.RockWall:
                for (int j = 0; j < 4; j++)
                {
                    Rock(x - 8, y - j * 6 - 6, j % 2 == 0 ? 10 : 6);
                    Rock(x + (j % 2 == 0 ? 2 : -2), y - j * 6 - 6, j % 2 == 0 ? 6 : 10);
                }
                Rock(x - 8, y - 29, 6);
                Rock(x + 2, y - 29, 6);
                break;
            case Kind.Keep:
                for (int i = -1; i <= 1; i += 2)
                {
                    for (int j = 0; j < 9; j++)
                        Rock(x + i * 18 - 6, y - j * 6 - 6, 12);
                    Rock(x + i * 18 - 6, y - 59, 5);
                    Rock(x + i * 18 + 1, y - 59, 5);
                    P.Box(x + i * 18 - 1, y - 32, 3, 10, Ink);
                }
                for (int i = -2; i <= 2; i++)
                    Rock(x + i * 9 - 4, y - 39, 9);
                P.Disc(x, y - 48, 8, 5, Ink);
                P.Disc(x, y - 48, 6, 3, Motifs.Honey);
                P.Line(x - 14, y - 43, x, y - 49, Motifs.Pine);
                P.Line(x, y - 49, x + 14, y - 43, Motifs.Pine);
                P.Line(x - 14, y - 43, x + 14, y - 43, Cream);
                P.Box(x - 1, y - 54, 3, 17, Ink);
                P.Box(x, y - 54, 1, 17, Hurt);
                if (site.Active > v.Rules.KeepPeriod - 6)
                    P.Disc(x, y - 36, 3, 3, Gold);
                break;
        }
        if (site.Hp < v.Max(site) * 3 / 4)
            for (int i = 0; i < 5; i++)
                P.Line(x - 4 + i % 2 * 4, y - 22 + i * 4, x + i % 2 * 3, y - 18 + i * 4, Ink);
    }
    void Source(Valley v)
    {
        int x = Px(Valley.Seals[1]) - Ox, y = Py(Valley.Seals[1]) - Oy;
        for (int i = 0; i < 3; i++)
        {
            int t = Valley.Seals[i], u = Px(t) - Ox, r = Py(t) - Oy;
            bool on = (v.S.Seals & (1 << i)) == 0;
            P.Line(x, y + 49, u, r, on ? Hurt : Mint);
            P.Disc(u, r, 11, 6, Ink);
            P.Disc(u, r - 3, 9, 5, C(0x78627c));
            P.Disc(u, r - 3, 6, 3, Ink);
            if (!on)
                continue;
            for (int j = 0; j < 15; j++)
            {
                int w = 1 + (7 - Math.Abs(j - 7)) * 2 / 3;
                P.Box(u - w, r - 20 + j, 2 * w + 1, 1, C(0xd73c61));
                P.Dot(u - w, r - 20 + j, Gold);
            }
            lights.Add((u, r - 9, 30));
        }
        P.Disc(x, y + 49, 16, 11, Ink);
        P.Disc(x, y + 49, 13, 9, v.S.Sealed ? Mint : C(0xa34163));
        for (int i = 0; i < 12; i++)
        {
            double a = i * .53 + Frame * .04;
            P.Disc(x + (int)(Math.Cos(a) * i), y + 49 + (int)(Math.Sin(a) * i * .65), 2, 2, v.S.Sealed ? Cream : Ink);
        }
    }
}
