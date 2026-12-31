using Microsoft.Xna.Framework;
using Triforge.Api;
using TheLastSettlement.Colonie;
using Item = TheLastSettlement.Colonie.Item;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    static readonly Color Brass = new(186, 145, 87), Harbor = new(87, 137, 144), Ash = new(46, 53, 69);
    void Gauge(int x, int y, int w, int amount, int total, Color col, int segments = 0)
    {
        Flat(x - 1, y - 1, w + 2, 12, new Color(7, 14, 24));
        Flat(x, y, w, 10, Ash);
        int fill = Math.Clamp(w * amount / Math.Max(1, total), 0, w);
        Flat(x, y, fill, 10, col);
        Flat(x, y, fill, 2, Color.Lerp(col, Ivory, .48f));
        Flat(x, y + 8, fill, 2, Color.Lerp(col, Coal, .34f));
        for (int i = 1; i < segments; i++)
            Flat(x + i * w / segments, y, 2, 10, Coal);
    }
    void Vitality()
    {
        Frame(13, 60, 194, 39, H.Hp <= 30 ? Rust : Harbor);
        // Nine-pixel heart, with a white glint and a dark lower lip.
        int x = 36, y = 78;
        Flat(x - 9, y - 5, 18, 7, Rust);
        Flat(x - 7, y - 7, 5, 3, Rust);
        Flat(x + 2, y - 7, 5, 3, Rust);
        for (int i = 0; i < 4; i++)
            Flat(x - 7 + i * 2, y + 2 + i * 2, 14 - i * 4, 2, i == 3 ? new Color(192, 68, 62) : Rust);
        Flat(x - 6, y - 4, 3, 3, Ivory);
        Gauge(55, 74, 94, H.Hp, v.MaxLife, H.Shield ? Sage : Rust, 5);
        Text($"{H.Hp}", 176, 68, 20, H.Hp <= 30 ? Rust : Ivory, true);
        buttons.Add((Rect(13, 60, 194, 39), () => Show(Page.Inventory)));
        if (menu == Page.None)
            Button(211, 60, 158, 39, MapKey + L("   Carte", "   Map"), false, () => Show(Page.Map));
    }
    void TimeAndFire()
    {
        bool day = v.Phase == Phase.Day, night = v.Phase == Phase.Night;
        int x = width - 281;
        var ink = night ? Rust : day ? Sun : new Color(255, 156, 97);
        Frame(x, 12, 268, 87, night ? Rust : Brass);
        int secs = day ? (rules.DaySeconds * Hz - S.Clock + Hz - 1) / Hz : night
            ? v.NightTick / Hz : (-v.NightTick + Hz - 1) / Hz;
        string heading = night ? L("Nuit", "Night") : L("Jour", "Day");
        Text($"{heading} {S.Day}/{(S.Campaign ? 30 : 5)}", x + 13, 23, 20, ink, false, day ? 82 : 101);
        if (day)
        {
            int minute = 360 + S.Clock * 720 / (rules.DaySeconds * Hz);
            Text($"{minute / 60:00}:{minute % 60:00}", x + 101, 24, 18, Ivory, false, 51);
        }
        Text(day ? L("Soir", "Dusk") : night ? L("Siège", "Siege") : L("Assaut", "Raid"), x + (day ? 161 : 126), 23, 19, Faint, false, day ? 40 : 63);
        Text($"{secs / 60}:{secs % 60:00}", x + 208, 22, 21, Ivory, false, 51);
        Flat(x + 15, 51, 237, 4, Ash);
        int elapsed = night ? 237 * S.Spawned / Math.Max(S.Waves.Count, 1) :
            day ? 237 * S.Clock / (Hz * rules.DaySeconds) : 237 * (S.Clock - Hz * rules.DaySeconds) / (Hz * rules.DuskSeconds);
        Flat(x + 15, 51, elapsed, 4, ink);
        Flat(x + 13 + elapsed, 49, 4, 8, Ivory);
        Text(L("Foyer", "Fire"), x + 15, 65, 21, Ivory);
        var fuel = v.Hearth.Hp <= rules.Hearth / 3 ? Rust : Sun;
        Gauge(x + 76, 71, 120, v.Hearth.Hp, rules.Hearth, fuel, 6);
        Text($"{v.Hearth.Hp}", x + 225, 64, 22, fuel, true);
        buttons.Add((Rect(x, 12, 268, 87), () => Show(Page.Bell)));
    }
    void Interactions()
    {
        Threats();
        Numbers();
        int cx = width / 2;
        int footY = (int)((H.Y - view.Oy) * view.Zoom / uiScale);
        int footX = (int)((H.X - view.Ox) * view.Zoom / uiScale);
        int y = height - 57;
        bool low = footY > height - 74;
        if (H.Room == Place.Valley)
            Button(13, low && footX < 220 ? y - 81 : y, 175, 43, BuildKey + L("    Bâtir", "    Build"), false, () => Show(Page.Wheel));
        else
            Button(13, y, 175, 43, Controls("I", Game.Controls.Controller(Buttons.X)?.Name ?? "Y") + L("    Sac", "    Pack"), false, () => Show(Page.Inventory));
        Button(width - 199, low && footX > width - 221 ? y - 81 : y, 186, 43, Bind(Buttons.Start) + "    Menu", false, () => Show(Page.Pause));
        var c = Current;
        bool working = H.Work != Work.None;
        string action = H.Down > 0 ? L($"Secours dans {(H.Down + Hz - 1) / Hz} s", $"Help arrives in {(H.Down + Hz - 1) / Hz}s")
            : working ? H.Work switch
            {
                Work.Build => L("Construction", "Building"),
                Work.Repair => L("Réparation", "Repairing"),
                _ => L("Récolte", "Gathering")
            }
            : c.Type != Target.None ? ActionKey + "    " + c.Label
            : planned ? (H.Room == Place.Valley ? BuildKey + L("   Planifier une construction", "   Plan a building") : "")
            : H.Cargo != Item.None ? v.DeliveryTip(H)
            : v.Phase == Phase.Night || H.Room is Place.Vault or Place.Source
                ? L($"{AttackKey}   Épée     •     {ShieldKey}   Bouclier", $"{AttackKey}   Sword     •     {ShieldKey}   Shield")
            : guidance && device == Device.Mouse && S.Tick < Hz * 22
                ? L("Maintenez le clic gauche pour marcher. Clic droit pour frapper.", "Hold left click to walk. Right click to strike.")
            : guidance && S.Tick < Hz * 22
                ? L($"{Controls("Flèches", "Stick")}   Marcher     •     {ActionKey}   Agir     •     {AttackKey}   Épée", $"{Controls("Arrows", "Stick")}   Move     •     {ActionKey}   Interact     •     {AttackKey}   Sword")
            : "";
        int centerY = low ? 111 : y;
        if (action != "")
        {
            Frame(cx - 261, centerY, 522, 43, H.Down > 0 ? Rust : working ? Sun : Harbor);
            if (working)
            {
                int total = Math.Max(1, v.WorkTotal);
                Text(action, cx - 240, centerY + 10, 20, Sun, false, 116);
                Gauge(cx - 116, centerY + 17, 127, v.WorkNow, total, Sage);
                Text($"{v.WorkNow * 100 / total}%", cx + 25, centerY + 11, 19, Ivory);
                Text(ActionKey + L("  Arrêter", "  Stop"), cx + 167, centerY + 11, 19, Faint, true, 150);
            }
            else if (guidance && H.Down == 0 && c.Multiple)
            {
                Text(action, cx - 74, centerY + 10, 21, Ivory, true, 337);
                Flat(cx + 102, centerY + 8, 2, 27, Ash);
                Text(NextKey + L("   Cible", "   Next"), cx + 179, centerY + 11, 19, Sage, true, 134);
            }
            else
                Text(action, cx, centerY + 10, 21, H.Down > 0 ? Rust : Ivory, true, 490);
            if (working || c.Type != Target.None && H.Down == 0)
                buttons.Add((Rect(cx - 261, centerY, 522, 43), () => Interact(c)));
        }
        if (S.HintLife > 0 && S.HintEnglish == english && !string.IsNullOrEmpty(S.Hint) &&
            !(v.Phase == Phase.Night && S.Foes.Any(f => f.Warning > 0 && f.Room == H.Room)))
        {
            int pos = low ? 161 : footY > height - 142 ? 110 : centerY - 47;
            Frame(cx - 259, pos, 518, 39, Brass);
            Text(S.Hint, cx, pos + 8, 21, Sun, true, 490);
        }
    }
    readonly TheLastSettlement.Rendu.Impacts impacts = new();
    void Numbers()
    {
        impacts.BeginFrame();
        int lastX = -500, lastY = -500;
        foreach (var cue in v.Cues)
        {
            if (cue.Room != H.Room || cue.Amount <= 0)
                continue;
            int age = S.Tick - cue.Tick;
            bool goods = cue.Type is Effect.Delivery or Effect.Gem;
            if (!goods)
            {
                if (reducedMotion || age > 18)
                    continue;
                var pic = impacts.Image(cue.Type, cue.Amount);
                var loc = impacts.Position(cue.Type, cue.X - view.Ox, cue.Y - view.Oy, age, view.P.W, view.P.H, pic.W);
                if (loc is { } at)
                {
                    int z = view.Zoom;
                    ui.Pixels(pic.W, pic.H, pic.Data, new Rectangle(at.x * z, at.y * z, pic.W * z, pic.H * z));
                }
                continue;
            }
            int x = (int)((cue.X - view.Ox) * view.Zoom / uiScale);
            int y = (int)((cue.Y - view.Oy - 29) * view.Zoom / uiScale) - (reducedMotion ? 0 : age * 2);
            if (Math.Abs(x - lastX) < 52 && Math.Abs(y - lastY) < 23)
                y = lastY - 24;
            if (y < 108 || y > height - 89 || x < 26 || x > width - 26)
                continue;
            lastX = x;
            lastY = y;
            Flat(x - 32, y - 2, 64, 26, Coal);
            ResourceIcon(x - 17, y + 10, (int)cue.Item - 1);
            Text("+" + cue.Amount, x + 10, y, 20, Sage, true);
        }
    }
}
