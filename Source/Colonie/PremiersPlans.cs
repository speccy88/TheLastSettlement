using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement.Colonie;

// Only positions. The regular placement checks and builder still decide what
// can be reserved, where, for how much and how long it takes to finish it.
public readonly record struct Suggestion(Kind Kind, int Tile)
{
    public bool Placed(Valley v) =>
        v.Sites[Tile] is { Ruin: false } b && b.Kind == Kind && b.Tile == Tile;
}

public static class FirstPlans
{
    public static readonly IReadOnlyList<Suggestion> Defense = Array.AsReadOnly(
        new[] { new Suggestion(Kind.Tower, Id(31, 35)) }
            .Concat(Enumerable.Range(26, 6).Select(x => new Suggestion(Kind.Wall, Id(x, 37))))
            .ToArray());
    public static readonly IReadOnlyList<Suggestion> Rescue = Array.AsReadOnly(new[]
    {
        new Suggestion(Kind.House, Id(32, 35)),
        new Suggestion(Kind.Gate, Id(29, 37))
    });
}
