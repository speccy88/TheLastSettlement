using TheLastSettlement.Colonie;
using static TheLastSettlement.Rendu.Toile;

namespace TheLastSettlement.Rendu;

public static partial class Frontispice
{
    // A miniature of the settlement that survived. The skyline follows the
    // actual buildings, and every resident gets a place around the fire.
    public static Toile Homecoming(State s)
    {
        var p = new Toile(322, 44);
        int sky = s.Result == Result.Won ? 0x257e9f : 0x4e4169;
        int sun = s.Result == Result.Won ? 9 : 18;
        for (int j = 0; j < 31; j++)
            p.Box(0, j, p.W, 1, Mix(C(sky), C(0xffb06c), j * 8));
        for (int r = 38; r >= 7; r--)
            p.Disc(202, sun, r, r, Lueur, 7);
        p.Disc(202, sun, 7, 7, Lueur);
        for (int j = 0; j < 22; j++)
            p.Box(Hash(j, 18) * 5 / 4, Hash(j, 6) % 16, 4 + Hash(j, 9) % 17, 1, C(0xffd0a6), 90);
        for (int i = 0; i < p.W; i++)
        {
            int ridge = 17 + (int)(Math.Sin(i * .061) * 5 + Math.Sin(i * .176) * 3);
            p.Box(i, ridge, 1, 31 - ridge, C(0x6b526a));
            p.Box(i, 22 + (int)(Math.Sin(i * .044) * 4), 1, 12, C(0x3a3c54));
        }
        for (int i = 0; i < p.W; i += 4)
            Pin(p, i, 32, 6 + Hash(i, 6) % 7, Lointain, C(0x44465a));
        p.Box(0, 31, p.W, 13, C(0x1a2d36));
        for (int n = 0; n < 76; n++)
            p.Box(Hash(n, 26) * 5 / 4, 31 + Hash(n, 84) % 13, 2 + n % 6, 1, C(0x477265), 83);
        if (s.Sites.Any(b => b.Live && b.Kind == Kind.Hall))
            Cabane(p, 55, 32, 12, false);
        if (s.Sites.Any(b => b.Live && b.Kind == Kind.Store))
            Cabane(p, 285, 32, 8, false);
        if (s.Sites.Any(b => b.Live && b.Kind is Kind.Tower or Kind.Keep))
            Cabane(p, 258, 33, 6, true);
        for (int i = 0; i < Math.Min(2, s.Sites.Count(b => b.Live && b.Kind == Kind.House)); i++)
            Cabane(p, 80 + i * 17, 33, 7, false);
        for (int i = 0; i < 6; i++)
            Pin(p, i < 3 ? 3 + 11 * i : p.W - 4 - 10 * (i - 3), 40, 23 + Hash(6, i) % 22, Nuit, C(0x29504d));
        return p;
    }
    public static void Gather(Toile bg, Toile p, State s, Motifs art, int frame)
    {
        Array.Copy(bg.Data, p.Data, p.Data.Length);
        int cx = p.W / 2;
        int i = -1;
        void Place(int look)
        {
            ++i;
            int side = i % 2 == 0 ? -1 : 1;
            int x = cx + side * (20 + i / 2 * 18), y = 40 - i / 2 * 2;
            p.Disc(x, y - 1, 9, 3, Nuit);
            p.Feet(art.Person(look, 0, 0), x, y + 1);
            if (i == 0)
            {
                p.Box(x - 5, y - 10, 11, 3, C(0xc32d36));
                p.Line(x - 3, y - 10, x - 11, y - 6, C(0xff5743));
            }
        }
        Place(0);
        foreach (var a in s.People)
            if (a.Hired)
                Place(a.Look);
        p.Disc(cx, 39, 17, 3, Or, 88);
        p.Box(cx - 8, 37, 16, 2, Cuivre);
        Flamme(p, cx, 37, 5);
        p.Disc(cx, 31, 19, 16, Or, 24 + (int)(16 * Math.Sin(.13 * frame)));
        for (int j = 0; j < 14; j++)
        {
            int t = (frame / 3 + j * 13) % 34;
            int u = cx + (int)(Math.Sin(t * .36 + j) * 6 + t * .2);
            p.Dot(u, 33 - t, Lueur, 255 - t * 6);
        }
        for (int j = 0; j < 4; j++)
        {
            int u = 337 - (frame / 3 + j * 10) % 400, r = 5 + j % 3 * 3;
            int flap = (frame / 14 + j) % 3 - 1;
            p.Line(u, r + 1, u - 2, r + flap, Nuit);
            p.Line(u, r + 1, u + 2, r + flap, Nuit);
        }
    }
}
