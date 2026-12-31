using Microsoft.Xna.Framework;
using TheLastSettlement.Colonie;
using TheLastSettlement.Rendu;
using Triforge.Api;
using Item = TheLastSettlement.Colonie.Item;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    readonly Toile crest = Frontispice.Icon().Resize(44, 44);
    readonly record struct Tip(string Title, string Detail, Color Color, Page Page = Page.Help);

    void Objective()
    {
        if (menu == Page.Wheel)
            return;
        Tip tip = Advice();
        if (tip.Title == null)
            return;
        int x = 380, w = width - x - 292;
        int y = (H.Y - view.Oy) * view.Zoom < 143 * uiScale && menu == Page.None ? height - 187 : 12;
        Frame(x, y, w, 72, tip.Color);
        ui.Pixels(crest.W, crest.H, crest.Data, Rect(x + 12, y + 14, 44, 44));
        int cx = x + (w + 50) / 2;
        Text(tip.Title, cx, y + 10, 23, tip.Color, true, w - 79);
        Text(tip.Detail, cx, y + 40, 20, Ivory, true, w - 79);
        if (planned)
            buttons.Add((Rect(x, y, w, 72), TogglePlan));
        else if (menu == Page.None)
            buttons.Add((Rect(x, y, w, 72), () => Show(tip.Page)));
    }

    Tip Advice()
    {
        if (planned)
            return new(L("Temps suspendu", "Time paused"), device == Device.Mouse
                ? L("Cliquez ici pour reprendre", "Click here to resume")
                : L($"{PlanKey} pour reprendre", $"{PlanKey} to resume"), Sage);
        bool underground = H.Room == Place.Source;
        if (v.Phase == Phase.Night)
        {
            int count = S.Foes.Count(f => f.Room == Place.Valley);
            string current = L($"Assaut {S.Spawned}/{S.Waves.Count}   •   Ennemis {count}",
                $"Wave {S.Spawned}/{S.Waves.Count}   •   {count} {(count == 1 ? "enemy" : "enemies")}");
            if (S.Foes.Any(f => f.Room == H.Room && (f.Warning > 0 || f.Charge > 0)))
                return new(L("Charge du chef", "The chief is charging"), L("Sortez du couloir de charge !", "Step out of the charge lane!"), Rust);
            if (S.Alert > 0 && S.LastWarning >= 0)
                return new(L("Le feu est attaqué !", "The fire is under attack!"),
                    H.Room != Place.Valley ? L("Sortez au sud pour le défendre.", "Leave by the south exit to defend it.") : current, Rust, Page.Bell);
            if (S.Foes.Any(f => f.Room == H.Room && f.Role == Role.Chief && f.Stun > 0))
                return new(L("Chef étourdi", "Chief stunned"), L($"{AttackKey}   Frappez maintenant !", $"{AttackKey}   Strike now!"), Sage);
            if (!underground && H.Room != Place.Valley)
                return new(current, L("Sortez au sud et rejoignez le feu.", "Take the south exit back to the fire."), Rust, Page.Map);
            if (S.Day == 30 && count == 0 && S.Spawned == S.Waves.Count && !S.Sealed && !underground)
                return new(L("La faille reste ouverte", "The rift is still open"), L("Rejoignez la trappe au nord du feu.", "Find the hatch north of the fire."), Sun, Page.Map);
            if (!underground)
            {
                string detail;
                if (S.Spawned < S.Waves.Count)
                {
                    var next = S.Waves[S.Spawned];
                    int remaining = Math.Max(0, (next.At - v.NightTick + Hz - 1) / Hz);
                    var sides = string.Join(" + ", next.Roles.Select(r => v.Side(v.Route(next, r))).Distinct());
                    detail = L($"Renforts dans {remaining} s   •   {sides}", $"Next wave in {remaining}s   •   {sides}");
                }
                else
                    detail = L("Dernier groupe   •   Protégez le feu !", "Final wave   •   Protect the fire!");
                return new(current, detail, Rust, Page.Bell);
            }
        }
        if (v.Phase == Phase.Dusk && !underground)
        {
            string detail = H.Room != Place.Valley ? L("Sortez au sud pour défendre le camp.", "Leave by the south exit to defend camp.") :
                S.Today.Missing > 0 ? L($"{S.Today.Missing} à jeun   •   Sonnez la cloche", $"{S.Today.Missing} hungry   •   Ring the bell") :
                S.Order != Order.Defend ? L("Cloche   •   Défendre les postes", "Bell   •   Defend your posts") :
                L("Restez près du feu.", "Stay close to the fire.");
            return new(L("Assaut   •   ", "Raid   •   ") + v.Routes(), detail, Rust, Page.Bell);
        }
        if (underground)
        {
            string detail = S.Sealed ? L("Retour au feu par le sud.", "Return to the fire through the south exit.") :
                S.Foes.Any(f => f.Room == Place.Source) ? L("Vainquez les gardes de la faille.", "Defeat the rift guards.") :
                L("Scellez les pierres à gauche, en haut et à droite.", "Seal the stones to the left, north and right.");
            return new(L("Pierres scellées", "Stones sealed") + $"   {System.Numerics.BitOperations.PopCount((uint)S.Seals)}/3", detail, Sun);
        }
        if (menu == Page.Build)
            return new(L("Construction   •   Temps ralenti", "Building   •   Time slowed"), device == Device.Mouse
                ? L("Cliquez sur Pause pour planifier", "Click Pause to plan")
                : L($"{PlanKey} pour planifier à l’arrêt", $"{PlanKey} to pause and plan"), Sun);
        if (!guidance && pin == -1)
            return default;
        if (H.Room != Place.Valley)
            return H.Room switch
            {
                Place.Mine => new(L("Mine du nord", "Northern mine"), L("Longez le mur jusqu’à la porte au nord.", "Follow the wall to the north door."), Sun, Page.Map),
                Place.Vault => new(L("Caveau des carriers", "Miners’ vault"),
                    S.Foes.Any(f => f.Room == Place.Vault) ? L("Battez les sentinelles.", "Defeat the sentries.")
                    : !S.Tools ? L("Ouvrez le coffre au nord.", "Open the chest to the north.")
                    : L("Levier à droite   •   Sortie au sud", "Lever on the right   •   Exit to the south"), Sun, Page.Map),
                _ => new(L("Maison commune", "Town Hall"), L("Lit à gauche   •   Sortie au sud", "Bed on the left   •   Exit to the south"), Sage)
            };
        int dest = Destination();
        if (dest >= 0)
        {
            var walk = PathTo(dest);
            bool delivery = guidance && H.Cargo != Item.None;
            string title = delivery ? L("Livraison   •   ", "Deliver   •   ") + v.NameOf(v.Sites[dest].Kind) :
                dest == Fire && S.People.Any(a => a.Task == Errand.Escort) ? L("Escorte jusqu’au feu", "Lead survivors to the fire") : PlaceName(pin);
            string detail = !walk.Reachable ? L("Voie bloquée. Vérifiez vos portes.", "Route blocked. Check your gates.")
                : walk.Crossing ? BridgeTip
                : walk.Length == 0 ? (pin >= 0 && dest == PlaceAt(pin) ? Purpose(pin) : L("Vous y êtes.", "You're here."))
                : walk.Length == 1 ? L("Dernière case   •   Cherchez le fanion", "One tile left   •   Look for the flag")
                : L($"{walk.Length} cases   •   Suivez les points verts", $"{walk.Length} tiles   •   Follow the green trail");
            return new(title, detail, Sage, Page.Map);
        }
        if (!guidance)
            return default;
        return DailyAdvice();
    }

    Tip DailyAdvice()
    {
        string goal = S.Campaign ? v.ChapterName : L("Protégez le feu cinq nuits", "Protect the fire for five nights");
        bool late = S.Clock > (rules.DaySeconds - 26) * Hz;
        if (S.Order != Order.Work && !late)
            return new(v.Label(S.Order), L("Cloche   •   Reprendre les travaux", "Bell   •   Resume work to keep building"), Sage, Page.Bell);
        if (S.Day == 1 && S.Clock < Hz * 11 && S.Sites.Count == 3)
            return new(goal, device == Device.Mouse ? L("Voir deux plans pour la première nuit", "See two plans for your first night")
                : L($"{BuildKey}   Construire   •   {Controls("H", Bind(Buttons.Start))}   Guide", $"{BuildKey}   Build   •   {Controls("H", Bind(Buttons.Start))}   Guide"), Sun, Page.Tips);
        if (S.Food < v.Residents)
            return new(L($"Repas   •   {S.Food}/{v.Residents}", $"Food for dusk   •   {S.Food}/{v.Residents}"),
                L("Cueillez des baies ou affectez un cueilleur.", "Gather berries or assign a forager."), Rust, Page.Team);
        if (S.Day == 30 || S.Campaign && S.Clock < Hz * 20)
            return new(goal, v.Objective, Sun, Page.Map);
        if (late)
            return new(L("Ce soir   •   ", "Tonight   •   ") + v.Routes(), S.Order switch
            {
                Order.Recall => L("Cloche   •   Défendre les postes", "Bell   •   Defend your posts"),
                Order.Defend => L("Les postes sont tenus. Protégez le feu.", "Your villagers are on duty. Defend the fire."),
                _ => L("Rappelez les ouvriers avec la cloche.", "Recall your villagers at the bell.")
            }, Sun, Page.Bell);
        if (S.People.Any(a => a.Task == Errand.Waiting) && v.Beds <= v.Residents)
            return new(L("Pas assez de lits", "More beds needed"), L("Bâtissez une habitation pour deux.", "Build a house for two more villagers."), Sun, Page.Wheel);
        var work = S.Sites.FirstOrDefault(b => !b.Done);
        if (work != null && !S.People.Any(a => a.Hired && a.Job == Job.Build && a.Wound == 0))
            return new(L("Chantier en attente", "Work waiting"), L("Affectez un bâtisseur ou aidez sur place.", "Assign a builder or help on site."), Sun, Page.Team);
        if (S.Sites.Count(b => b.Live && b.Kind == Kind.Tower) > S.People.Count(a => a.Hired && !a.Away && a.Wound == 0 && a.Job == Job.Guard))
            return new(L("Tour sans garde", "Empty watchtower"),
                L($"{Controls("J", BuildKey)}   Habitants   •   Affectez un garde", $"{Controls("J", BuildKey)}   Villagers   •   Assign a guard"), Sun, Page.Team);
        if (v.Hearth.Hp < rules.Hearth)
            return new(L("Foyer endommagé", "Fire damaged"), L($"Près du feu   •   {ActionKey}   Réparer", $"Stand by the fire   •   {ActionKey}   Repair"), Sun);
        if (S.Day == 1)
        {
            if (work != null)
                return new(v.NameOf(work.Kind) + $"   {work.Progress * 100 / v.Needed(work)}%",
                    L($"Près du chantier   •   {ActionKey}   Aider", $"Stand by the site   •   {ActionKey}   Help build"), Sage);
            if (!S.Sites.Any(b => b.Kind is Kind.Tower or Kind.Wall or Kind.Gate && b.Live))
                return new(L("Les ennemis viendront du sud", "Raiders will come from the south"),
                    S.Stone >= 4 && S.Wood >= 6 ? L($"{BuildKey}   Tour de guet   •   Puis six pieux", $"{BuildKey}   Watchtower   •   Then six palisades")
                        : L("Abattez des pins et bâtissez une palissade.", "Chop pines and build a palisade."), Sun, Page.Tips);
            if (S.Wood > 0 && S.Sites.Count(b => b.Live && b.Kind == Kind.Wall) < 6)
                return new(L("Barricadez le chemin sud", "Block the southern road"),
                    L($"{BuildKey}   Palissade   •   Maintenez pour tracer", $"{BuildKey}   Palisade   •   Hold to draw a line"), Sun, Page.Wheel);
        }
        if (S.Day == 5)
            return new(L("Le chef arrive ce soir", "The chief comes tonight"),
                L("Esquivez la charge et frappez après l’impact.", "Dodge his charge, then strike after the impact."), Sun);
        if (S.Campaign)
            return new(goal, v.Objective, Sun, Page.Map);
        return new(L("Ce soir   •   ", "Tonight   •   ") + v.Routes(),
            !S.Tools ? L($"{MapKey}   Carte   •   Le pic est au nord", $"{MapKey}   Map   •   Find the pickaxe up north") : goal, Sage, Page.Map);
    }
}
