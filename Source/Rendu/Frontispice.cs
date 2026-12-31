using static TheLastSettlement.Rendu.Toile;

namespace TheLastSettlement.Rendu;

/// <summary>Illustration du val et lettrage pixel par pixel, sans atlas ni police externe.</summary>
public static partial class Frontispice
{
    static readonly uint Nuit = C(0x0d152b), Lointain = C(0x24254a), Cuivre = C(0x9c4734), Or = C(0xffc85c), Lueur = C(0xffeea2);
    static void Pin(Toile t, int x, int y, int h, uint dark, uint light)
    {
        int top = y - h;
        t.Box(x - (h > 35 ? 1 : 0), top, 1 + h / 25, h, dark);
        for (int n = 0; n < 5; n++)
        {
            int start = top + n * h / 7;
            int length = Math.Max(3, h / 5 + n * h / 32);
            for (int j = 0; j < length; j++)
            {
                int dx = j * (13 + n) / 25;
                int v = start + j;
                t.Box(x - dx, v, 2 * dx + 1, 1, dark);
                if (j > 0 && j < length - 1 && Hash(x + v, n) > 50)
                    t.Box(x + dx - 1, v, 1 + Hash(v, n) % 2, 1, light);
                if (j > 1 && Hash(v, x) > 135)
                    t.Box(x - dx, v, 2, 1, light, 105);
            }
        }
    }
    static void Flamme(Toile t, int x, int y, int r)
    {
        for (int i = r * 4; i >= 4; i--)
            t.Disc(x, y - r, i, i, C(0xff6c20), 6);
        // Silhouette découpée des trois langues de feu.
        for (int j = 0; j < r * 3; j++)
        {
            double f = (double)j / r;
            int u = x + (int)(Math.Sin(f * 2.25 + .7) * f * r * .14);
            int d = (int)(r * Math.Min(1, (3 - f) * .47) * Math.Min(1, .4 + f * 1.3));
            t.Box(u - d, y - j, d * 2 + 1, 1, C(0xf45222));
            int e = (int)(d * .79);
            if (f < 2.55)
                t.Box(u - e, y - j, e * 2 + 1, 1, C(0xffa624));
            e = (int)(d * .65 * (1 - f / 2));
            if (f < 1.95)
                t.Box(x - e, y - j, e * 2 + 1, 1, C(0xffed74));
            e = (int)(d * .41 * (1 - f / 1.4));
            if (f < 1.2)
                t.Box(x - e, y - j, e * 2 + 1, 1, C(0xffffd6));
            if (f > 1 && f < 2.1)
                t.Box(x + (int)(r * .9) - j / 8, y - j, Math.Max(1, (int)((2.1 - f) * r * .56)), 1, Or);
            if (f > .4 && f < 1.7)
                t.Box(x - r + j / 7 - 1, y - j, Math.Max(1, (int)((1.7 - f) * r * .43)), 1, C(0xff6927));
        }
        for (int i = 0; i < 16; i++)
        {
            int dx = Hash(x, i) % (r * 3) - r * 3 / 2, dy = r + Hash(i, y) % (r * 3);
            t.Dot(x + dx, y - dy, i % 2 == 0 ? Or : Lueur);
        }
    }
    public static Toile Icon()
    {
        var t = new Toile(64, 64);
        t.Box(0, 0, 64, 64, Nuit);
        t.Disc(32, 32, 31, 31, Cuivre);
        t.Disc(32, 31, 30, 30, Or);
        t.Disc(32, 31, 29, 29, Nuit);
        t.Disc(32, 31, 27, 27, C(0x294158));
        t.Disc(32, 37, 20, 18, C(0x723c49));
        Pin(t, 16, 43, 28, Nuit, C(0x41706a));
        Pin(t, 46, 42, 32, Nuit, C(0x41706a));
        t.Disc(32, 44, 19, 9, Nuit);
        Flamme(t, 32, 43, 10);
        for (int s = -1; s <= 1; s += 2)
        {
            for (int u = -2; u <= 2; u++)
                t.Line(19, 45 - 4 * s + u, 45, 45 + 4 * s + u, Nuit);
            t.Line(19, 44 - 4 * s, 45, 44 + 4 * s, Cuivre);
            t.Line(19, 43 - 4 * s, 45, 43 + 4 * s, Or);
            t.Disc(32 + 13 * s, 49, 3, 3, Nuit);
            t.Disc(32 + 13 * s, 48, 2, 2, Or);
            t.Dot(32 + 13 * s, 48, Cuivre);
        }
        for (int i = -3; i <= 3; i++)
            t.Box(32 - 3 + Math.Abs(i), 58 + i, 7 - 2 * Math.Abs(i), 1, Or);
        t.Disc(32, 58, 1, 1, Lueur);
        return t;
    }

    static readonly Dictionary<char, int[]> Lettres = new()
    {
        ['T'] = [31, 21, 4, 4, 4, 4, 14],
        ['H'] = [17, 17, 17, 31, 17, 17, 17],
        ['E'] = [31, 17, 16, 30, 16, 17, 31],
        ['L'] = [24, 16, 16, 16, 16, 17, 31],
        ['A'] = [14, 17, 17, 31, 17, 17, 17],
        ['S'] = [15, 16, 16, 14, 1, 1, 30],
        ['M'] = [17, 27, 21, 21, 17, 17, 17],
        ['N'] = [17, 25, 25, 21, 19, 19, 17],
        [' '] = [0, 0, 0, 0, 0, 0, 0]
    };
    static int Lettre(Toile t, string str, int cx, int y, int z, int gap)
    {
        int w = str.Length * (5 * z + gap) - gap, x = cx - w / 2;
        for (int layer = 0; layer < 3; layer++)
        {
            int a = x;
            foreach (char c in str)
            {
                for (int j = 0; j < 7; j++)
                    for (int i = 0; i < 5; i++)
                    {
                        if ((Lettres[c][j] & (16 >> i)) == 0)
                            continue;
                        int u = a + z * i, v = y + j * z;
                        if (layer == 0)
                            t.Box(u - 1, v - 1, z + 2, z + 3 + z / 2, Nuit);
                        else if (layer == 1)
                            t.Box(u, v + Math.Max(1, z / 2), z, z, Cuivre);
                        else
                        {
                            t.Box(u, v, z, z, Mix(C(0xfff2c0), C(0xffb23f), j * 34));
                            if (z >= 3 && (j == 0 || (Lettres[c][j - 1] & (16 >> i)) == 0))
                                t.Box(u, v, z, 1, C(0xffffd9));
                        }
                    }
                a += 5 * z + gap;
            }
        }
        return w / 2;
    }
    static void Cabane(Toile p, int x, int y, int d, bool tower)
    {
        uint roof = C(0x693447), bois = C(0x492c39);
        int h = tower ? d * 3 : d;
        p.Box(x - d, y - h, d * 2, h, Nuit);
        for (int i = 0; i < d * 2 - 2; i += 3)
            p.Box(x - d + i + 1, y - h, 2, h, bois);
        if (tower)
        {
            p.Box(x - d - 2, y - h + d - 2, 2 * d + 4, 3, Nuit);
            p.Line(x - d, y - h + d, x + d, y - 2, Cuivre);
            p.Line(x + d, y - h + d, x - d, y - 2, Cuivre);
            p.Box(x, y - h - 2 * d, 1, 2 * d, Nuit);
            p.Box(x + 1, y - h - 2 * d, 7, 4, C(0xde5642));
            p.Box(x + 8, y - h - 2 * d + 1, 4, 3, C(0xde5642));
        }
        else
        {
            p.Box(x + d / 2, y - h - d, 4, d, Nuit);
            for (int i = 0; i < 12; i++)
                p.Disc(x + d / 2 + 1 + i / 2, y - h - d - 1 - i * 2, 1 + i / 4, 2, C(0xffccb1), 70 - 5 * i);
        }
        for (int i = 0; i < d; i++)
        {
            int half = d - i + 2;
            p.Box(x - half, y - h - i, half * 2 + 1, 1, i == 0 || i == d - 1 ? Nuit : i % 3 == 1 ? bois : roof);
            p.Box(x - half + 1, y - h - i, 2, 1, Cuivre);
        }
        for (int i = -1; i <= 1; i += 2)
        {
            int u = x + i * d / 2, v = y - h + 2;
            p.Disc(u, v + 2, 8, 8, Or, 32);
            p.Disc(u, v + 2, 5, 5, Or, 57);
            p.Box(u - 1, v, 3, 5, Or);
            p.Box(u - 1, v, 2, 3, Lueur);
            p.Box(u - 1, v + 2, 3, 1, Cuivre);
        }
    }
    public static Toile Val(int w, int h, bool wide = false)
    {
        var t = new Toile(w, h);
        int border = wide ? 0 : 22, baseY = h - border;
        int sunX = wide ? w * 72 / 100 : w * 63 / 100;
        int ridge = baseY * 61 / 100, sunY = ridge - (wide ? 19 : 24);
        for (int y = 0; y < baseY; y++)
        {
            int k = y * 256 / ridge;
            var sky = k < 132 ? Mix(C(0x10172d), C(0x393866), k * 255 / 132) : Mix(C(0x393866), C(0xff8c59), Math.Min(256, (k - 132) * 256 / 124));
            t.Box(0, y, w, 1, sky);
        }
        for (int i = 0; i < w * h / 186; i++)
        {
            int x = (Hash(i, 3) * w + Hash(i, 4)) % w, y = Hash(5, i) * ridge / 365;
            t.Dot(x, y, Lueur, 14 + Hash(i, y) % 204);
            if (i % 43 == 0)
            {
                t.Box(x - 1, y, 3, 1, Lueur, 161);
                t.Box(x, y - 1, 1, 3, Lueur, 165);
            }
        }
        int sun = wide ? 12 : 16;
        for (int i = 4 * sun; i > sun; i--)
            t.Disc(sunX, sunY, i, i, C(0xff9969), 5);
        t.Disc(sunX, sunY, sun, sun, Lueur);
        for (int i = 0; i < 34; i++)
        {
            int x = Hash(i, 8) * w / 256, y = ridge / 2 + Hash(i, 72) * ridge / 580;
            int a = Hash(4, i) % 42;
            t.Box(x, y, a, 1, C(0xffbf87), 85);
            if (i % 2 == 0)
                t.Box(x + 4, y - 2, a / 2, 2, C(0xffa871), 44);
        }
        // Les trois crêtes sont tracées à des résolutions distinctes.
        for (int n = 0; n < 3; n++)
        {
            uint c = new[] { C(0x77465f), C(0x4a3756), C(0x2a2e4d) }[n];
            for (int x = 0; x < w; x++)
            {
                double up = Math.Abs(Math.Sin((x - sunX) * .022 + n * .16)) * 17 + (Math.Cos(x * .135 + n * 6.23) + 1) * 4;
                int y = ridge + (n * 9) - (int)(up * (wide ? .74 : 1.32)) + Hash(x, n) % 3;
                t.Box(x, y, 1, baseY - y, c);
                if (n == 0 && up > 19 && x % 9 != 0)
                    t.Box(x, y, 1, 1 + Hash(x, 6) % 3, C(0xffaf8a), 135);
            }
        }
        for (int i = 0; i < w; i += 3)
        {
            int h1 = 8 + Hash(i, 18) % 10;
            Pin(t, i, ridge + 18 + (int)(Math.Sin(i * .048) * 4), h1, C(0x222741), C(0x33324e));
        }
        int water = baseY * 78 / 100;
        for (int y = water; y < baseY; y++)
        {
            int a = y - water;
            t.Box(0, y, w, 1, Mix(C(0x885067), C(0x193148), a * 256 / (baseY - water)));
            for (int i = 0; i < 18; i++)
            {
                int l = Hash(i, y) % 15;
                t.Box(Hash(i + 20, y) * w / 256, y, l, 1, Nuit, 50 + Hash(y, i) % 80);
            }
            int u = sunX + Hash(y, 50) % 24 - 12;
            t.Box(u - 8, y, 9 + Hash(y, 14) % 23, 1, Or, 56 + Hash(y, 30) % 136);
        }
        int camp = wide ? w - 63 : w * 81 / 100;
        for (int x = 0; x < w; x++)
        {
            int far = ridge + 21 + (int)(Math.Sin(x * .028) * 4);
            int y = water + (int)(Math.Cos(x * .051) * 3);
            if (x < sunX - 45 || x > sunX + 30)
                t.Box(x, far, 1, y - far + 1, C(0x26263b));
            if (x > sunX + 31)
                t.Box(x, y - 4, 1, 12, Nuit);
        }
        for (int i = -2; i <= 2; i++)
        {
            int x = camp + i * 24;
            if (i == -1 || i == 0 || i == 1)
                Cabane(t, x, water - 2 + 4 * Math.Abs(i), i == 0 ? 13 : 8, i == 1);
            else
                Pin(t, x, water + 2, 23 + Hash(i, 1) % 15, Nuit, Lointain);
        }
        for (int i = 0; i < w; i++)
        {
            int y = baseY - 8 - (int)(Math.Sin(.041 * i) * 3 + Math.Max(0, sunX - i) * .095);
            t.Box(i, y, 1, h - y, Nuit);
            if (Hash(i, 14) < 90)
                t.Box(i, y - 1 - Hash(i, 29) % 4, 1, 5, Nuit);
        }
        for (int i = 0; i < 18; i++)
        {
            int x = i * w / 60;
            int a = 24 + (w / 4 - x) * 2 / 5 + Hash(x, 19) % 18;
            Pin(t, x, baseY - 12, a, Nuit, C(0x283b54));
        }
        for (int i = 0; i < 6; i++)
            Pin(t, w - i * 7, baseY - 4, baseY / 2 + 14 - i * 9, Nuit, C(0x21344a));
        if (!wide)
        {
            int x = w * 34 / 100, y = baseY - 19;
            t.Disc(x, y + 4, 23, 7, Nuit);
            Flamme(t, x, y, 5);
            for (int i = -1; i <= 1; i += 2)
                t.Line(x - 9, y + i * 3, x + 9, y - i * 3, Cuivre);
        }
        int cx = wide ? w * 32 / 100 : w / 2;
        int z = wide ? 3 : Math.Clamp(Math.Min(w / 82, h / 45), 2, 5);
        int ty = wide ? 18 : Math.Max(16, h / 8), small = wide ? 2 : Math.Max(2, z / 2);
        int a0 = Lettre(t, "THE LAST", cx, ty, small, small + 1);
        int my = ty + 3 * small + 1;
        for (int dir = -1; dir <= 1; dir += 2)
        {
            int a = cx + dir * (a0 + 9), b = a + dir * z * 9;
            t.Line(a, my, b, my, Or);
            t.Disc(a, my, 2, 2, Or);
            t.Dot(a, my, Lueur);
            t.Dot(b + 3 * dir, my, Or);
        }
        Lettre(t, "SETTLEMENT", cx, ty + 7 * small + 7, z, z + 1);
        return t;
    }
}
