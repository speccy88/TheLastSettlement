using TheLastSettlement.Rendu;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    int Destination()
    {
        if (H.Room != Place.Valley || H.Down > 0)
            return -1;
        if (guidance)
        {
            if (H.Cargo != Item.None)
                return v.DropOff(H);
            if (S.People.Any(a => a.Task == Errand.Escort))
                return Fire;
            if (v.Phase != Phase.Day && Valley.Dist(H, Fire) > 152 * 152 && !(S.Day == 30 && !S.Sealed))
                return Fire;
        }
        return pin >= 0 ? PlaceAt(pin) : -1;
    }
    void ShowWay()
    {
        int dest = Destination();
        if (dest < 0)
            return;
        var walk = PathTo(dest);
        if (!walk.Reachable)
            return;
        var p = view.P;
        int clock = reducedMotion ? 0 : (view.Frame / 8) % 5;
        uint gold = walk.Crossing ? Paysage.Gold : Paysage.Mint;
        for (int i = 1; i < walk.Steps.Length && i <= 14; i++)
        {
            int t = walk.Steps[i], prev = walk.Steps[i - 1];
            int x = Px(t) - view.Ox, y = Py(t) - view.Oy, ax = X(t) - X(prev), ay = Y(t) - Y(prev);
            if (x < 6 || y < 6 || x >= p.W - 6 || y >= p.H - 6)
                continue;
            if (Sq(Px(t) - H.X, Py(t) - H.Y + 8) < 15 * 15)
                continue;
            if ((i + 5 - clock) % 5 == 0)
            {
                for (int k = -2; k <= 2; k++)
                {
                    int u = x - ax * Math.Abs(k) - ay * k, r = y - ay * Math.Abs(k) + ax * k;
                    p.Box(u - 1, r - 1, 3, 3, Paysage.Ink);
                }
                for (int k = -2; k <= 2; k++)
                    p.Dot(x - ax * Math.Abs(k) - ay * k, y - ay * Math.Abs(k) + ax * k, Paysage.Cream);
            }
            else
            {
                p.Disc(x, y, 2, 2, Paysage.Ink, 196);
                p.Disc(x, y, 1, 1, gold);
            }
        }
        // Place the pennant high enough to clear the structure below it.
        int tile = walk.Goal, xx = Px(tile) - view.Ox;
        int yy = Py(tile) - view.Oy - (tile == Depot ? 39 : tile == Fire ? 29 : 23);
        if (xx < 8 || xx >= p.W - 10 || yy < 10 || yy > p.H - 6)
            return;
        yy -= reducedMotion ? 0 : (int)(Math.Sin(view.Frame * .07) * 1.5);
        p.Box(xx - 1, yy - 8, 3, 12, Paysage.Ink);
        p.Box(xx, yy - 7, 1, 10, Paysage.Cream);
        for (int k = 0; k <= 5; k++)
        {
            int h = 7 - 2 * (k / 2);
            p.Box(xx + k + 1, yy - 8 + k / 2, 2, h, Paysage.Ink);
            p.Box(xx + k + 1, yy - 7 + k / 2, 1, h - 2, gold);
        }
    }
}
