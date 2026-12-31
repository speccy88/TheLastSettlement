using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;
using static TheLastSettlement.Rendu.Toile;

namespace TheLastSettlement.Rendu;

public static class Atlas
{
    public static Toile Chart(Valley v)
    {
        var a = new Toile(256, 256);
        uint field = C(0x77905c), hill = C(0x617c51), wood = C(0x28534b);
        for (int t = 0; t < Count; t++)
        {
            int i = X(t), j = Y(t), x = i * 4, y = j * 4, h = Hash(i, j);
            bool fringe = i < 18 || i > 56 || j < 5 || j > 55;
            var ground = fringe ? C(0x3d6d53) : Mix(field, hill, Hash(i / 5, j / 4));
            if (j is > 4 and < 16 && i is > 16 and < 37)
                ground = C(0x8c8267);
            bool road = Trail(t);
            if (Water(t))
            {
                bool bank = !Water(t + 1) || !Water(t - 1);
                ground = bank ? C(0x459a98) : C(0x2e7489);
                if (v.Open && Deck(t))
                    ground = C(0xdcaf6a);
            }
            else if (road)
                ground = C(0xd7b377);
            a.Box(x, y, 4, 4, Tone(ground, h % 8 - 4, h % 10 - 5, h % 8 - 4));
            a.Box(x + h % 3, y + h / 3 % 4, 2, 1, C(0xfff4b4), Water(t) ? 66 : 22);
            if (v.Nodes[t] is { Left: > 0 } n)
            {
                if (n.Item == Item.Wood)
                {
                    a.Box(x + 1, y + 1, 2, 3, C(0x29453f));
                    a.Box(x - 1, y - 1, 5, 3, wood);
                    a.Box(x, y - 3, 3, 3, C(0x397158));
                    a.Dot(x + 1, y - 3, C(0x79995e));
                }
                else
                {
                    a.Box(x, y + 1, 4, 3, C(0x484e47));
                    a.Box(x, y, 3, 3, n.Item == Item.Food ? C(0xf47350) : C(0xe0ceac));
                }
            }
            if (v.Sites[t] is { Kind: not Kind.Bridge } b)
            {
                a.Box(x, y, 4, 4, b.Ruin ? C(0x643c3f) : b.Done ? C(0x503c36) : C(0x956950));
                a.Box(x, y, 3, 2, b.Ruin ? C(0x997367) : b.Done ? C(0xffdc9c) : C(0xcd915f));
            }
        }
        // A tiny rose in the quiet north-east corner.
        a.Disc(232, 24, 12, 12, Paysage.Ink, 162);
        for (int k = -2; k <= 2; k++)
        {
            int len = 9 - Math.Abs(k) * 4;
            a.Box(232 + k, 24 - len, 1, len * 2, k < 0 ? Paysage.Cream : Paysage.Gold);
            a.Box(232 - len, 24 + k, len * 2, 1, k < 0 ? Paysage.Cream : Paysage.Gold);
        }
        a.Disc(232, 24, 2, 2, Paysage.Ink);
        a.Edge(0, 0, 256, 256, C(0x172a32));
        a.Edge(1, 1, 254, 254, C(0xc89e66));
        return a;
    }
}
