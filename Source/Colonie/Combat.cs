using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement.Colonie;

public enum Effect
{
    Strike, Hurt, Build, Delivery, Breach, Parry, Heal, Gem, Dust
}
public readonly record struct Cue(Effect Type, int X, int Y, Place Room, int Tick, int Amount = 0, Item Item = Item.None);
public sealed partial class Valley
{
    // Purely cosmetic. Nothing in the simulation consults this recent history.
    public readonly List<Cue> Cues = [];
    void Pulse(Effect kind, Body body, int value = 0, Item item = Item.None)
    {
        Place room = body switch
        {
            Hero => H.Room,
            Foe f => f.Room,
            Worker { Away: true } => Place.Source,
            _ => Place.Valley
        };
        Cues.Add(new(kind, body.X, body.Y, room, S.Tick, value, item));
    }
    public const int TellTicks = 36, DashTicks = 16, DashLength = 82;
    // The warning, the collision probe and the dash all use the same straight
    // segment. Diagonals no longer bend halfway through or get extra reach.
    static (int x, int y) OnSegment(int ax, int ay, int bx, int by, int i, int n) =>
        (ax + (int)Math.Round((bx - ax) * (double)i / n), ay + (int)Math.Round((by - ay) * (double)i / n));
    static int Magnitude(int dx, int dy) => Math.Max(1, (int)Math.Ceiling(Math.Sqrt(Sq(dx, dy))));
    public (int x, int y) RushEnd(Foe f)
    {
        int dx = f.ToX - f.X, dy = f.ToY - f.Y;
        int n = Magnitude(dx, dy);
        for (int i = 1; i <= n; i++)
        {
            var pos = OnSegment(f.X, f.Y, f.ToX, f.ToY, i, n);
            if (Blocked(At(pos.x, pos.y), true))
                return pos;
        }
        return (f.ToX, f.ToY);
    }
    bool Charge(Foe f)
    {
        if (f.Warning > 0)
        {
            if (--f.Warning == 0)
            {
                f.Charge = DashTicks;
                f.RushX = f.X;
                f.RushY = f.Y;
                Sound("charge");
            }
            return true;
        }
        if (f.Charge > 0)
        {
            // Earlier saves can be in the middle of an old-style charge.
            if (f.RushX == 0 && f.RushY == 0)
            {
                f.RushX = f.X;
                f.RushY = f.Y;
                f.Charge = DashTicks;
            }
            int length = Magnitude(f.ToX - f.RushX, f.ToY - f.RushY);
            int step = DashTicks - f.Charge--;
            int start = step * DashLength / DashTicks;
            int end = Math.Min(length, (step + 1) * DashLength / DashTicks);
            for (int i = start + 1; i <= end; i++)
            {
                var (x, y) = OnSegment(f.RushX, f.RushY, f.ToX, f.ToY, i, length);
                int tile = At(x, y);
                if (Blocked(tile, true))
                {
                    if (tile >= 0 && Sites[tile] is Site wall)
                        Damage(wall, 30);
                    f.Charge = 0;
                    break;
                }
                f.X = x;
                f.Y = y;
                if (H.Room == Place.Valley && H.Hp > 0 && Dist(f, H) < 20 * 20 && Clear(x, y, H.X, H.Y))
                {
                    Hurt(H, 28, f);
                    f.Charge = 0;
                    break;
                }
            }
            if (end == length || start >= length)
                f.Charge = 0;
            if (f.Charge == 0)
            {
                f.Stun = Math.Max(f.Stun, 38);
                f.Next = -1;
                f.Rage = 110;
                f.RushX = f.RushY = 0;
                Pulse(Effect.Dust, f);
            }
            return true;
        }
        if (f.Rage > 0)
            f.Rage--;
        if (f.Rage > 0 || Dist(f, Fire) > 135 * 135)
            return false;
        bool hero = H.Room == Place.Valley && H.Hp > 0 && Dist(f, H) < DashLength * DashLength;
        int tx = hero ? H.X : Px(Fire), ty = hero ? H.Y : Py(Fire);
        int n = Magnitude(tx - f.X, ty - f.Y);
        (f.ToX, f.ToY) = OnSegment(f.X, f.Y, tx, ty, Math.Min(n, DashLength), n);
        f.Dir = Facing(tx - f.X, ty - f.Y);
        f.Warning = TellTicks;
        f.Walk = 0;
        // The HUD follows the live wind-up, dash and stun. A fixed-duration
        // message could still tell the player to dodge after hitting a wall.
        if (Trace != null)
            Trace($"Charge {f.Id} • {f.ToX},{f.ToY}");
        Sound("alarme", true);
        return true;
    }
}
