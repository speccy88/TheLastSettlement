using Microsoft.Xna.Framework;
using Triforge.Api;
using TheLastSettlement.Colonie;
using TheLastSettlement.Rendu;
using static TheLastSettlement.Rendu.Toile;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    readonly Toile[] previews = new Toile[8];
    Toile lowered;
    Toile Model(Kind kind)
    {
        var source = view.A[Motifs.Key(kind)];
        if (kind != Kind.Bridge)
            return source;
        if (lowered == null)
        {
            lowered = source.Cut(0, 0, source.W, source.H);
            Paysage.DrawDeck(lowered, 56, 74, 0);
        }
        return lowered;
    }
    // All thumbnails are cut in memory, after the player's artwork is loaded.
    Toile Icon(int i)
    {
        if (previews[i] != null)
            return previews[i];
        var icon = new Toile(64, 32);
        if (i == 7)
        {
            for (int k = 0; k < 3; k++)
            {
                icon.Disc(32, 27, 4 - k, 4 - k, k == 0 ? Paysage.Ink : k == 1 ? C(0xb56936) : Paysage.Gold);
                icon.Disc(32, 6, 4 - k, 4 - k, k == 0 ? Paysage.Ink : k == 1 ? Paysage.Gold : C(0x295056));
            }
            for (int y = 0; y < 20; y++)
            {
                int w = (int)(4 + Math.Sqrt(y * 2.3) + Math.Max(0, y - 13) * .66);
                icon.Box(32 - w, 7 + y, 2 * w + 1, 1, Paysage.Ink);
                icon.Box(33 - w, 7 + y, 2 * w - 1, 1, C(0xaf5a35));
                icon.Box(33 - w, 7 + y, 2 * w - 5, 1, y == 13 ? C(0xc67b3c) : Paysage.Gold);
                icon.Box(34 - w, 7 + y, 2, 1, Paysage.Cream);
            }
            icon.Box(18, 23, 28, 2, C(0xf4ac4a));
            icon.Box(18, 23, 26, 1, Paysage.Cream);
        }
        else if (i == 6)
        {
            icon.Feet(view.A.Person(1, 0, 0), 16, 26);
            icon.Feet(view.A.Person(3, 0, 0), 48, 26);
            icon.Feet(view.A.Person(2, 0, 0), 32, 31);
        }
        else
        {
            var sprite = Model((Kind)i);
            int left = sprite.W, right = -1, top = sprite.H, bottom = 0;
            for (int j = 0; j < sprite.H; j++)
                for (int k = 0; k < sprite.W; k++)
                    if (sprite.Get(k, j) >= 0x80000000)
                    {
                        left = Math.Min(left, k);
                        right = Math.Max(right, k);
                        top = Math.Min(top, j);
                        bottom = Math.Max(bottom, j);
                    }
            if (right >= left)
            {
                int w = right - left + 1, h = bottom - top + 1;
                double scale = Math.Min(1.6, Math.Min(54.0 / w, 31.0 / h));
                var cropped = sprite.Cut(left, top, w, h).Resize((int)(w * scale), (int)(h * scale));
                icon.Feet(cropped, 32, (icon.H + cropped.H) / 2);
            }
        }
        return previews[i] = icon.Resize(104, 52);
    }

    string UseOf(Kind kind) => kind switch
    {
        Kind.Wall => L("Bloque les ennemis et les tirs.", "Stops raiders and arrows."),
        Kind.Gate => L("Passage réservé aux alliés.", "Lets allies through."),
        Kind.Tower => L("Affectez un garde pour tirer.", "Needs a guard to shoot."),
        Kind.House => L("Deux lits pour les rescapés.", "Two beds for new villagers."),
        Kind.Farm => L("Affectez un cueilleur au champ.", "Foragers grow food here."),
        Kind.Bridge => L("Accès au hameau et au commerce.", "Opens the road to trade."),
        Kind.Keep => L("Baliste autonome.", "Self-firing ballista."),
        Kind.Mill => L("Augmente les livraisons.", "Boosts deliveries."),
        Kind.Smithy => L("Améliore l’épée et les outils.", "Upgrade sword and tools."),
        _ => L("Rempart renforcé.", "Reinforced wall.")
    };
    (int x, int y) Spoke(int i)
    {
        double angle = i * Math.PI / 4;
        return (width / 2 + (int)(262 * Math.Sin(angle)), height / 2 - (int)(188 * Math.Cos(angle)));
    }
    void Wheel()
    {
        int cx = width / 2, cy = height / 2;
        Flat(0, 0, width + 1, height + 1, new Color(3, 10, 26, 139));
        buttons.Clear();
        for (int i = 0; i < 8; i++)
        {
            int index = i;
            var (x, y) = Spoke(i);
            bool active = wheel == i;
            bool priced = i < 6 && v.Shortfall(rules.Buildings[(Kind)i]) != "";
            string label = i == 6 ? L("Habitants", "Villagers") : i == 7 ? L("Cloche", "Bell") : v.NameOf((Kind)i);
            if (active)
            {
                Flat(x - 80, y - 50, 160, 100, Sun);
                Flat(x - 83, y - 46, 166, 92, Sun);
            }
            Frame(x - 78, y - 48, 156, 96, active ? Sun : Harbor, active);
            var pic = Icon(i);
            ui.Pixels(pic.W, pic.H, pic.Data, Rect(x - 60, y - 42, 120, 60));
            Text(label, x, y + 17, 22, active ? Sun : Ivory, true, 138);
            if (i < 6)
                Text((i + 1).ToString(), x - 61, y - 38, 17, priced ? Rust : Faint, true);
            if (priced)
                Text("–", x + 61, y - 38, 20, Rust, true);
            buttons.Add((Rect(x - 78, y - 48, 156, 96), () => Pick(index)));
        }
        Frame(cx - 166, cy - 67, 332, 134, Sun);
        if (wheel < 6)
        {
            var b = rules.Buildings[(Kind)wheel];
            string missing = v.Shortfall(b);
            ResourceIcon(cx - 113, cy - 39, 0);
            Text($"{b.Wood}", cx - 95, cy - 51, 23, b.Wood > S.Wood ? Rust : Ivory);
            ResourceIcon(cx - 42, cy - 39, 1);
            Text($"{b.Stone}", cx - 24, cy - 51, 23, b.Stone > S.Stone ? Rust : Ivory);
            Text($"{b.Seconds} s", cx + 81, cy - 51, 23, Sun, true);
            Text(UseOf((Kind)wheel), cx, cy - 15, 21, Ivory, true, 302);
            Text(missing == "" ? L($"{ActionKey}   Choisir", $"{ActionKey}   Choose") : missing, cx, cy + 21, 21, missing == "" ? Sage : Rust, true, 302);
        }
        else
        {
            Text(wheel == 6 ? L($"{v.Residents} habitants", $"{v.Residents} villagers") : v.Label(S.Order), cx, cy - 53, 24, Sun, true, 302);
            Text(wheel == 6 ? L("Métiers, blessures et postes", "Jobs, injuries and posts") : L("Rappel, défense et crépuscule", "Recall, defend or skip to dusk"), cx, cy - 15, 21, Ivory, true, 302);
            Text(L($"{ActionKey}   Choisir", $"{ActionKey}   Choose"), cx, cy + 21, 21, Sage, true);
        }
        Button(cx - 187, cy + 251, 181, 44, AttackKey + L("  Fermer", "  Close"), false, Back);
        PlanButton(cx + 6, cy + 251, 181);
        string speed = planned ? L("Temps suspendu", "Time paused") : L("Temps ralenti", "Time slowed");
        if (FirstDay)
        {
            string key = device == Device.Mouse ? "" : Controls("H", Bind(Buttons.X)) + "   ";
            Button(cx - 189, cy - 321, 378, 44, key + L("Plans du premier soir", "First night plans"), false, () => Show(Page.Tips));
            Frame(cx - 94, cy - 274, 188, 32, planned ? Sage : Brass);
            Text(speed, cx, cy - 268, 18, planned ? Sage : Ivory, true);
        }
        else
        {
            Frame(cx - 153, cy - 305, 306, 45, planned ? Sage : Brass);
            Text(speed, cx, cy - 294, 21, planned ? Sage : Ivory, true);
        }
        if (S.Campaign)
            Button(cx + 197, cy + 251, 287, 44, Bind(Buttons.Y) + L("   Ateliers", "   Workshops"), false, () => Show(Page.Plans));
        UndoButton(cx - 484, cy + 251);
    }
}
