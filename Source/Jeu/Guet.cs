using Microsoft.Xna.Framework;
using TheLastSettlement.Colonie;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    readonly List<(int x, int y, int dx, int dy, int n, bool chief)> threats = [];
    void Threats()
    {
        if (v.Phase != Phase.Night || H.Room != Place.Valley)
            return;
        threats.Clear();
        foreach (var f in S.Foes)
        {
            if (f.Room != Place.Valley || f.Detour > 0 || f.Hp <= 0)
                continue;
            int u = (int)((f.X - view.Ox) * view.Zoom / uiScale);
            int r = (int)((f.Y - view.Oy - 7) * view.Zoom / uiScale);
            // The clock, objective and action panels cover the outer bands.
            int dx = u < 4 ? -1 : u >= width - 4 ? 1 : 0;
            int dy = r < 73 ? -1 : r >= height - 48 ? 1 : 0;
            if (dx == 0 && dy == 0)
                continue;
            int x = Math.Clamp(u, 33, width - 33), y = Math.Clamp(r, 136, height - 138);
            bool chief = f.Role == Role.Chief;
            int i = 0;
            for (; i < threats.Count; ++i)
            {
                var t = threats[i];
                if (Plan.Sq(x - t.x, y - t.y) > 69 * 69)
                    continue;
                threats[i] = (t.x, t.y, t.dx, t.dy, t.n + 1, chief || t.chief);
                break;
            }
            if (i == threats.Count)
                threats.Add((x, y, dx, dy, 1, chief));
        }
        foreach (var (x, y, dx, dy, n, chief) in threats)
        {
            Color color = chief ? Sun : Rust;
            Flat(x - 12, y - 16, 24, 32, Coal);
            Flat(x - 16, y - 12, 32, 24, Coal);
            Flat(x - 11, y - 13, 22, 26, color);
            Flat(x - 13, y - 11, 26, 22, color);
            Text(n.ToString(), x, y - 12, 22, Coal, true, 23);
            for (int pass = 0; pass < 2; pass++)
            {
                int radius = pass == 0 ? 4 : 2;
                for (int i = -4; i <= 4; i++)
                {
                    int d = (dx != 0 && dy != 0 ? 18 : 25) - Math.Abs(i) * 2;
                    int ax = x + dx * d + dy * i * 2, ay = y + dy * d - dx * i * 2;
                    Flat(ax - radius, ay - radius, 2 * radius, 2 * radius, pass == 0 ? Coal : color);
                }
            }
        }
    }
}
