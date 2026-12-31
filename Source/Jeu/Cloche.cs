using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    string ThreatTip()
    {
        bool Coming(Role role) => S.Waves.Skip(S.Spawned).Any(g => g.Roles.Contains(role)) ||
            S.Foes.Any(f => f.Room == Place.Valley && f.Role == role);
        if (Coming(Role.Chief))
            return L("Le chef charge en ligne droite. Esquivez et ripostez dès qu’il est étourdi.",
                "The chief charges in a straight line. Step aside, then strike while he’s stunned.");
        if (Coming(Role.Breaker))
            return L("Le briseur démolit les palissades. Interceptez-le avant qu’il atteigne vos murs.",
                "Breakers tear through palisades. Intercept them before they reach your walls.");
        if (Coming(Role.Wing))
            return L("Les ailes franchissent murs et rivières. Gardez un archer près du foyer.",
                "Wings fly over walls and rivers. Station a guard near the fire.");
        if (Coming(Role.Bow))
            return L("Abritez-vous derrière une palissade, puis approchez de l’archer à couvert.",
                "A palisade stops arrows. Close the distance using your walls for cover.");
        if (S.People.Any(v.Posted))
            return L("Les pillards visent la réserve. Gardez le chemin des livraisons à l’œil.",
                "Raiders target the storehouse. Keep an eye on the supply road.");
        return L("Une tour sans garde ne tire pas. Affectez un habitant à la garde.",
            "An empty tower can’t shoot. Assign a villager to guard duty.");
    }
    string OrderHint() => sel switch
    {
        0 => L("Tout le monde rentre, même les gardes.", "Everyone comes home, including guards."),
        1 => L("Les ouvriers défendent le village.", "Workers join the defense."),
        2 => L("Les gardes reprennent leur poste.", "Guards return to their posts."),
        3 when v.Phase == Phase.Day => L("Le temps de travail restant sera perdu.", "Skip the remaining work time."),
        _ => L("Conserver les ordres en cours.", "Keep current orders.")
    };
    void BellPanel(List<(string label, Action act)> opts)
    {
        int x = width / 2 - 513, y = (height - 532) / 2;
        int l = x + 33, r = x + 438;
        Frame(x, y, 1026, 532, Sun);
        Text(header, l, y + 23, 33, Sun);
        Text(L($"Nuit {S.Day}   •   Rapport des éclaireurs", $"Night {S.Day}   •   Scout report"),
            r, y + 31, 25, Ivory, false, 455);
        Text(L("Pause", "Paused"), x + 924, y + 32, 20, Sage);
        Flat(l, y + 78, 960, 2, Ash);
        Flat(r - 22, y + 98, 2, 337, Ash);
        Text(v.Label(S.Order), l, y + 99, 23, Sage);
        Text(L($"{v.Isolated} sur la rive est", $"East bank   {v.Isolated}"), l, y + 133, 21,
            v.Isolated > 0 && !v.Open ? Rust : Faint);
        var bell = Icon(7);
        ui.Pixels(bell.W, bell.H, bell.Data, Rect(l + 251, y + 95, 113, 62));
        for (int i = 0; i < opts.Count; i++)
            Button(l, y + 174 + i * 48, 363, 44, opts[i].label, sel == i, opts[i].act, i);
        Text(OrderHint(), l, y + 424, 19, Sun, false, 363);
        Text(L("Arrivée", "ETA"), r + 4, y + 99, 19, Faint);
        Text(L("Origine", "From"), r + 110, y + 99, 19, Faint);
        Text(L("Groupe", "Raiders"), r + 267, y + 99, 19, Faint);
        int step = Math.Min(80, 307 / Math.Max(1, S.Waves.Count));
        for (int i = 0; i < S.Waves.Count; i++)
        {
            var g = S.Waves[i];
            int row = y + 130 + step * i, cy = row + step / 2;
            bool sent = i < S.Spawned;
            if (i == S.Spawned)
                Flat(r - 4, row + 1, 557, step - 1, Sea);
            else
                Flat(r, row, 548, 1, Ash);
            int secs = Math.Max(0, (g.At - v.NightTick + Hz - 1) / Hz);
            string countdown = sent ? "—" : $"{secs / 60}:{secs % 60:00}";
            string sides = sent ? L("Déployé", "Deployed")
                : string.Join(" + ", g.Roles.Select(role => v.Side(v.Route(g, role))).Distinct());
            Text(countdown, r + 5, cy - 12, 22, i == S.Spawned ? Sun : Ivory);
            Text(sides, r + 110, cy - 11, 21, sent ? Faint : Ivory, false, 138);
            for (int j = 0; j < g.Roles.Length; j++)
            {
                int w = Math.Min(101, 281 / g.Roles.Length), u = r + 253 + w * j;
                var role = g.Roles[j];
                var pic = view.A[role.ToString() + "0"];
                ui.Pixels(pic.W, pic.H, pic.Data, Rect(u, cy - 29, w, 36));
                Text(v.NameOf(role), u + w / 2, cy + 8, 17, role == Role.Chief ? Sun : Faint, true, w - 3);
            }
        }
        Flat(l, y + 461, 960, 2, Ash);
        Text(ThreatTip(), width / 2, y + 482, 22, Ivory, true, 951);
    }
}
