using Triforge.Api;
using TheLastSettlement.Rendu;
using TheLastSettlement.Colonie;
using Microsoft.Xna.Framework;
using static TheLastSettlement.Colonie.Plan;
using Item = TheLastSettlement.Colonie.Item;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    const int StopCount = 8;
    int pin = -1;
    Toile chart;
    Itinerary route;
    (int from, int dest, int revision) pathKey = (-1, -1, -1);
    int Location => H.Room == Place.Valley ? H.Tile : H.Outside;
    Itinerary PathTo(int tile)
    {
        var key = (Location, tile, v.Revision);
        if (pathKey != key)
        {
            pathKey = key;
            route = v.TrailTo(Location, tile);
        }
        return route;
    }

    int PlaceAt(int n) => n switch
    {
        0 => Fire,
        1 => Plan.Id(27, 9),
        2 => Plan.Id(7, 21),
        3 => Plan.Id(25, 53),
        4 => Bridge,
        5 => S.Family ? Plan.Id(54, 30) : Plan.Id(50, 33),
        6 => Plan.Id(33, 29),
        _ => Plan.Id(31, 26)
    };
    string PlaceName(int n) => n switch
    {
        0 => L("Feu du village", "Village fire"),
        1 => L("Mine du nord", "Northern mine"),
        2 => L("Abri des Pins", "Pine Shelter"),
        3 => L("Chariot du sud", "Southern wagon"),
        4 => L("Pont-levis", "Drawbridge"),
        5 => S.Family ? L("Comptoir", "Trading post") : L("Hameau de l’est", "Eastern hamlet"),
        6 => L("Stèle d’ambre", "Amber stone"),
        _ => S.Day < 30 ? L("Trappe", "Hatch") : L("Faille", "Rift")
    };
    bool Reached(int n) => n switch
    {
        1 => S.Tools,
        2 => S.AxeFound,
        3 => S.Seeds,
        4 => v.Open,
        5 => S.Trading,
        6 => S.Cache,
        7 => S.Day == 30 ? S.Sealed : S.Passage,
        _ => false
    };
    string BridgeTip => v.Sites[Bridge] switch
    {
        { Ruin: true } => L("Récupérez les débris du pont.", "Salvage the ruined bridge."),
        { Live: false } => L("Terminez le chantier du pont.", "Finish building the bridge."),
        { Live: true } => v.Open ? L("Pont ouvert. Les ennemis peuvent traverser.", "Bridge down. Raiders can cross too.")
            : L("Utilisez le treuil sur la rive.", "Lower the bridge with the winch."),
        _ => L("Pont à bâtir sur les planches de la rive.", "Build the bridge on the planks by the river.")
    };
    string Purpose(int n) => n switch
    {
        0 => L("Ramenez les rescapés. Protégez le feu.", "Bring survivors here. Keep the fire lit."),
        1 => !S.Tools ? L("Descendez au nord. Ouvrez le coffre.", "Go north inside and open the vault chest.")
            : !S.Passage ? L("Tirez le levier à droite dans le caveau.", "Pull the lever on the right in the vault.")
            : L("Le passage du caveau mène au village.", "The vault passage leads to the village."),
        2 => S.AxeFound ? L("Hache d’acier obtenue. Coupe accélérée.", "Steel axe recovered. Chop twice as fast.")
            : L("Fouillez l’abri pour trouver la hache.", "Search the shelter for a steel axe."),
        3 => S.Seeds ? L("Semences trouvées. +2 vivres par récolte.", "Seeds found. Farms yield two more rations.")
            : L("Trouvez Maël et les semences de la ferme.", "Find Maël and the seeds for your farms."),
        4 => BridgeTip,
        5 => !S.Family ? L("Ramenez Iris et Jo au village.", "Bring Iris and Jo back to the village.")
            : S.Trading ? L("Pont ouvert à l’aube pour le convoi.", "Leave the bridge down at dawn for trade.")
            : L("Guidez la famille jusqu’au feu.", "Guide the family back to the fire."),
        6 => S.Cache ? L("Ambre obtenu. +30 points de vie.", "Amber found. Maximum HP increased by 30.")
            : S.Tools ? L("Brisez le sceau avec le pic.", "Break the seal with the pickaxe.")
            : L("Le pic se trouve dans la mine du nord.", "First get the pickaxe in the northern mine."),
        _ => S.Day == 30 ? L("Descendez et scellez les trois pierres.", "Go below and seal all three stones.")
            : S.Passage ? L("Raccourci vers le caveau.", "Take the shortcut into the vault.")
            : L("Déverrouillez la trappe depuis la mine.", "Unlock the hatch from inside the mine.")
    };
    void ChooseStop(int n)
    {
        pin = pin == n ? -1 : n;
        Show(Page.None);
        if (trace)
            Log($"Repère {pin}");
        if (pin == -1)
            v.Say(L("Repère effacé", "Route cleared"), 1);
        else
            v.Say(PathTo(PlaceAt(n)).Crossing ? BridgeTip : Purpose(n));
    }
    void Map(List<(string label, Action act)> opts)
    {
        int x = width / 2 - 512, y = height / 2 - 311;
        Frame(x, y, 1024, 622, Sun);
        int mx = x + 25, my = y + 68, rx = x + 562;
        Text(L("Val de Saule", "Willow Valley"), mx, y + 18, 34, Sun);
        Text(L("Carte des expéditions", "Expedition map"), rx, y + 23, 25, Ivory);
        Text(L("Pause", "Paused"), x + 918, y + 26, 19, Sage);
        // Pixels centers an integer zoom in its bounds. Size this single,
        // cached layer exactly so all marker hitboxes stay on their tiles.
        var bounds = Rect(mx, my, 512, 512);
        if (chart == null || chart.W != bounds.Width || chart.H != bounds.Height)
            chart = Atlas.Chart(v).Resize(bounds.Width, bounds.Height);
        ui.Pixels(chart.W, chart.H, chart.Data, bounds);
        int Xp(int tile) => mx + X(tile) * 8 + 4;
        int Yp(int tile) => my + Y(tile) * 8 + 4;
        var path = PathTo(PlaceAt(sel));
        for (int i = 0; i < path.Steps.Length; i++)
        {
            int t = path.Steps[i], u = Xp(t), r = Yp(t);
            Flat(u - 3, r - 3, 7, 7, Coal);
            Flat(u - 2, r - 2, 5, 5, Sun);
        }
        foreach (var f in S.Foes.Where(f => f.Room == Place.Valley && f.Detour == 0))
        {
            int ex = Xp(f.Tile), ey = Yp(f.Tile);
            Flat(ex - 5, ey - 5, 10, 10, Coal);
            Flat(ex - 3, ey - 3, 6, 6, Rust);
        }
        for (int i = 0; i < StopCount; i++)
        {
            int t = PlaceAt(i), u = Xp(t), r = Yp(t);
            var col = i == sel ? Sun : i == pin || Reached(i) ? Sage : Ivory;
            int yy = my + i * 46;
            bool hot = sel == i;
            if (hot)
                Frame(rx - 5, yy, 441, 44, Sun, true);
            else
                Flat(rx + 6, yy + 43, 420, 1, new Color(54, 74, 81));
            Flat(rx + 9, yy + 10, 24, 24, col);
            Text($"{i + 1}", rx + 21, yy + 10, 22, Coal, true);
            Text(opts[i].label, rx + 47, yy + 10, 22, col, false, 225);
            string tag = i == pin ? L("Repère", "Pinned") : Reached(i) ? L("Acquis", "Done") :
                i == 0 ? $"{v.Hearth.Hp}/{rules.Hearth}" :
                i == 4 && v.Sites[Bridge] == null ? L("À bâtir", "Build") :
                i == 5 && !v.Open ? L("Pont requis", "Bridge first") :
                i == 6 && !S.Tools ? L("Pic requis", "Pickaxe first") :
                i == 7 && S.Day != 30 && !S.Passage ? L("Fermée", "Locked") : "";
            Text(tag, rx + 356, yy + 11, 19, i == pin || Reached(i) ? Sage : Faint, true, 137);
            int radius = hot ? 13 : 11;
            Flat(u - radius, r - radius, 2 * radius, 2 * radius, Coal);
            Flat(u - radius + 2, r - radius + 2, 2 * radius - 4, 2 * radius - 4, col);
            Text($"{i + 1}", u, r - 10, 19, Coal, true);
            buttons.Add((Rect(rx - 5, yy, 442, 44), opts[i].act));
            buttons.Add((Rect(u - 12, r - 12, 24, 24), opts[i].act));
            choices.Add((Rect(rx - 5, yy, 442, 44), i));
            choices.Add((Rect(u - 12, r - 12, 24, 24), i));
        }
        int hx = Xp(Location), hy = Yp(Location);
        Flat(hx - 6, hy - 6, 12, 12, Coal);
        Flat(hx - 4, hy - 4, 8, 8, Sage);
        Flat(mx, y + 593, 10, 10, Sage);
        Text(L("Vous", "You"), mx + 19, y + 588, 18, Faint);
        Flat(mx + 105, y + 593, 10, 10, Sun);
        Text(L("Itinéraire", "Route"), mx + 124, y + 588, 18, Faint);
        Flat(mx + 259, y + 593, 10, 10, Rust);
        Text(L("Ennemis", "Enemies"), mx + 278, y + 588, 18, Faint);
        Text("N   ↑", mx + 452, y + 588, 18, Ivory);
        int by = y + 456;
        Text(!path.Reachable ? L("Trajet bloqué • vérifiez les portes", "Blocked route • Check your gates")
            : path.Crossing ? L("Traversée indisponible", "River crossing closed")
            : path.Length == 0 ? L("Sur place", "At destination")
            : path.Length == 1 ? L("À une case", "One tile away")
            : L($"{path.Length} cases de marche", $"{path.Length} tiles away"), rx, by, 23, Sun);
        Text(path.Crossing ? BridgeTip : Purpose(sel), rx, by + 33, 21, Ivory, false, 428);
        Button(rx - 4, by + 75, 291, 46, ActionKey + (pin == sel ? L("  Effacer", "  Unpin") : L("  Guider", "  Pin route")), true, opts[sel].act);
        Button(rx + 297, by + 75, 137, 46, L("Retour", "Back"), false, Back);
        Text(L("Flèches / stick   •   Cliquez aussi sur un numéro", "Arrows / stick   •   Or click a number"), rx, by + 130, 17, Faint, false, 426);
    }
}
