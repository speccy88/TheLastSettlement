using Microsoft.Xna.Framework;
using TheLastSettlement.Colonie;
using TheLastSettlement.Rendu;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    string NightRecap()
    {
        if (S.Result == Result.Won)
            return L("Les trois pierres se sont tues. Le feu de Saule brûle encore.",
                "All three stones have fallen silent. Willow Valley’s fire still burns.");
        if (S.Result == Result.Five)
            return L("Le chef est tombé. Vos habitants peuvent poursuivre l’aventure dans ce village.",
                "The chief has fallen. Keep this village and take your people to Day 30.");
        if (S.Result == Result.Lost)
            return L($"Le foyer a cédé la nuit {S.Day}. Le dernier assaut venait de ", $"Your fire fell on Night {S.Day}. The last wave came from ") +
                (S.Spawned > 0 ? string.Join(" + ", S.Waves[S.Spawned - 1].Roles.Select(r => v.Side(v.Route(S.Waves[S.Spawned - 1], r))).Distinct()) : v.Forecast(S.Day));
        return S.Day switch
        {
            4 => L("Le chef arrive ce soir. Esquivez sa charge puis attaquez.", "The chief arrives tonight. Dodge his charge, then strike back."),
            7 => L("La forge se débloque. Cherchez le maillet dans la mine.", "The forge is available. Find the mallet in the mine."),
            11 => L("Le moulin se débloque. Iris sait comment détourner le courant.", "The mill is available. Iris knows how to divert the river."),
            15 => L("Le plan du bastion est à vous. Construction au jour 20.", "You recovered the bastion plans. Build it on Day 20."),
            19 => L("Les remparts de pierre et le bastion sont disponibles.", "You can now build stone walls and a bastion."),
            29 => L("Dernière aube. Rassemblez vos compagnons à la trappe du nord.", "The final dawn. Gather your companions at the northern hatch."),
            _ => L("La nuit est passée. Les éclaireurs ont repéré les prochains assaillants.", "The night is over. Your scouts have spotted the next raiders.")
        };
    }
    Toile homecoming, gathering;
    int celebration;
    void Report(List<(string label, Action act)> actions)
    {
        var d = S.Today;
        bool lost = S.Result == Result.Lost, last = S.Result is Result.Five or Result.Won;
        int picture = last ? 102 : 0;
        int cx = width / 2, x = cx - 365, y = (height - 402 - picture - actions.Count * 51) / 2;
        var accent = lost ? Rust : Sun;
        Frame(x, y, 730, 402 + picture + actions.Count * 51, accent);
        ui.Pixels(crest.W, crest.H, crest.Data, Rect(x + 32, y + 21, 46, 46));
        Text(header, cx, y + 25, 35, accent, true, 542);
        if (last)
        {
            if (homecoming == null)
            {
                homecoming = Frontispice.Homecoming(S);
                gathering = new Toile(homecoming.W, homecoming.H);
                celebration = 0;
            }
            Frontispice.Gather(homecoming, gathering, S, view.A, reducedMotion ? 0 : ++celebration);
            ui.Pixels(gathering.W, gathering.H, gathering.Data, Rect(x + 32, y + 72, 666, 92));
            y += picture;
        }
        Text(NightRecap(), cx, y + 79, 21, Ivory, true, 660);
        Flat(x + 28, y + 116, 674, 2, Ash);
        Text(L($"Nuit {S.Day}", $"Night {S.Day}"), x + 34, y + 134, 25, Ivory);
        Text(L("Foyer", "Fire"), x + 395, y + 137, 21, Faint);
        Gauge(x + 466, y + 143, 127, v.Hearth.Hp, rules.Hearth, accent, 6);
        Text($"{v.Hearth.Hp}/{rules.Hearth}", x + 647, y + 135, 22, accent, true);
        void Row(int col, int line, string label, int number, bool warning = false)
        {
            int u = x + 34 + col * 348, r = y + 182 + line * 33;
            Text(label, u, r, 21, Faint, false, 226);
            Text(number.ToString(), u + 282, r, 21, warning && number > 0 ? Rust : Ivory, true);
        }
        Row(0, 0, L("Ennemis vaincus", "Enemies defeated"), d.Kills);
        Row(0, 1, L("Blessures", "Wounds"), d.Wounds, true);
        Row(0, 2, L("Secours", "Rescues"), d.Saved);
        Row(1, 0, L("Ouvrages détruits", "Structures lost"), d.Fallen, true);
        Row(1, 1, L("À réparer", "In need of repair"), S.Sites.Count(b => b.Live && b.Hp < v.Max(b)), true);
        Row(1, 2, L("Sans repas", "Went hungry"), d.Missing, true);
        Flat(x + 29, y + 284, 672, 2, Ash);
        Text(L("Livraisons", "Delivered"), x + 34, y + 302, 21, Ivory);
        int[] values = [d.Wood, d.Stone, d.Food];
        for (int i = 0; i < 3; i++)
        {
            ResourceIcon(x + 175 + i * 89, y + 313, i);
            Text($"+{values[i]}", x + 191 + i * 89, y + 302, 21, Sage);
        }
        Text(L($"{d.Meals} repas servis", $"Meals served   {d.Meals}"), x + 544, y + 302, 21, Faint, false, 150);
        string hint = last ? L($"{v.Residents} habitants   •   {S.TotalKills} ennemis vaincus   •   {S.Convoys} convois",
            $"Villagers   {v.Residents}    •    Total defeated   {S.TotalKills}    •    Caravans   {S.Convoys}") :
            lost ? (v.CanRetry(dawn) ? L($"À l’aube du jour {S.Day}, vous aviez {dawn.Wood} bois et {dawn.Stone} pierres.",
                $"At dawn on Day {S.Day}, you had {dawn.Wood} wood and {dawn.Stone} stone.")
                : L("Ancienne sauvegarde sans point de reprise.", "Older save with no dawn checkpoint."))
            : L("Prochain assaut   •   ", "Next raid   •   ") + v.Forecast(S.Day + 1);
        Text(hint, cx, y + 344, 22, accent, true, 654);
        for (int i = 0; i < actions.Count; i++)
            Button(x + 53, y + 386 + i * 51, 624, 45, actions[i].label, sel == i, actions[i].act, i);
    }
}
