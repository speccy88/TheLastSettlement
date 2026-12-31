using Microsoft.Xna.Framework;
using TheLastSettlement.Colonie;
using Item = TheLastSettlement.Colonie.Item;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    string Reward(int n) => n switch
    {
        1 => L("Pic et maillet", "Pickaxe and mallet"),
        2 => L("Hache d’acier", "Steel axe"),
        3 => L("Maël et semences", "Maël and seeds"),
        4 => v.Sites[Plan.Bridge]?.Live == true
            ? v.Open ? L("Pont abaissé", "Bridge down") : L("Pont levé", "Bridge up")
            : L("Accès à l’est", "East bank access"),
        5 => L("Iris, Jo et commerce", "Iris, Jo and trade"),
        6 => L("Vie maximale +30", "+30 max HP"),
        _ => S.Day == 30 ? L("Sceller la faille", "Seal the rift") : L("Raccourci", "Shortcut")
    };
    void Journal(List<(string label, Action act)> entries)
    {
        const int w = 946;
        int actions = entries.Count - (StopCount - 1);
        int h = 494 + (actions - 1) * 50, x = (width - w) / 2, y = (height - h) / 2;
        int l = x + 34, r = x + 405, d = S.Campaign ? 30 : 5;
        Frame(x, y, w, h, Sun);
        ui.Pixels(crest.W, crest.H, crest.Data, Rect(l, y + 20, 44, 44));
        Text(header, l + 60, y + 23, 33, Sun, false, 448);
        Text(L($"Jour {S.Day}/{d}", $"Day {S.Day}/{d}") + "   •   " + v.ChapterName, x + 702, y + 32, 22, Ivory, true, 410);
        Text(v.Objective, l, y + 72, 22, Ivory, false, w - 72);
        int span = w - 68;
        for (int i = 1; i <= d; i++)
        {
            int u = l + span * (i - 1) / d, len = l + span * i / d - u - 3;
            Flat(u, y + 111, len, 7, i == S.Day ? Sun : i < S.Day ? Sage : Ash);
            if (i % 5 == 0)
                Flat(u + len - 3, y + 108, 3, 13, i < S.Day ? Sage : Brass);
        }
        Flat(r - 21, y + 142, 2, 293, Ash);
        int top = y + 141;
        Text(L("Équipement", "Equipment"), l, top, 25, Sun);
        Text(L("Vie", "HP") + $"   {H.Hp}/{v.MaxLife}", l, top + 40, 21, H.Hp <= 30 ? Rust : Ivory);
        Gauge(l + 142, top + 47, 172, H.Hp, v.MaxLife, H.Hp <= 30 ? Rust : Sage, 5);
        Text((S.Tempered ? L("Épée trempée", "Tempered sword") : L("Épée", "Sword")) + $"   {v.SwordPower}   •   " + L("Bouclier", "Shield"), l, top + 74, 21, Ivory, false, 329);
        Text((S.Axe ? L("Hache d’acier", "Steel axe") : L("Hache de bois", "Wooden axe")) +
            (S.Tools ? L("   •   Pic et maillet", "   •   Pickaxe and mallet") : ""), l, top + 104, 21, Ivory, false, 330);
        Text(H.Cargo == Item.None ? L("Bras libres", "Hands free") : L($"Charge   {H.Count} {v.Label(H.Cargo)}", $"Carrying   {H.Count} {v.Label(H.Cargo)}"),
            l, top + 135, 21, H.Cargo == Item.None ? Faint : Sage, false, 325);
        Flat(l, top + 175, 331, 2, Ash);
        Text(L("Stock disponible", "Available supplies"), l, top + 190, 24, Sun);
        int[] amount = [S.Wood, S.Stone, S.Food, S.Rubies];
        for (int i = 0; i < 4; i++)
        {
            int u = l + i * 83;
            ResourceIcon(u + 9, top + 243, i);
            Text($"{amount[i]}", u + 28, top + 232, 22, Ivory, false, 51);
        }
        Text(L($"Réservés   {v.Reserved(Item.Wood)} bois   •   {v.Reserved(Item.Stone)} pierres",
            $"Reserved   {v.Reserved(Item.Wood)} wood   •   {v.Reserved(Item.Stone)} stone"), l, top + 269, 20, Faint, false, 328);
        Text(L("Expéditions", "Expeditions"), r, top, 25, Sun);
        Text(L("Choisir pour voir sur la carte", "Select to view on map"), r + 355, top + 5, 19, Faint, true, 278);
        for (int n = 1; n < StopCount; n++)
        {
            int cy = top + 36 + (n - 1) * 37, k = actions + n - 1;
            var fg = sel == k ? Sun : Reached(n) ? Sage : Ivory;
            if (sel == k)
                Frame(r - 4, cy, 513, 37, Sun, true);
            else
                Flat(r + 6, cy + 36, 491, 1, Ash);
            Flat(r + 8, cy + 9, 20, 20, Reached(n) ? Sage : Harbor);
            if (Reached(n))
            {
                for (int i = 0; i < 4; i++)
                    Flat(r + 11 + i, cy + 18 + i, 3, 3, Coal);
                for (int i = 0; i < 9; i++)
                    Flat(r + 15 + i, cy + 21 - i, 3, 3, Coal);
            }
            else
                Text($"{n + 1}", r + 18, cy + 9, 18, Ivory, true);
            Text(PlaceName(n), r + 39, cy + 8, 21, fg, false, 207);
            Text(entries[k].label, r + 263, cy + 9, 20, Reached(n) ? Sage : Faint, false, 232);
            var hit = Rect(r - 4, cy, 513, 37);
            buttons.Add((hit, entries[k].act));
            choices.Add((hit, k));
        }
        int bottom = y + 466;
        for (int i = 0; i < actions; i++)
        {
            bool back = i == actions - 1, last = i >= actions - 2;
            int by = bottom + Math.Min(i, actions - 2) * 50;
            Button(back ? x + 658 : l, by, back ? 254 : last ? 614 : 878, 44,
                entries[i].label, sel == i, entries[i].act, i);
        }
    }
}
