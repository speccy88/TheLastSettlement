namespace TheLastSettlement.Colonie;

public static class Plan
{
    public const int Hz = 30, Size = 64, Count = Size * Size, Tile = 16;
    public static int Id(int x, int y) => (uint)x < 64 && (uint)y < 64 ? x + (y << 6) : -1;
    public static int At(int x, int y) => Id(x >> 4, y >> 4);
    public static int X(int t) => t & 63;
    public static int Y(int t) => t >> 6;
    public static int Px(int t) => X(t) * 16 + 8;
    public static int Py(int t) => Y(t) * 16 + 8;
    public static int Sq(int x, int y) => x * x + y * y;
    public static int D2(int a, int b) => Sq(Px(a) - Px(b), Py(a) - Py(b));
    public const int Fire = 29 + 32 * 64, Home = 28 + 30 * 64, Depot = 23 + 32 * 64, Bridge = 38 + 34 * 64;
    public static int Bank(int row) => row switch { < 12 => 41, < 17 => 40, < 22 => 39, < 26 => 38, < 30 => 37, < 40 => 38, < 46 => 39, < 50 => 40, < 54 => 41, _ => 42 };
    public static bool Water(int t) => X(t) - Bank(Y(t)) is >= 0 and < 4;
    public static bool Deck(int t) => Y(t) is 34 or 35 && Water(t);
    public static int South(int y) => y switch { < 39 => 29, < 42 => 30, < 45 => 31, < 48 => 30, < 50 => 29, < 54 => 28, _ => 29 };
    public static int North(int y) => y switch { < 15 => 27, < 19 => 28, < 22 => 29, < 25 => 30, < 29 => 31, _ => 32 };
    public static bool Trail(int t)
    {
        int x = X(t), y = Y(t);
        return y >= 30 && Math.Abs(x - South(y)) <= 1 || y is 34 or 35 && x is >= 29 and <= 53 ||
            y is 32 or 33 && x is >= 22 and <= 29 || y is 35 or 36 && x is >= 3 and < 22 ||
            y is < 31 and >= 10 && x == North(y) || y == 21 && x is >= 7 and <= 14 ||
            y is 54 or 55 && x is >= 24 and <= 29 || y is 31 or 32 && x is >= 49 and <= 54;
    }
}
