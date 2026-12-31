using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;

namespace TheLastSettlement.Rendu;

public sealed partial class Paysage
{
    // Draw back-to-front. Only the foreground pixels hiding a character
    // fade out. A whole tree or roof no longer blinks on contact.
    byte[] sight;
    void ClearSight()
    {
        if (sight?.Length != P.Data.Length)
            sight = new byte[P.Data.Length];
        else
            Array.Clear(sight);
    }
    void KeepVisible(Valley v, Body actor)
    {
        if (actor is Foe { Flying: true })
            return;
        var pos = Position(actor);
        int x = pos.x - Ox, y = pos.y - Oy - 7;
        bool chief = actor is Foe { Role: Role.Chief };
        if (chief)
            y -= 6;
        if (actor is Worker a && v.Posted(a))
        {
            (x, y) = Anchor(v, v.Sites[a.Target]);
            y -= 44;
        }
        int r = chief ? 25 : 17;
        int center = actor is Worker ? 175 : 224;
        int left = Math.Max(0, x - r), right = Math.Min(P.W - 1, x + r);
        for (int j = Math.Max(0, y - r); j <= Math.Min(P.H - 1, y + r); j++)
        {
            int row = j * P.W;
            for (int i = left; i <= right; i++)
            {
                int remain = r * r - Sq(i - x, j - y);
                if (remain > 0)
                    sight[row + i] = (byte)Math.Max(sight[row + i], Math.Min(center, remain * 410 / (r * r)));
            }
        }
    }

    // Local clocks run on simulation time. Pause and slow planning preserve
    // the positions, and the effect never draws from the gameplay RNG.
    void RiverLife()
    {
        if (Ox + P.W < 585 || Ox > 748)
            return;
        for (int i = 0; i < 7; i++)
        {
            int t = (Frame + 427 * i) % 2600;
            int y = 1050 - t * 11 / 25;
            if (y < 6 || y > 1016 || y < Oy - 9 || y > Oy + P.H + 9)
                continue;
            int row = y / 16;
            int bend = Bank(row + 1) - Bank(row);
            int x = Bank(row) * 16 + 33 + bend * (y % 16);
            x += (int)(11 * Math.Sin(t * .03 + i * 2));
            x -= Ox;
            y -= Oy;
            int fin = (int)Math.Round(Math.Sin(t * .17) * 1.5);
            P.Disc(x + 1, y + 1, 2, 4, Shadow, 50);
            P.Disc(x, y, 1, 3, Ink, 85);
            P.Box(x - 1 + fin, y + 4, 3, 1, Shadow, 115);
            P.Dot(x, y - 2, Cream, 115);
            if (t % 155 < 24)
            {
                int age = t % 155;
                int cy = y + age / 2;
                P.Box(x - 3 - age / 3, cy, 3, 1, Mint, 172 - 6 * age);
                P.Box(x + 1 + age / 3, cy, 3, 1, Mint, 172 - 6 * age);
            }
        }
    }

    void Breeze(Valley v)
    {
        bool day = v.Phase == Phase.Day;
        // Drifting needles by day, a few points of light in the grass after dusk.
        for (int j = (Oy - 84) / 72; j <= (Oy + P.H + 54) / 72; j++)
            for (int i = (Ox - 104) / 86; i <= (Ox + P.W + 22) / 86; i++)
            {
                int n = Hash(i, j + v.S.Day);
                int age = (Frame + n * 11) % (day ? 560 : 380);
                if (age >= (day ? 171 : 90))
                    continue;
                int x = i * 86 + n % 58 - Ox, y = j * 72 + n % 57 - Oy;
                if (day)
                {
                    x += age / 3 + (int)(6 * Math.Sin(age * .039 + n));
                    y += age / 5 + (int)(3 * Math.Cos(age * .07));
                }
                else
                {
                    x += (int)(5 * Math.Sin(age * .058 + n));
                    y -= age / 10;
                }
                if ((uint)x >= P.W || (uint)y >= P.H || sight[x + y * P.W] != 0)
                    continue;
                int tile = At(x + Ox, y + Oy);
                if (tile < 0 || Water(tile) || v.Sites[tile] != null || Trail(tile))
                    continue;
                if (day)
                {
                    int a = Math.Min(200, Math.Min(age, 171 - age) * 7);
                    int dir = age / 17 % 2 == 0 ? 1 : -1;
                    P.Box(x - 1, y + 1, 3, 1, Shadow, a / 2);
                    P.Box(x - 1, y, 3, 1, n % 3 == 0 ? C(0xdb943a) : C(0xb1cc4d), a);
                    P.Dot(x + dir, y - 1, Cream, a);
                }
                else
                {
                    int a = Math.Min(age, 90 - age) * 5;
                    P.Disc(x, y, 3, 3, Gold, a / 9);
                    P.Disc(x, y, 1, 1, C(0xf0ee7f), a / 3);
                    P.Dot(x, y, Cream, a);
                }
            }
    }
}
