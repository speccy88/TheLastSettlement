using static TheLastSettlement.Rendu.Toile;
namespace TheLastSettlement.Rendu;

public static partial class Frontispice
{
    // Draw only the moving details over the same hand-painted valley.
    public static void Evening(Toile original, Toile t, int time)
    {
        Array.Copy(original.Data, t.Data, t.Data.Length);
        int w = t.W, baseY = t.H - 22, lake = baseY * 78 / 100, sun = w * 63 / 100;
        int fire = w * 34 / 100;
        for (int i = 0; i < 32; i++)
        {
            int x = (Hash(i, 3) * w + Hash(i, 4)) % w, y = Hash(5, i) * baseY / 850;
            if (y > t.H / 9 && x > w / 10 && x < w * 9 / 10)
                continue;
            int glint = (int)(102 + Math.Sin(time * .042 + i * 4.2) * 99);
            t.Dot(x, y, Lueur, glint);
            if (glint > 165)
            {
                t.Box(x - 1, y, 3, 1, Or, (glint - 165) * 3);
                t.Box(x, y - 1, 1, 3, Or, (glint - 165) * 3);
            }
        }
        for (int s = 0; s < 19; s++)
        {
            int y = lake + 3 + Hash(7, s) % Math.Max(1, baseY - lake - 16);
            int x = sun - 14 + Hash(12, s) % 29 + (int)(5 * Math.Sin(.027 * time + s * 93));
            int phase = (time + 61 * s) % 110;
            int length = 1 + Math.Min(phase, 109 - phase) / 5;
            t.Box(x - length / 2, y, length, 1, Lueur, length * 13);
        }
        int glow = 27 + (int)(7 * Math.Sin(time * .15) + 3 * Math.Sin(time * .31));
        t.Disc(fire, baseY - 23, 16, 13, C(0xff9029), glow);
        for (int j = 0; j < 11; j++)
        {
            int age = (time / 2 + j * 23) % 42;
            int x = fire + (int)(Math.Sin(age * .27 + j) * 4 + age * .24);
            int y = baseY - 26 - age;
            t.Dot(x, y, Or, 255 - 6 * age);
            if (age < 6)
                t.Dot(x, y + 1, Lueur);
        }
        for (int i = 0; i < 10; i++)
        {
            int age = (time / 3 + i * 9) % 62;
            int x = w * 81 / 100 + 7 + age / 4 + (int)(Math.Sin(.65 * i + age * .18) * 2);
            int y = lake - 17 - age / 2;
            t.Disc(x, y, 1 + age / 19, 2 + age / 24, C(0xfab69b), 64 - age);
        }
    }
}
