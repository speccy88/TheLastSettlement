using static TheLastSettlement.Rendu.Toile;
using static TheLastSettlement.Colonie.Plan;
namespace TheLastSettlement.Rendu;

public sealed partial class Motifs
{
    void PrepareTrees()
    {
        // Sous les épines, le couvert et ses teintes viennent du bois du profil.
        for (int variant = 0; variant < 4; variant++)
        {
            var p = new Toile(46, 58);
            var bark = C(0x3c2630);
            p.Disc(23, 52, 10, 4, bark);
            p.Box(16, 30, 14, 23, bark);
            p.Box(18, 34, 10, 18, C(0x995336));
            p.Box(18, 37, 3, 15, C(0xd48346));
            p.Box(24, 38, 3, 15, C(0x623331));
            p.Line(13, 54, 19, 49, C(0x69332b));
            p.Line(32, 54, 27, 50, C(0x69332b));
            int dark = variant == 1 ? 9 : 0;
            uint outline = C(0x162a2b), leaf = C(variant == 2 ? 0x487a3d : 0x25694a);
            var source = this["feuilles"];
            for (int layer = 0; layer < 4; layer++)
            {
                int x = 22 + (variant == 3 ? layer - 1 : 0), y = 36 - layer * 9, w = 21 - layer * 4;
                for (int j = -10; j <= 8; j++)
                    for (int i = -w; i <= w; i++)
                    {
                        int n = Hash((i + 28) / 3, layer * 5 + variant);
                        int b = 8 - Math.Abs(i) * 4 / w - n % 4;
                        int top = -12 + Math.Abs(i) * 14 / w;
                        if (j > b || j < top)
                            continue;
                        var c = source.Get((i + 24) % source.W, (j + layer * 9 + 12) % source.H);
                        c = Mix(c, leaf, 78);
                        int hi = (j < top + 4 ? 26 : j < b - 3 ? 6 : -9) + n % 15 - i / 2 - dark;
                        if (j < b - 3 && Hash(i / 2, j / 2) % 5 == 0)
                            hi += 22;
                        var v = Tone(c, hi, hi, hi / 2 + (variant == 1 ? 7 : 0));
                        p.Dot(x + i, y + j, j == b || j == top || Math.Abs(i) == w ? outline : v);
                    }
                for (int i = 0; i < w; i += 4)
                {
                    int xx = x - w / 2 + i;
                    p.Line(xx, y - 4 + Hash(xx, y) % 4, xx - 2, y - 1 + Hash(xx, y) % 4, C(variant == 2 ? 0x9ac449 : 0x60ab55));
                }
            }
            if (variant == 1)
                p = p.Resize(38, 48);
            if (variant == 3)
                p = p.Resize(33, 43);
            cache["pin" + variant] = p;
        }
        var bush = this["buisson"].Map(c => G(c) > 145 && R(c) < 96 ? 0u : c);
        for (int i = 0; i < 4; i++)
        {
            int x = 3 + i * 3, y = 6 + Hash(i, 1) % 6;
            bush.Disc(x, y, 2, 2, C(0x79213c));
            bush.Disc(x, y - 1, 1, 1, C(0xfa5550));
            bush.Dot(x, y - 2, C(0xffd56a));
        }
        cache["baies"] = bush;
        var stump = new Toile(21, 10);
        stump.Disc(10, 5, 9, 4, barkDark);
        stump.Disc(10, 4, 7, 3, C(0xb0683e));
        stump.Disc(10, 3, 7, 2, C(0xedac56));
        stump.Disc(10, 3, 4, 1, C(0xac5739));
        stump.Dot(11, 3, C(0xffdd8a));
        cache["souche"] = stump;
        var rock = new Toile(23, 19);
        for (int i = 0; i < 3; i++)
        {
            int x = 11 + (i == 1 ? -5 : i == 2 ? 5 : 0), y = i == 0 ? 7 : 12;
            rock.Disc(x, y, 6, 6, C(0x2d3147));
            rock.Disc(x, y - 1, 5, 5, C(0x5d6176));
            rock.Disc(x - 1, y - 2, 4, 3, C(0x969491));
            rock.Box(x - 3, y - 5, 5, 2, C(0xe0d8b0));
            rock.Box(x - 4, y - 3, 2, 2, C(0xc4bdac));
        }
        cache["roc"] = rock;
    }
    static readonly uint barkDark = C(0x462939);
}

public sealed partial class Paysage
{
    readonly Toile grass = new(1024, 1024);
    bool groundReady;
    static double PathDepth(int x, int y)
    {
        int gx = x / 16, gy = y / 16;
        double d = 45;
        for (int j = gy - 1; j <= gy + 1; j++)
            for (int i = gx - 1; i <= gx + 1; i++)
            {
                int t = Id(i, j);
                if (t < 0 || !Trail(t))
                    continue;
                d = Math.Min(d, Math.Sqrt(Sq(x - i * 16 - 8, y - j * 16 - 8)));
            }
        d = Math.Min(d, Math.Sqrt(Sq(x - Px(Fire), y - Py(Fire))) - 20);
        d = Math.Min(d, Math.Sqrt(Sq(x - Px(Home), y - Py(Home))) - 12);
        return d;
    }
    void PrepareGround()
    {
        for (int y = 0; y < 1024; y++)
            for (int x = 0; x < 1024; x++)
            {
                int q = Hash(x / 2, y / 2), k = Hash(x, y);
                double a = Math.Sin(x / 19.0) + Math.Cos(y / 11.0) + Math.Sin((x + y) / 24.0) + Math.Cos((x - 2 * y) / 41.0);
                int v = (int)(a * 4) + q % 5;
                uint lawn = A["herbe"].Get(x % 16, y % 16);
                lawn = Tone(lawn, 9 + v, 1 + v, -8 + v / 2);
                double d = PathDepth(x, y) + (Hash(x / 5, y / 5) % 6) * .55 + q % 3 * .58;
                if (d < 16)
                {
                    uint road = Tone(A["chemin"].Get(x % 16, y % 16), 46 + q % 9, 21 + v / 2, 8);
                    lawn = Mix(lawn, road, d < 11 ? 224 : d < 13 ? 176 : d < 14 ? 122 : 58);
                    if (d < 11 && k < 6)
                        lawn = Tone(lawn, -27, -19, -9);
                }
                grass.Dot(x, y, lawn);
            }
        for (int j = 0; j < 64; j++)
            for (int i = 0; i < 64; i++)
            {
                int t = Id(i, j);
                if (Water(t))
                    continue;
                int n = Hash(i, j);
                int x = 16 * i, y = 16 * j;
                if (Trail(t))
                {
                    if (n % 3 == 0)
                    {
                        grass.Disc(x + 7, y + 8, 3, 1, C(0x674345), 80);
                        grass.Box(x + 5, y + 6, 4, 2, C(0xf1ce8e), 123);
                    }
                    continue;
                }
                if (n % 8 == 0)
                    grass.Draw(A["touffe"], x, y, 90);
                if (n < 70)
                    for (int k = 0; k < 6; k++)
                    {
                        int px = x + Hash(i + k, j) % 15, py = y + Hash(j + k * 4, i) % 15;
                        grass.Box(px, py, 3, 1, C(0x2f6736), 180);
                        grass.Line(px - 1, py - 2, px, py - 1, C(0x357c39));
                        grass.Line(px + 2, py - 3, px + 1, py - 1, C(0xa3ca4f));
                    }
                if (n > 240)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int u = x + k * 4 + 2, v = y + (k % 2) * 4 + 3;
                        grass.Box(u, v, 1, 4, C(0x2b633d));
                        grass.Box(u - 1, v - 1, 3, 2, n % 2 == 1 ? C(0xf7edbb) : C(0xff915e));
                        grass.Dot(u, v, C(0xfada62));
                    }
                }
            }
        groundReady = true;
    }
    void Shore()
    {
        if (!groundReady)
            PrepareGround();
        for (int y = 0; y < P.H; y++)
        {
            int wy = y + Oy;
            if (wy >= 1024)
                break;
            Array.Copy(grass.Data, wy * 1024 + Ox, P.Data, y * P.W, Math.Min(P.W, 1024 - Ox));
            int row = wy / 16, bx = Bank(row), left = bx * 16 - Ox, right = left + 64;
            if (left > P.W + 12 || right < -12)
                continue;
            int rough = Hash(wy / 5, 5) % 4 - 2;
            int a = left + rough, b = right - rough;
            int diff = Bank(row + 1) - bx;
            if (wy % 16 >= 8)
            {
                a += diff * (wy % 16 - 8);
                b += diff * (wy % 16 - 8);
            }
            if (wy % 16 < 8)
            {
                int h = (Bank(row - 1) - bx) * (8 - wy % 16);
                a += h;
                b += h;
            }
            for (int x = a; x < b; x++)
            {
                int dx = Math.Min(x - a, b - x - 1), t = Frame / 4 + wy;
                int u = x + Ox;
                uint p = (active ? flow : A["eau"]).Get(u % 16, wy % 16);
                p = Tone(p, -14, 19 + (int)(5 * Math.Cos(t / 9.0)), 9);
                if (dx < 9)
                    p = Mix(p, C(0x34c2c2), (9 - dx) * 17);
                if (Hash(u / 7, t / 9) < 22 && t % 9 == 0)
                    p = Mix(p, C(0xa9f4ed), 150);
                P.Dot(x, y, p);
            }
            foreach (int s in new[] { -1, 1 })
            {
                int x = s == -1 ? a : b;
                for (int k = -5; k <= 4; k++)
                {
                    int n = Hash(wy / 4, k);
                    uint v = k switch
                    {
                        -5 => C(0x83e5e5),
                        -4 => C(0xb3fff2),
                        -3 => C(0x243c50),
                        -2 => C(0x554441),
                        -1 => C(0x825441),
                        0 => C(0xc1934f),
                        1 => C(0x274e36),
                        2 => C(0x4c8434),
                        _ => C(0x9ab846)
                    };
                    P.Dot(x + k * s, y, v, k >= 3 || k == -5 ? n / 2 + 36 : k == -4 ? 115 + Hash(wy / 6, Frame / 10) % 123 : 256);
                }
                if (Hash(0, wy) % 18 == 0)
                    for (int r = 0; r < 5; r++)
                        P.Line(x + s * (r + 2), y, x + s * (r + 1), y - 3 - Hash(wy, r) % 6, r % 2 == 0 ? C(0x305630) : C(0xc3c350));
            }
        }
    }
}
