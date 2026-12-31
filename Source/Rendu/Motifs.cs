using Triforge.Api;
using System.Text.Json;
using static TheLastSettlement.Rendu.Toile;
namespace TheLastSettlement.Rendu;

public sealed partial class Motifs
{
    readonly Dictionary<string, Toile> cache = [];
    readonly Dictionary<(string key, int w, int h), Toile> scaled = [];
    public Toile Scaled(string key, int w, int h)
    {
        if (!scaled.TryGetValue((key, w, h), out var result))
            scaled[(key, w, h)] = result = cache[key].Resize(w, h);
        return result;
    }
    public readonly List<string> Missing = [];
    public Toile this[string k] => cache.GetValueOrDefault(k);
    public int Count => cache.Count;
    public Motifs(string dir, bool substitute)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "motifs.json")));
        var root = doc.RootElement;
        foreach (var item in root.GetProperty("terrain").EnumerateObject())
        {
            var a = item.Value;
            int w = a.GetArrayLength() >= 5 ? a[3].GetInt32() : 1, h = a.GetArrayLength() >= 5 ? a[4].GetInt32() : 1;
            Read(item.Name, () =>
            {
                var area = Enum.Parse<AreaId>(a[0].GetString());
                return a.GetArrayLength() == 2 ? Game.Graphics.Tile(area, (int)Enum.Parse<OverworldTile>(a[1].GetString()), false)
                    : Game.Graphics.AreaPicture(area, a[1].GetInt32(), a[2].GetInt32(), w, h);
            }, w * 16, h * 16);
        }
        int n = 0;
        foreach (var entry in root.GetProperty("personnes").EnumerateArray())
        {
            for (int d = 0; d < 4; d++)
                for (int i = 0; i < 2; i++)
                {
                    var look = new[] { Facing.Down, Facing.Left, Facing.Up, Facing.Right }[d];
                    Read(PersonKey(n, d, i), () => Game.Graphics.PersonPicture(Enum.Parse<PersonId>(entry.GetString()), look, i).Image, 16, 24);
                }
            n++;
        }
        foreach (var e in root.GetProperty("ennemis").EnumerateObject())
        {
            var spec = e.Value;
            for (int j = 2; j < spec.GetArrayLength(); j++)
            {
                string k = e.Name + (j - 2);
                Read(k, () => Game.Sprites[Enum.Parse<SpriteId>(spec[0].GetString())].Pictures
                    .Frame(spec[j].GetInt32(), 0, spec[1].GetInt32())?.Image, 16, 20);
                var v = cache[k];
                int limit = e.Name switch
                {
                    "Chief" => 35,
                    "Wing" => 17,
                    "Breaker" => 29,
                    "Poule" => 12,
                    "Rubis" => 10,
                    _ => 24
                };
                double ratio = limit / (double)Math.Max(v.W, v.H);
                if (ratio < 1 || e.Name == "Chief")
                    cache[k] = v.Resize(Math.Max(1, (int)(v.W * ratio)), Math.Max(1, (int)(v.H * ratio)));
            }
            if (!cache.ContainsKey(e.Name + "2"))
                cache[e.Name + "2"] = cache[e.Name + "0"];
        }
        foreach (var e in root.GetProperty("objets").EnumerateObject())
        {
            Read(e.Name, () => Game.Graphics.Object(Enum.Parse<RoomId>(e.Value[0].GetString()),
                Enum.Parse<RoomSpecialObject>(e.Value[1].GetString())).Image, 16, 16);
        }
        Compose();
        PrepareTrees();
        Buildings(dir);
        void Read(string k, Func<ModImage> make, int w, int h)
        {
            if (!substitute)
                try
                {
                    var img = make();
                    if (img != null && img.GetPixels().Any(p => p >= 0x80000000))
                    {
                        cache[k] = new(img);
                        return;
                    }
                }
                catch (Exception e) when (e is ArgumentException or InvalidOperationException or InvalidDataException) { }
            Missing.Add(k);
            var p = new Toile(w, h);
            uint col = C(k switch
            {
                "herbe" or "touffe" => 0x54974b,
                "eau" => 0x427aab,
                "feuilles" or "buisson" => 0x215a44,
                _ => 0xb87542
            });
            if (k.StartsWith('@'))
            {
                p.Disc(w / 2, h / 2, 6, 8, C(0x3a3e59));
                p.Disc(w / 2, h / 3, 5, 5, C(0xf2c170));
                p.Box(5, 8, 2, 2, C(0x221930));
                p.Box(10, 8, 2, 2, C(0x221930));
            }
            else
            {
                p.Box(0, 0, w, h, col);
                for (int j = 0; j < h; j += 6)
                    p.Box(0, j, w, 1, C(0x172931), 40);
            }
            cache[k] = p;
        }
    }
    static string PersonKey(int n, int d, int i) => $"@{n}.{d}.{i}";
    public Toile Person(int n, int d, int i) => this[PersonKey(n % 6, d, i & 1)];
    void Compose()
    {
        var house = new Toile(112, 96);
        house.Draw(this["toitG"], 0, 0);
        for (int i = 2; i <= 4; i++)
            house.Draw(this["toit"], i * 16, 0);
        house.Draw(this["toitD"], 80, 0);
        house.Draw(this["murG"], 0, 48);
        house.Draw(this["mur"], 32, 48);
        house.Draw(this["mur"], 48, 48);
        house.Draw(this["mur"], 64, 48);
        house.Draw(this["murD"], 80, 48);
        house.Draw(this["porte"], 40, 48);
        house.Draw(this["marche"], 40, 80);
        cache["maison"] = house.Resize(84, 67);
        var fence = new Toile(16, 24);
        fence.Draw(this["lice"], 0, 8);
        for (int x = 1; x <= 13; x += 6)
        {
            fence.Box(x, 4, 4, 17, C(0x412639));
            fence.Box(x + 1, 3, 2, 17, C(0xa15c33));
            fence.Box(x + 1, 2, 1, 12, C(0xf1ac57));
            fence.Box(x + 1, 1, 1, 3, C(0xffde8c));
        }
        fence.Box(0, 11, 16, 4, C(0x51302e));
        fence.Box(0, 11, 16, 2, C(0xcf7842));
        cache["pieux"] = fence;
    }
}
