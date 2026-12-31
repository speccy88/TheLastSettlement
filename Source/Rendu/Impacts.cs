using System.Globalization;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Rendu.Toile;

namespace TheLastSettlement.Rendu;

/// <summary>Chiffres à pixels entiers pour les combats, indépendants de la police du moteur.</summary>
public sealed class Impacts
{
    // Un chiffre par chaîne, cinq lignes de trois bits. Les deux derniers
    // motifs donnent les signes moins et plus, avec le même trait que le chiffre.
    static readonly string[] Digits =
        ["75557", "26227", "71747", "71717", "55711", "74717", "74757", "71122", "75757", "75717", "00700", "02720"];
    readonly Dictionary<(Effect type, int amount), Toile> images = [];
    readonly List<(int left, int top, int right)> visible = [];
    static readonly uint Edge = C(0x1c1028);
    public void BeginFrame() => visible.Clear();

    public Toile Image(Effect type, int amount)
    {
        if (images.TryGetValue((type, amount), out var image))
            return image;
        string digits = amount.ToString(CultureInfo.InvariantCulture);
        image = new Toile(4 * (digits.Length + 1) + 1, 8);
        var (light, dark) = type switch
        {
            Effect.Strike => (C(0xfff7a8), C(0xffb54a)),
            Effect.Heal => (C(0xbffff0), C(0x49e6a5)),
            _ => (C(0xffc1a1), C(0xff6858))
        };
        // Silhouette puis encre, pour laisser les chiffres voisins se toucher
        // par le contour sans jamais recouvrir le trait précédent.
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i <= digits.Length; i++)
        {
            int glyph = i == 0 ? (type == Effect.Heal ? 11 : 10) : digits[i - 1] - '0';
            for (int row = 0; row < 5; row++)
            for (int col = 0; col < 3; col++)
            {
                if (((Digits[glyph][row] - '0') & (4 >> col)) == 0)
                    continue;
                int x = i * 4 + col;
                if (pass == 0)
                    image.Box(x, row, 3, 4, Edge);
                else
                    image.Dot(x + 1, row + 1, row < 3 ? light : dark);
            }
        }
        return images[(type, amount)] = image;
    }

    // Les points perdus par les pillards montent à gauche. Ceux des alliés
    // montent à droite. L'axe du coup reste libre pour l'arme et les parades.
    public (int x, int y)? Position(Effect type, int x, int y, int age, int width, int height, int w)
    {
        if (x < 0 || x >= width || y < 36 || y >= height || age is < 0 or > 18)
            return null;
        int shift = (type == Effect.Strike ? -1 : 1) * (17 + age / 4);
        int left = x + shift - w / 2;
        if (left < 2 || left + w > width - 2)
            left = x - shift - w / 2;
        int top = Math.Clamp(y - 23 - (age * (36 - age) + 12) / 25, 36, height - 33);
        for (int attempt = 0; attempt < 4 && top >= 36; attempt++)
        {
            bool clash = false;
            foreach (var placed in visible)
                if (left <= placed.right && left + w >= placed.left && Math.Abs(top - placed.top) < 9)
                {
                    clash = true;
                    break;
                }
            if (!clash)
            {
                visible.Add((left, top, left + w));
                return (left, top);
            }
            top -= 9;
        }
        return null;
    }
}
