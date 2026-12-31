using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;

namespace TheLastSettlement.Rendu;

public sealed partial class Paysage
{
    public bool LowMotion;
    void Stun(int x, int y)
    {
        for (int i = 0; i < 3; i++)
        {
            double angle = i * Math.Tau / 3 + (LowMotion ? 0 : Frame * .08);
            int sx = x + (int)(Math.Cos(angle) * 9), sy = y - 7 + (int)(Math.Sin(angle) * 3);
            P.Box(sx - 3, sy - 1, 7, 3, Ink);
            P.Box(sx - 1, sy - 3, 3, 7, Ink);
            P.Box(sx - 2, sy, 5, 1, Gold);
            P.Box(sx, sy - 2, 1, 5, Cream);
        }
    }
    void Warning(Valley v, Foe f, int x, int y, int barY)
    {
        var (ex, ey) = v.RushEnd(f);
        ex -= Ox;
        ey -= Oy;
        int dx = ex - x, dy = ey - y;
        double d = Math.Max(1, Math.Sqrt(Sq(dx, dy)));
        int iMax = (int)Math.Ceiling(d);
        // Soft red hazard lane, a moving row of chevrons, and a solid stop
        // marker. The timer and outline remain readable with motion disabled.
        var orange = f.Warning < 12 ? Gold : Hurt;
        for (int i = 8; i < iMax; i++)
        {
            int sx = x + dx * i / iMax, sy = y + dy * i / iMax;
            int ax = (int)Math.Round(-dy * 7 / d), ay = (int)Math.Round(dx * 7 / d);
            for (int k = -6; k <= 6; k++)
                P.Dot(sx + ax * k / 7, sy + ay * k / 7, C(0xfc293d), 88);
            P.Dot(sx + ax, sy + ay, orange);
            P.Dot(sx - ax, sy - ay, orange);
            if ((i + (LowMotion ? 0 : f.Warning)) % 10 == 0)
            {
                int u = sx - (int)(4 * dx / d), r = sy - (int)(4 * dy / d);
                P.Line(u + ax / 2, r + ay / 2, sx, sy, Cream);
                P.Line(u - ax / 2, r - ay / 2, sx, sy, Cream);
            }
        }
        P.Edge(ex - 9, ey - 9, 19, 19, Ink);
        P.Edge(ex - 8, ey - 8, 17, 17, orange);
        P.Line(ex - 4, ey - 4, ex + 4, ey + 4, Cream);
        P.Line(ex + 4, ey - 4, ex - 4, ey + 4, Cream);
        Bar(x, barY - 5, 34, Valley.TellTicks - f.Warning, Valley.TellTicks, orange);
        P.Disc(x, barY - 15, 7, 7, Ink);
        P.Disc(x, barY - 15, 6, 6, C(0xc63232));
        P.Box(x - 1, barY - 19, 3, 6, Cream);
        P.Box(x - 1, barY - 12, 3, 2, Cream);
    }
    void Missiles(Valley v)
    {
        foreach (var ar in v.S.Shots)
        {
            int span = Math.Max(1, Math.Max(Math.Abs(ar.EndX - ar.OriginX), Math.Abs(ar.EndY - ar.OriginY)));
            int ox = ar.OriginX - Ox, oy = ar.OriginY - Oy - 10;
            if (ar.Platform > 0 && v.S.Sites.Find(b => b.Id == ar.Platform) is Site tower)
            {
                var origin = Anchor(v, tower);
                ox = origin.x;
                oy = origin.y - (tower.Kind == Kind.Tower ? 44 : 31);
            }
            int tx = ar.EndX - Ox, ty = ar.EndY - Oy - 8;
            int x = ox + (tx - ox) * ar.Moved / span, y = oy + (ty - oy) * ar.Moved / span;
            int behind = Math.Max(0, ar.Moved - 9);
            int u = ox + (tx - ox) * behind / span, r = oy + (ty - oy) * behind / span;
            uint tail = ar.Ally ? Mint : Hurt;
            if (!LowMotion)
                P.Disc(x, y, 5, 5, tail, 64);
            P.Line(u, r + 1, x, y + 1, Ink);
            P.Line(u, r, x, y, tail);
            P.Disc(x, y, 2, 2, Ink);
            P.Box(x - 1, y - 1, 3, 3, ar.Ally ? Mint : Gold);
            P.Dot(x, y - 1, Cream);
        }
    }
    void Feedback(Valley v)
    {
        if (!LowMotion && v.H.Walk > 0 && v.H.Room == Place.Valley)
        {
            int step = v.H.Walk % 10;
            int x = v.H.X - Ox, y = v.H.Y - Oy;
            int dx = v.H.Dir == 1 ? 1 : v.H.Dir == 3 ? -1 : 0;
            int dy = v.H.Dir == 0 ? -1 : v.H.Dir == 2 ? 1 : 0;
            for (int i = 0; i < 3; i++)
            {
                int u = x + (step + i + 4) * dx + i * 3 - 3, r = y + (step + i + 4) * dy - i - step / 3;
                P.Disc(u, r, 2, 1, Cream, 125 - 10 * step);
            }
        }
        foreach (var cue in v.Cues)
        {
            if (cue.Room != v.H.Room)
                continue;
            int age = v.S.Tick - cue.Tick;
            int x = cue.X - Ox, y = cue.Y - Oy;
            bool build = cue.Type is Effect.Breach or Effect.Build;
            int life = build ? 22 : 10;
            if (age >= life || !Visible(x, y))
                continue;
            uint tint = cue.Type switch
            {
                Effect.Hurt or Effect.Breach => Hurt,
                Effect.Dust => C(0xd7ac77),
                Effect.Parry or Effect.Heal or Effect.Gem => Mint,
                _ => Gold
            };
            if (cue.Type == Effect.Parry || cue.Type == Effect.Heal)
            {
                int radius = LowMotion ? 12 : 8 + age * 2;
                for (int k = 0; k < 30; k++)
                {
                    double a = Math.Tau * k / 30;
                    P.Dot(x + (int)(Math.Cos(a) * radius), y - 8 + (int)(Math.Sin(a) * radius), Mint);
                }
            }
            if (LowMotion)
                continue;
            for (int k = 0; k < (build ? 14 : 7); k++)
            {
                double a = k * 2.4 + cue.Tick;
                int radius = build ? 4 + age * 2 : 5 + age;
                int px = x + (int)(Math.Sin(a) * radius), py = y - 9 + (int)(Math.Cos(a) * radius * .7);
                if (build)
                    py += age * age / 9 - age * 2;
                P.Box(px, py, k % 2 + 1, 2, k % 3 == 0 ? Cream : tint, 253 - age * 211 / life);
            }
        }
    }
}
