using TheLastSettlement.Colonie;
using TheLastSettlement.Rendu;
using Triforge.Api;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    bool FirstDay => S.Day == 1 && v.Phase == Phase.Day && H.Room == Place.Valley;
    IReadOnlyList<Suggestion> example = FirstPlans.Defense;
    readonly HashSet<Site> exampleOrders = [];
    int exampleIndex, placed, waitForCrew;
    Worker crossing;
    bool LettingPass => menu == Page.Layout && waitForCrew > 0;
    bool ExampleUndo => LastPlan() is Site b && exampleOrders.Contains(b);
    string issue = "";
    bool Housing => example == FirstPlans.Rescue;
    bool ExampleDone => exampleIndex == example.Count;

    void OpenExample(bool houses)
    {
        example = houses ? FirstPlans.Rescue : FirstPlans.Defense;
        exampleOrders.Clear();
        waitForCrew = 0;
        Show(Page.Layout);
        InspectExample();
    }
    void InspectExample()
    {
        sel = exampleIndex = 0;
        stillScene = false;
        placed = example.Count(item => item.Placed(v));
        while (!ExampleDone && example[exampleIndex].Placed(v))
            exampleIndex++;
        issue = "";
        crossing = null;
        if (!ExampleDone)
        {
            var next = example[exampleIndex];
            issue = next.Tile != Limit(next.Tile)
                ? L("Revenez près du feu pour bâtir ici.", "Come back to the fire to build here.")
                : v.Refusal(next.Kind, next.Tile);
            if (next.Tile == Limit(next.Tile) && S.Clock + 1 < rules.DaySeconds * Hz)
                crossing = v.CrossingSite(next.Kind, next.Tile);
        }
    }
    // Keep the normal collision checks. The player can let a worker walk
    // through in real time. Clearing the site never places an order by itself.
    void WaitForCrew()
    {
        waitForCrew = Math.Min(2 * Hz, rules.DaySeconds * Hz - S.Clock - 1);
        if (trace)
            Log($"Passage {crossing.Name} • {S.Tick}");
        sel = 0;
        lockAction = true;
        buttons.Clear();
        choices.Clear();
    }
    void CheckPassage()
    {
        var next = example[exampleIndex];
        stillScene = false;
        if (--waitForCrew == 0 || v.CrossingSite(next.Kind, next.Tile) == null)
            EndWait();
    }
    void EndWait()
    {
        waitForCrew = 0;
        InspectExample();
        lockAction = true;
        buttons.Clear();
        choices.Clear();
    }
    void ConfirmExample()
    {
        if (ExampleDone || issue != "")
            return;
        var next = example[exampleIndex];
        if (Limit(next.Tile) == next.Tile && v.PlanSite(next.Kind, next.Tile) is Site b)
        {
            history.Push(b);
            exampleOrders.Add(b);
            if (trace)
                Log($"Plan {b.Kind} {X(b.Tile)},{Y(b.Tile)}");
        }
        InspectExample();
        lockAction = true;
        buttons.Clear();
        choices.Clear();
    }
    void UndoExample()
    {
        if (!ExampleUndo || LettingPass)
            return;
        Undo();
        InspectExample();
        buttons.Clear();
        choices.Clear();
    }
    void FinishExample()
    {
        planned = false;
        Show(Page.None);
    }
    void LayoutActions(List<(string label, Action act)> actions)
    {
        if (LettingPass)
        {
            actions.Add((L("Suspendre le temps", "Pause time"), EndWait));
            return;
        }
        if (crossing != null)
            actions.Add((ActionKey + L("   Laisser passer", "   Let them pass"), WaitForCrew));
        else if (!ExampleDone && issue == "")
            actions.Add((ActionKey + L("   Placer ", "   Place ") + v.NameOf(example[exampleIndex].Kind), ConfirmExample));
        else
            actions.Add((ExampleDone ? L("Lancer les travaux", "Start work") : L("Retour au val", "Back to the valley"), FinishExample));
        if (ExampleUndo)
            actions.Add((Controls("U", Bind(Buttons.Y)) + L("   Annuler", "   Undo"), UndoExample));
        actions.Add((L("Revoir les plans", "Review plans"), Back));
        if (!ExampleDone && (issue == "" || crossing != null))
            actions.Add((L("Retour au val", "Back to the valley"), FinishExample));
    }

    // Paint once over the paused village. Never add a simulated building until
    // the player explicitly confirms its footprint.
    void LayoutPreview()
    {
        var p = view.P;
        for (int i = 0; i < example.Count; i++)
        {
            var item = example[i];
            if (item.Placed(v))
                continue;
            bool focus = i == exampleIndex;
            bool blocked = focus && issue != "";
            var color = blocked ? Paysage.Hurt : focus ? Paysage.Gold : Paysage.Mint;
            var cfg = rules.Buildings[item.Kind];
            int w = cfg.Width * 16, h = cfg.Height * 16;
            int x = Valley.Left(item.Kind, item.Tile, cfg.Width) * 16 - view.Ox;
            int y = Valley.Top(item.Kind, item.Tile, cfg.Height) * 16 - view.Oy;
            p.Box(x, y, w, h, color, focus ? 147 : 72);
            p.Draw(Model(item.Kind), x + w / 2 - 56, y + h - 74, blocked ? 66 : focus ? 205 : 118);
            p.Edge(x, y, w, h, color);
            if (!focus)
                continue;
            p.Edge(x - 2, y - 2, w + 4, h + 4, Paysage.Ink);
            p.Edge(x - 1, y - 1, w + 2, h + 2, color);
            int u = x + w / 2, bottom = y + h + 4;
            for (int d = 0; d < 6; d++)
            {
                p.Box(u - d - 1, bottom + d, d * 2 + 3, 2, Paysage.Ink);
                p.Box(u - d, bottom + d, d * 2 + 1, 1, color);
            }
        }
    }
    void LayoutControls(List<(string label, Action act)> opts)
    {
        int cx = width / 2;
        Frame(cx - 321, 21, 642, 84, Sun);
        string title = Housing ? L("Maison et porte", "House and gate") : L("Tour et six palissades", "Tower and six palisades");
        Text(title, cx, 31, 28, Sun, true, 606);
        Text(LettingPass ? L("Le temps s’écoule", "Time is running") :
            L($"Temps suspendu   •   {placed}/{example.Count} en place", $"Time paused   •   {placed}/{example.Count} placed"),
            cx, 68, 21, Ivory, true);
        Frame(18, 21, 198, 50, Brass);
        ResourceIcon(42, 46, 0);
        Text(S.Wood.ToString(), 60, 35, 22, Ivory);
        ResourceIcon(127, 46, 1);
        Text(S.Stone.ToString(), 146, 35, 22, Ivory);
        Frame(width - 206, 21, 188, 50, Harbor);
        Text(L("Jour 1", "Day 1"), width - 112, 35, 22, Sage, true);
        int y = height - 153;
        Frame(cx - 486, y, 972, 134, issue == "" ? Harbor : Rust);
        string caption = crossing != null ? L($"{crossing.Name} traverse le chantier.", $"{crossing.Name} is on the site.") :
            issue != "" ? issue : ExampleDone
            ? Housing ? L("Partez au sud chercher Maël. Escortez-le jusqu’au feu.", "Find Maël at the southern wagon and escort him to the fire.")
                : L("À la fin des travaux, affectez Silas à la tour.", "Once the tower is built, post Silas there as a guard.")
            : v.NameOf(example[exampleIndex].Kind) + "    •    " + Cost(example[exampleIndex].Kind);
        Text(caption, cx, y + 13, 24, issue != "" ? Rust : Sun, true, 918);
        Text(crossing != null ? L("Le temps reprend au plus deux secondes. Vous pourrez ensuite confirmer.",
            "Let time run for up to two seconds. Confirm once the site is clear.") :
            ExampleDone ? L("Rémi bâtira les plans à la reprise du temps.", "Rémi will build the blueprints when time resumes.")
            : L("Une confirmation par ouvrage. Seuls les plans confirmés sont conservés.",
                "Confirm one site at a time. Only confirmed orders are kept."),
            cx, y + 45, 20, Ivory, true, 920);
        if (LettingPass)
        {
            Button(cx - 160, y + 77, 320, 42, opts[0].label, true, opts[0].act, 0);
            return;
        }
        int left = cx - 463, step = (926 - 306) / (opts.Count - 1);
        for (int i = 0; i < opts.Count; i++)
        {
            int w = i == 0 ? 306 : step;
            Button(left, y + 77, w - 7, 42, opts[i].label, sel == i, opts[i].act, i);
            left += w;
        }
    }
    string Cost(Kind kind)
    {
        var b = rules.Buildings[kind];
        return v.Materials(b.Wood, b.Stone);
    }

    void FirstNight(List<(string label, Action act)> opts)
    {
        int x = width / 2 - 480, y = (height - 566) / 2;
        Frame(x, y, 960, 566, Sun);
        Text(header, x + 34, y + 22, 34, Sun);
        Text(L("En pause", "Paused"), x + 862, y + 30, 21, Sage, true, 143);
        Text(L("Gardez le feu en vie cinq nuits. Ce soir, les assaillants viennent du sud.",
            "Keep the fire lit for five nights. Tonight the raiders come from the south."),
            x + 34, y + 75, 22, Ivory, false, 895);

        for (int i = 0; i < 2; i++)
        {
            bool rescue = i == 1;
            var plan = rescue ? FirstPlans.Rescue : FirstPlans.Defense;
            int u = x + 33 + i * 455, top = y + 121;
            Frame(u, top, 439, 222, sel == i ? Sun : Harbor);
            var icon = Icon(rescue ? 3 : 2);
            ui.Pixels(icon.W, icon.H, icon.Data, Rect(u + 4, top + 12, 122, 61));
            Text(rescue ? L("Maison et porte", "House and gate") : L("Tour et six palissades", "Tower and six palisades"),
                u + 107, top + 16, 24, Sun, false, 309);
            int wood = plan.Sum(a => rules.Buildings[a.Kind].Wood);
            int stone = plan.Sum(a => rules.Buildings[a.Kind].Stone);
            Text(v.Materials(wood, stone), u + 107, top + 46, 20, Faint, false, 300);
            Text(rescue ? L("Deux lits pour les rescapés.", "Make room for two new villagers.")
                : L("Barrez le chemin du sud.", "Block the southern road."), u + 21, top + 87, 21, Ivory, false, 395);
            Text(rescue ? L("Escortez Maël depuis le chariot au sud.", "Escort Maël home from the south wagon.")
                : L("Affectez un garde à la tour une fois bâtie.", "Post a guard once the tower is built."), u + 21, top + 117, 21, Ivory, false, 395);
            Button(u + 16, top + 161, 407, 46, opts[i].label, sel == i, opts[i].act, i);
            var card = Rect(u, top, 439, 222);
            buttons.Add((card, opts[i].act));
            choices.Add((card, i));
        }
        Text(L("L’aperçu est gratuit. Rémi construit les ouvrages que vous confirmez.",
            "Preview for free. Rémi builds the orders you confirm."), x + 34, y + 359, 21, Sage, false, 894);
        Flat(x + 34, y + 395, 892, 2, Ash);
        Text(L($"Face à un arbre, utilisez {ActionKey} puis restez immobile le temps de l’abattre.",
            $"Face a tree. Use {ActionKey} once and stand still to chop it down."), x + 34, y + 403, 20, Ivory, false, 892);
        Text(L("Livrez le bois à la réserve à l’ouest. Gardez une ration par personne pour le soir.",
            "Take logs to the storehouse west of the fire. Save one ration per villager for dusk."), x + 34, y + 430, 20, Ivory, false, 892);
        Text(L($"À la cloche, défendez les postes. Maintenez {AttackKey} pour enchaîner les coups.",
            $"At dusk, ring the bell and defend your posts. Hold {AttackKey} to keep swinging."), x + 34, y + 457, 20, Ivory, false, 892);
        for (int i = 2; i < 4; i++)
            Button(x + 33 + (i - 2) * 455, y + 492, 439, 47, opts[i].label, sel == i, opts[i].act, i);
    }
}
