using System.Runtime.CompilerServices;

namespace TheLastSettlement.Rendu;

/// <summary>Surface en mémoire dans le format ABGR du SDK. Tous les tracés sont entiers.</summary>
public sealed partial class Toile
{
    public readonly int W, H;
    public readonly uint[] Data;
    public Toile(int w, int h)
    {
        W = w;
        H = h;
        Data = new uint[w * h];
    }
    public static uint C(int rgb) => 0xff000000 | ((uint)rgb >> 16 & 255) | ((uint)rgb & 65280) | ((uint)rgb & 255) << 16;
    public static int R(uint p) => (int)(p & 255);
    public static int G(uint p) => (int)((p >> 8) & 255);
    public static int B(uint p) => (int)((p >> 16) & 255);
    public static uint Rgb(int r, int g, int b) => 0xff000000 | (uint)Math.Clamp(r, 0, 255) | (uint)Math.Clamp(g, 0, 255) << 8 | (uint)Math.Clamp(b, 0, 255) << 16;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Mix(uint a, uint b, int k)
    {
        uint m = (uint)k, n = 256 - m;
        return 0xff000000 | ((((a & 0xff00ff) * n + (b & 0xff00ff) * m) >> 8) & 0xff00ff) | ((((a & 0xff00) * n + (b & 0xff00) * m) >> 8) & 0xff00);
    }
    public static uint Tone(uint p, int r, int g, int b) => Rgb(R(p) + r, G(p) + g, B(p) + b);
    public static int Hash(int x, int y)
    {
        uint a = unchecked((uint)x * 0x85ebca6b + (uint)y * 0xc2b2ae35);
        a = (a ^ (a >> 15)) * 0x27d4eb2d;
        return (int)((a ^ (a >> 16)) & 255);
    }
    public uint Get(int x, int y) => (uint)x < W && (uint)y < H ? Data[y * W + x] : 0;
    public void Dot(int x, int y, uint p, int alpha = 256)
    {
        if ((uint)x >= W || (uint)y >= H)
            return;
        int i = y * W + x;
        Data[i] = alpha >= 256 ? p : Mix(Data[i], p, alpha);
    }
    public void Box(int x, int y, int w, int h, uint p, int alpha = 256)
    {
        int x0 = Math.Max(0, x), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
        if (x0 >= x1)
            return;
        for (int j = Math.Max(y, 0); j < y1; j++)
        {
            if (alpha == 256)
                Array.Fill(Data, p, W * j + x0, x1 - x0);
            else
                for (int i = W * j + x0, end = W * j + x1; i < end; i++)
                    Data[i] = Mix(Data[i], p, alpha);
        }
    }
    public void Edge(int x, int y, int w, int h, uint p)
    {
        Box(x, y, w, 1, p);
        Box(x, y + h - 1, w, 1, p);
        Box(x, y, 1, h, p);
        Box(x + w - 1, y, 1, h, p);
    }
    public void Line(int x, int y, int u, int v, uint p)
    {
        int a = Math.Abs(x - u), b = -Math.Abs(y - v), ix = x < u ? 1 : -1, iy = y < v ? 1 : -1, e = a + b;
        while (true)
        {
            Dot(x, y, p);
            if (x == u && y == v)
                break;
            int t = e * 2;
            if (t >= b)
            {
                e += b;
                x += ix;
            }
            if (t <= a)
            {
                e += a;
                y += iy;
            }
        }
    }
    public void Disc(int x, int y, int rx, int ry, uint p, int alpha = 256)
    {
        for (int j = -ry; j <= ry; j++)
        {
            int dx = (int)(rx * Math.Sqrt(1.0 - j * j / (double)(ry * ry + 1)));
            Box(x - dx, y + j, dx * 2 + 1, 1, p, alpha);
        }
    }
    public void Draw(Toile o, int x, int y, int alpha = 256, bool flip = false, byte[] reveal = null)
    {
        if (o == null || x >= W || y >= H || x + o.W <= 0 || y + o.H <= 0)
            return;
        int x0 = Math.Max(-x, 0), x1 = Math.Min(o.W, W - x);
        for (int j = Math.Max(-y, 0); j < Math.Min(o.H, H - y); j++)
        {
            int a = j * o.W, b = (j + y) * W + x;
            for (int i = x0; i < x1; i++)
            {
                uint px = o.Data[a + (flip ? o.W - 1 - i : i)];
                if (px < 0x80000000)
                    continue;
                int opacity = reveal == null ? alpha : Math.Min(alpha, 256 - reveal[b + i]);
                Data[b + i] = opacity == 256 ? px : Mix(Data[b + i], px, opacity);
            }
        }
    }
    public void Feet(Toile o, int x, int y, int alpha = 256, bool flip = false)
    {
        if (o != null)
            Draw(o, x - o.W / 2, y - o.H, alpha, flip);
    }
    public Toile Resize(int w, int h)
    {
        if (w == W && h == H)
            return this;
        var result = new Toile(w, h);
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                result.Data[j * w + i] = Data[j * H / h * W + i * W / w];
        return result;
    }
    public Toile Cut(int x, int y, int w, int h)
    {
        var p = new Toile(w, h);
        p.Draw(this, -x, -y);
        return p;
    }
    public Toile Map(Func<uint, uint> change)
    {
        var t = new Toile(W, H);
        for (int i = 0; i < Data.Length; i++)
            if (Data[i] >= 0x80000000)
                t.Data[i] = change(Data[i]);
        return t;
    }
}
