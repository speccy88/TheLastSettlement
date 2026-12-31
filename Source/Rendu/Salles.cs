using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;

namespace TheLastSettlement.Rendu;

public sealed partial class Paysage
{
    // Static scenery is composed once per room. The animated layers share
    // the same tile coordinates as doors, fighters and the interaction test.
    readonly Dictionary<Place, Toile> rooms = [];
    const int RoomX = 224, RoomY = 128;
    static readonly uint DuskStone = C(0x302a45), ColdStone = C(0x756b7a), Jade = C(0x57d7be);
    static void Rock(Toile t, int x, int y, int w, int h, uint color)
    {
        t.Box(x - w + 2, y - h, w * 2 - 3, h + 2, Ink);
        t.Box(x - w, y - h + 3, w * 2 + 1, h - 2, Ink);
        t.Box(x - w + 1, y - h + 3, w * 2 - 1, h - 3, color);
        t.Box(x - w + 3, y - h + 1, w * 2 - 5, 3, Tone(color, 18, 19, 22));
        t.Box(x - w + 1, y - h + 3, 2, h - 5, Tone(color, 10, 11, 14));
        t.Box(x + w - 2, y - h + 4, 2, h - 4, Ink, 90);
        t.Box(x - w + 1, y - 2, w * 2 - 1, 2, Ink, 95);
        t.Dot(x - 1, y - h + 1, Tone(color, 45, 44, 39));
    }
    static void Crystal(Toile t, int x, int y, int height, uint color)
    {
        int w = Math.Max(2, height / 5);
        t.Disc(x, y - height / 2, height, height, color, 18);
        t.Disc(x, y - height / 2, height / 2, height / 2, color, 39);
        for (int j = 0; j < height; j++)
        {
            int h = Math.Min(Math.Min(j + 1, height - j), w);
            int u = x + (height - j) / 5;
            t.Box(u - h, y - j, 2 * h, 1, Mix(color, Ink, 120));
            t.Box(u - h, y - j, h, 1, color);
            if (j > height / 2)
                t.Dot(u - h, y - j, Cream);
        }
        t.Box(x + height / 5 - 1, y - height + 1, 3, 1, Cream);
    }
    static void RuneRing(Toile t, int x, int y, int rx, int ry, uint tint)
    {
        for (int i = 0; i < 420; i++)
        {
            double angle = Math.Tau * i / 420;
            int u = (int)Math.Round(Math.Cos(angle) * rx), r = (int)Math.Round(Math.Sin(angle) * ry);
            t.Dot(x + u, y + r + 1, Ink);
            t.Dot(x + u, y + r, tint);
        }
    }
    static void RoomFloor(Toile t, Place room, int x, int y)
    {
        int n = Hash(x / 16, y / 16);
        if (room == Place.Hall)
        {
            for (int i = 0; i < 4; i++)
            {
                int h = Hash(x, y + i);
                t.Box(x, y + i * 4, 16, 4, C(0x6e4143));
                t.Box(x, y + i * 4, 16, 3, Mix(C(0x905039), C(0xcf8054), h / 2));
                t.Box(x + h % 11, y + i * 4, 4, 1, Motifs.Pine, 100);
                if (h < 63)
                {
                    t.Box(x, y + i * 4, 1, 4, Motifs.Umber, 144);
                    t.Dot(x + 2, y + i * 4 + 1, Motifs.Umber);
                }
            }
            return;
        }
        uint color = room == Place.Source ? C(0x443452) : room == Place.Mine ? C(0x594c50) : C(0x455060);
        t.Box(x, y, 16, 16, Mix(color, DuskStone, n / 3));
        t.Box(x, y, 16, 1, Ink, 66);
        t.Box(x, y + 1, 16, 1, ColdStone, 61);
        t.Box(x, y, 1, 16, Ink, 55);
        for (int k = 0; k < 6; k++)
        {
            int u = x + Hash(y + k, n) % 14, r = y + Hash(x + k, n) % 13 + 2;
            t.Box(u, r, 2, 1, ColdStone, 60);
            if (k < 2)
                t.Box(u, r + 1, 2, 1, Ink, 95);
        }
        if (n < 28)
            for (int i = 0; i < 7; i++)
                t.Box(x + i, y + (n + i * 2 / 3) % 14, 2, 1, Ink, 115);
    }
    static void Rug(Toile t, int x, int y, int w, int h)
    {
        t.Box(x - 1, y, w + 2, h + 2, Motifs.Umber);
        t.Box(x, y, w, h, C(0x87273e));
        t.Edge(x + 2, y + 2, w - 4, h - 4, Motifs.Honey);
        t.Edge(x + 5, y + 5, w - 10, h - 10, C(0xd15044));
        for (int i = 0; i < w; i += 3)
        {
            t.Box(x + i, y - 2, 1, 3, Motifs.Pine);
            t.Box(x + i, y + h - 1, 1, 3, Motifs.Pine);
        }
        for (int j = 9; j < h - 7; j += 10)
            for (int i = 10; i < w - 7; i += 10)
            {
                t.Dot(x + i, y + j, Motifs.Honey);
                t.Box(x + i - 1, y + j - 1, 3, 1, C(0xbe4352));
            }
    }
    static void Tracks(Toile t, int x, int y, int length, bool vertical)
    {
        for (int i = 0; i < length; i += 7)
            Motifs.Log(t, x + (vertical ? -7 : i), y + (vertical ? i : -7), vertical ? 15 : 3, vertical ? 3 : 15);
        for (int s = -5; s <= 5; s += 10)
        {
            int u = x + (vertical ? s : 0), r = y + (vertical ? 0 : s);
            t.Box(u - 1, r, vertical ? 3 : length, vertical ? length : 3, Ink);
            t.Box(u, r, vertical ? 1 : length, vertical ? length : 1, C(0xb8a692));
        }
    }
    static void HallTrim(Toile t)
    {
        int x = RoomX, y = RoomY;
        Rug(t, x - 41, y - 30, 82, 61);
        for (int i = -1; i <= 1; i += 2)
        {
            int u = x + i * 30;
            t.Box(u - 12, y - 93, 24, 20, Motifs.Umber);
            t.Box(u - 10, y - 91, 20, 16, C(0x417c9a));
            t.Box(u - 10, y - 91, 20, 8, C(0x84b0c7));
            t.Box(u - 1, y - 91, 2, 16, Motifs.Umber);
            t.Box(u - 10, y - 84, 20, 2, Motifs.Umber);
            Motifs.Log(t, u - 13, y - 75, 26, 3);
            t.Box(u - 14, y - 93, 5, 18, C(0x90263f));
            t.Box(u + 9, y - 93, 5, 18, C(0x90263f));
            Motifs.Crate(t, x + i * 109, y + 64);
            Motifs.Crate(t, x + i * 105, y + 56);
            Motifs.Log(t, x + i * 114 - 3, y - 50, 7, 103);
            for (int j = 0; j < 4; j++)
                t.Box(x + i * 114 - 4, y - 42 + 27 * j, 9, 3, Motifs.Umber);
        }
        t.Box(x - 9, y - 94, 18, 24, C(0x164353));
        t.Box(x - 8, y - 93, 16, 22, C(0x166066));
        for (int i = 0; i < 4; i++)
        {
            t.Line(x - i, y - 79 + i, x, y - 87, Gold);
            t.Line(x + i, y - 79 + i, x, y - 85, Motifs.Honey);
        }
        Motifs.Log(t, x - 11, y - 95, 22, 3);
    }
    Toile Room(Place room)
    {
        if (rooms.TryGetValue(room, out var original))
            return original;
        var t = new Toile(RoomX * 2, RoomY * 2);
        int cx = RoomX, cy = RoomY;
        bool hall = room == Place.Hall, source = room == Place.Source, mine = room == Place.Mine;
        uint abyss = C(0x101222);
        Array.Fill(t.Data, abyss);
        if (!hall)
        {
            for (int i = 0; i < 780; i++)
            {
                int x = Hash(i, 85) * t.W / 256, y = Hash(i, 78);
                int radius = Math.Max(Math.Abs(x - cx), Math.Abs(y - cy) + 20);
                if (radius is < 86 or > 203)
                    continue;
                t.Disc(x, y, 6 + i % 8, 6 + i % 6, Mix(abyss, DuskStone, Math.Max(0, 210 - radius)));
            }
            for (int i = -1; i <= 1; i += 2)
                for (int j = -3; j <= 3; j++)
                {
                    int x = cx + i * (129 + Hash(i, j) % 19), y = cy + j * 32;
                    Rock(t, x, y, Hash(j, i) % 9 + 9, 12 + Hash(j, i) % 13, DuskStone);
                    if ((i + j) % 3 != 0)
                        continue;
                    for (int n = 0; n < 3; n++)
                        Crystal(t, x + n * 4 - 3, y - 6, 9 + Hash(i + n, j) % 12,
                            source ? C(0xcd538e) : mine ? C(0xd58950) : Jade);
                }
        }
        for (int j = 26; j <= 37; j++)
            for (int i = 24; i <= 40; i++)
            {
                int x = cx + (i - 32) * 16 - 8, y = cy + (j - 32) * 16 - 8;
                if (Valley.Inside(room, Id(i, j)))
                    RoomFloor(t, room, x, y);
                else if (hall)
                {
                    for (int b = 0; b < 3; b++)
                        Motifs.Log(t, x, y + 5 * b, 16, 6);
                    if (j == 37 || j == 26)
                        t.Box(x, y + 12, 16, 4, Ink, 154);
                }
                else
                {
                    uint stone = mine ? C(0x60515a) : source ? C(0x624868) : C(0x515371);
                    t.Box(x, y, 16, 16, DuskStone);
                    for (int b = 0; b < 3; b++)
                    {
                        int h = Hash(i + b, j) % 19;
                        Rock(t, x + 7, y + 4 + 5 * b, 8, 6, Tone(stone, h, h, h));
                    }
                    if (j == 37 || j == 26 || i == 24 || i == 40)
                        t.Box(x, y + 12, 16, 4, Ink, 94);
                }
            }
        if (hall)
            HallTrim(t);
        else if (source)
        {
            for (int r = 0; r < 4; r++)
                RuneRing(t, cx, cy - 15, 88 - r * 7, 57 - r * 5, r == 1 ? C(0xa36962) : C(0x78455e));
            for (int i = 0; i < 24; i++)
            {
                int x = cx + (int)(Math.Cos(i * Math.Tau / 24) * 78), y = cy - 15 + (int)(Math.Sin(i * Math.Tau / 24) * 49);
                t.Disc(x, y, 4, 3, Ink);
                t.Disc(x, y - 1, 3, 2, C(0x975e66));
                t.Dot(x, y - 2, Gold);
            }
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    int u = cx + i * 111, r = cy + j * 60 - 6;
                    for (int n = 0; n < 4; n++)
                        Rock(t, u, r - 5 * n, n % 3 == 0 ? 8 : 6, 7, C(0x744464));
                    Crystal(t, u, r - 21, 13, C(0xeb6d92));
                }
        }
        else
        {
            if (mine)
            {
                Tracks(t, cx - 46, cy + 40, 48, false);
                Tracks(t, cx - 46, cy - 60, 100, true);
                Tracks(t, cx - 46, cy - 60, 47, false);
                Tracks(t, cx, cy - 82, 28, true);
                Motifs.Crate(t, cx + 100, cy + 55);
                Motifs.Crate(t, cx + 86, cy + 61);
            }
            else
            {
                RuneRing(t, cx, cy - 23, 48, 41, C(0x4e9698));
                RuneRing(t, cx, cy - 23, 44, 38, C(0x6baeb0));
                Rug(t, cx - 17, cy - 71, 35, 52);
                for (int i = 0; i < 8; i++)
                {
                    int x = cx + (int)(Math.Cos(i * Math.PI / 4) * 53);
                    int y = cy - 23 + (int)(Math.Sin(i * Math.PI / 4) * 46);
                    t.Disc(x, y, 4, 3, Ink);
                    t.Disc(x, y, 2, 1, Jade);
                }
            }
            for (int i = -1; i <= 1; i += 2)
            {
                Motifs.Log(t, cx + i * 108 - 2, cy - 80, 6, 141);
                for (int j = 0; j < 4; j++)
                {
                    int x = cx + i * 108, y = cy - 76 + j * 42;
                    Motifs.Log(t, x - 5, y, 12, 6);
                    t.Box(x - 4, y + 2, 9, 1, C(0xeea559));
                }
                for (int j = -1; j <= 1; j += 2)
                {
                    int x = cx + i * 64, y = cy + (j < 0 ? -32 : 16);
                    t.Disc(x, y + 5, 11, 5, Ink, 158);
                    t.Feet(A["roc"], x, y + 6);
                    if (mine)
                        Crystal(t, x, y - 2, 11, C(0xe0ac64));
                    else
                        for (int k = -1; k <= 1; k++)
                            Crystal(t, x + 4 * k, y - 2, k == 0 ? 17 : 9, Jade);
                }
            }
            Motifs.Log(t, cx - 112, cy - 88, 224, 6);
            Motifs.Log(t, cx - 112, cy + 66, 224, 6);
        }
        for (int j = 0; j < 6; j++)
        {
            int y = cy + 61 + j * 4;
            t.Box(cx - 13, y, 27, 4, Ink);
            t.Box(cx - 12, y, 25, 3, hall ? Motifs.Cedar : ColdStone);
            t.Box(cx - 12, y, 25, 1, j < 3 ? Motifs.Honey : DuskStone);
        }
        return rooms[room] = t;
    }
    void LandingLight(int x, int y)
    {
        P.Disc(x, y + 9, 10, 4, Ink, 146);
        P.Box(x - 2, y, 5, 10, Ink);
        P.Box(x - 1, y, 2, 10, Motifs.Honey);
        P.Disc(x, y + 8, 6, 2, Ink);
        P.Disc(x, y + 7, 5, 2, Motifs.Cedar);
        P.Disc(x, y + 1, 8, 3, Ink);
        P.Box(x - 7, y - 1, 15, 2, Motifs.Honey);
        Flame(x, y - 2, Frame, 1);
        lights.Add((x, y - 8, 42));
    }
}
