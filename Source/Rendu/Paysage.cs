using static TheLastSettlement.Rendu.Toile;
using static TheLastSettlement.Colonie.Plan;
using Triforge.Api;
namespace TheLastSettlement.Rendu;

public sealed partial class Paysage(Motifs art)
{
    public readonly Motifs A = art;
    public Toile P = new(428, 240);
    public int Ox, Oy, Zoom;
    public int Frame;
    public void Camera(int w, int h, int x, int y, int frame, bool build = false)
    {
        Zoom = Math.Max(1, Math.Min(w / 390, h / 219) - (build ? 1 : 0));
        int width = (w + Zoom - 1) / Zoom, height = (h + Zoom - 1) / Zoom;
        if (P.W != width || P.H != height)
            P = new(width, height);
        Ox = Math.Clamp(x - width / 2, 0, Math.Max(0, 1024 - width));
        Oy = Math.Clamp(y - height / 2 - 25, 0, Math.Max(0, 1024 - height));
        Frame = frame;
    }
    public static readonly uint Ink = C(0x231b32), Gold = C(0xffcd66), Cream = C(0xfff0c0), Shadow = C(0x0b2233);
    readonly Toile flow = new(16, 16);
    bool active;
    public void Stream()
    {
        for (int y = 0; y < 16; y += 8)
            for (int x = 0; x < 16; x += 8)
            {
                var part = Game.World.Tiles.ShownAt(38 * 16 + x, 32 * 16 + y);
                if (part == null)
                    return;
                for (int j = 0; j < 8; j++)
                    for (int i = 0; i < 8; i++)
                    {
                        uint p = part[i, j];
                        flow.Dot(x + i, y + j, p == 0 ? part.Behind : p);
                    }
            }
        active = flow.Data.Count(c => B(c) > G(c)) > 80;
    }
    public void Land() => Shore();
    public void Hearth(int x, int y)
    {
        P.Disc(x, y, 16, 8, Shadow, 96);
        P.Disc(x, y - 1, 13, 7, Ink);
        P.Disc(x, y, 10, 5, C(0xab3921));
        for (int i = 0; i < 11; i++)
        {
            int u = x + (int)(Math.Cos(i * 6.28 / 11) * 11), v = y + (int)(Math.Sin(i * 6.28 / 11) * 6);
            P.Disc(u, v, 3, 2, C(0x51445a));
            P.Disc(u, v - 1, 3, 2, C(0x918a87));
            P.Box(u - 1, v - 3, 3, 1, C(0xf2d092));
        }
        Flame(x, y, Frame, 1);
    }
    public void Flame(int x, int y, int phase, int size)
    {
        for (int j = 0; j < 15; j++)
        {
            int a = x + (int)(Math.Sin(j * .45 + phase * .13) * j * .18), b = y - j;
            int r = (int)(Math.Sqrt(15 - j) * 1.5);
            P.Box(a - r, b, 2 * r + 1, 1, C(0xff5e19));
            if (r > 1)
                P.Box(a - r + 1, b, 2 * r - 1, 1, C(0xffb319));
            if (j < 10)
                P.Box(a - r + 2, b, 2 * r - 3, 1, C(0xfff997));
        }
        for (int i = 0; i < 6; i++)
        {
            int t = (i * 17 + phase / 2) % 34;
            P.Dot(x + (int)(Math.Sin((i + t * .2)) * 7), y - t - 2, Gold, 255 - t * 5);
        }
    }
}
