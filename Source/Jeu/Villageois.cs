using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    Worker[] Roster() => S.People.Where(a => a.Task is not (Errand.Caravan or Errand.Returning)).ToArray();
    string Activity(Worker a)
    {
        if (a.Wound > 0)
            return L($"Blessé   •   {(a.Wound + Hz - 1) / Hz} s", $"Wounded   •   {(a.Wound + Hz - 1) / Hz}s");
        if (a.Away)
            return L("En expédition", "On expedition");
        if (!v.Open && Valley.OnSide(a.Tile))
            return L("Isolé à l’est", "Stranded east");
        if (!a.Hired)
            return a.Task == Errand.Waiting ? L("Il faut un lit", "Needs a bed") : L("Vous suit", "Following you");
        if (a.Cargo != Item.None)
            return L($"Livre   {a.Count} {v.Label(a.Cargo)}", $"Hauling   {a.Count} {v.Label(a.Cargo)}");
        if (a.Intro != 0)
            return a.Intro == 2 ? L("Attise le feu", "Tending the fire") : L("Inspecte la route", "Scouting");
        if (S.Order == Order.Recall)
            return L("Rappel au camp", "Recalled");
        if (a.Job == Job.Guard)
            return v.Posted(a) ? L("Dans la tour", "On watch")
                : a.Tower != 0 ? L("Monte à la tour", "Taking post") : L("En patrouille", "Patrolling");
        if (S.Order == Order.Defend)
            return L("Défend le camp", "Defending camp");
        if (v.Phase == Phase.Night)
            return L("À l’abri", "Seeking shelter");
        if (a.Target < 0)
            return L("Disponible", "Available");
        if (v.Sites[a.Target] is Site b)
            return !b.Done ? $"{v.NameOf(b.Kind)}   {b.Progress * 100 / v.Needed(b)}%"
                : a.Job == Job.Build ? L($"Répare   {b.Hp * 100 / v.Max(b)}%", $"Repairing   {b.Hp * 100 / v.Max(b)}%")
                : L($"Cultive   {b.Growth / (rules.WorkSeconds * Hz)}%", $"Farming   {b.Growth / (rules.WorkSeconds * Hz)}%");
        return a.Progress <= 0 ? L("En route", "Walking")
            : L($"Récolte   {a.Progress / (rules.WorkSeconds * Hz)}%", $"Gathering   {a.Progress / (rules.WorkSeconds * Hz)}%");
    }
    void Villagers(List<(string label, Action act)> entries)
    {
        var people = Roster();
        int cx = width / 2, step = Math.Min(73, 426 / Math.Max(people.Length, 1));
        int w = 778, h = 208 + people.Length * step, x = cx - w / 2, y = (height - h) / 2;
        Frame(x, y, w, h, Sun);
        Text(header, x + 28, y + 21, 33, Sun);
        Text(v.Label(S.Order), x + w - 174, y + 28, 21, Sage, true, 297);
        Text(L($"{v.Residents} habitants    •    {v.Beds} lits    •    Ce soir   {S.Food} / {v.Residents} vivres",
            $"{v.Residents} villagers    •    {v.Beds} beds    •    Supper   {S.Food} / {v.Residents} food"),
            x + 28, y + 66, 22, S.Food >= v.Residents ? Ivory : Rust);
        y += 108;
        for (int i = 0; i < people.Length; i++)
        {
            var a = people[i];
            int cy = y + (step - 6) / 2;
            bool focus = i == sel;
            Frame(x + 24, y, w - 48, step - 6, focus ? Sun : Harbor, focus);
            var person = view.A.Person(a.Look, 0, 0);
            ui.Pixels(person.W, person.H, person.Data, Rect(x + 33, y + 2, 55, step - 11));
            Text(a.Name, x + 96, cy - 13, 24, focus ? Sun : Ivory, false, 115);
            Text(a.Hired ? v.Label(a.Job) : L("Rescapé", "Survivor"), x + 219, cy - 11, 21, Faint, false, 132);
            Text(Activity(a), x + 365, cy - 11, 21, a.Wound > 0 ? Rust : Sage, false, 217);
            Gauge(x + 598, cy - 4, 75, a.Hp, 60, a.Hp >= 20 ? Sage : Rust);
            Text($"{a.Hp}", x + 710, cy - 11, 21, Ivory, true);
            buttons.Add((Rect(x + 24, y, w - 48, step - 6), entries[i].act));
            choices.Add((Rect(x + 24, y, w - 48, step - 6), i));
            y += step;
        }
        int n = people.Length;
        Button(x + 24, y + 15, 360, 51, entries[n].label, sel == n, entries[n].act, n);
        Button(x + 394, y + 15, 360, 51, entries[n + 1].label, sel == n + 1, entries[n + 1].act, n + 1);
    }
}
