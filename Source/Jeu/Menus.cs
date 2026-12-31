using Item = TheLastSettlement.Colonie.Item;
using Triforge.Api;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    string header, desc;
    List<(string label, Action act)> MenuItems()
    {
        List<(string, Action)> result = [];
        void Add(string text, Action execute) => result.Add((text, execute));
        void Close() => Show(Page.None);
        header = "";
        desc = "";
        if (S.Result != Result.Running && menu is not (Page.Restart or Page.Retry))
        {
            header = S.Result switch
            {
                Result.Lost => L("Le feu s’est éteint", "The fire went out"),
                Result.Five => L("Cinq nuits • victoire", "Victory • Five nights survived"),
                Result.Won => L("Le val est libre", "The valley is free"),
                _ => L($"Aube du jour {S.Day + 1}", $"Dawn of Day {S.Day + 1}")
            };
            if (S.Result == Result.Five)
                Add(L("Poursuivre • campagne de 30 jours", "Continue to Day 30"), NextDay);
            if (v.CanRetry(dawn))
                Add(L($"Réessayer le jour {S.Day}", $"Retry Day {S.Day}"), () => Show(Page.Retry));
            if (S.Result == Result.Morning)
                Add(L("Reprendre les travaux", "Resume work"), NextDay);
            else
                Add(L("Rejouer les cinq nuits", "Replay the five nights"), () => Show(Page.Restart));
            Add(L("Retour au titre", "Return to title"), ReturnToTitle);
            return result;
        }
        switch (menu)
        {
            case Page.Pause:
                header = L("Conseil du village", "Village council");
                desc = L($"Jour {S.Day}   •   Temps suspendu   •   Graine {S.Seed}", $"Day {S.Day}   •   Paused   •   Seed {S.Seed}");
                Add(L("Retour au val", "Back to the valley"), () => { planned = false; Close(); });
                Add(L("Planifier à l’arrêt", "Pause and plan"), () => { planned = true; Show(Page.Wheel); });
                if (S.Campaign)
                    Add(L("Ateliers et fortifications", "Workshops and defenses"), () => Show(Page.Plans));
                Add(L("Carte des expéditions", "Expedition map"), () => Show(Page.Map));
                Add(L("Sac et carnet de route", "Pack and field journal"), () => Show(Page.Inventory));
                Add(L("Guide et commandes", "Guide and controls"), () => Show(Page.Help));
                Add(L("Options   •   Langue et son", "Settings   •   Language and audio"), () => Show(Page.Options));
                Add(L("Play in English", "Jouer en français"), ChangeLanguage);
                Add(L("Sauvegarder", "Save game"), () => { Save(); v.Say(L("Partie sauvegardée", "Game saved")); Close(); });
                Add(L("Nouvelle colonie", "New settlement"), () => Show(Page.Restart));
                Add(L("Sauvegarder et quitter vers le titre", "Save and return to title"), ReturnToTitle);
                break;
            case Page.Plans:
                header = v.ChapterName;
                desc = v.Objective + "\n" + L($"Réserve   {S.Wood} bois    {S.Stone} pierres", $"Supplies   {S.Wood} Wood    {S.Stone} Stone");
                foreach (var kind in new[] { Kind.Smithy, Kind.Mill, Kind.RockWall, Kind.Keep })
                {
                    var cfg = rules.Buildings[kind];
                    string why = v.Locked(kind);
                    Add(v.NameOf(cfg) + "   •   " + (why != "" ? why : L($"{cfg.Wood} bois, {cfg.Stone} pierres", $"{cfg.Wood} Wood, {cfg.Stone} Stone")), () =>
                    {
                        if (why != "")
                        {
                            v.Say(why);
                            Close();
                            return;
                        }
                        Pick((int)kind);
                    });
                }
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Party:
                header = L("L’expédition de la source", "Expedition to the source");
                desc = L("Les compagnons vous rejoignent par la trappe.\nLes autres tiennent le village. Le siège continue.", "Your companions follow you through the hatch.\nEveryone else stays behind to defend the village.");
                foreach (var a in S.People.Where(a => a.Hired))
                {
                    Add(a.Name + "   •   " + v.Label(a.Job) + "   •   " + (a.Wound > 0 ? L("Blessé", "Wounded") : S.Party.Contains(a.Id) ? L("Part avec vous", "Joins you") : L("Reste au village", "Stays behind")),
                        () => v.Enlist(a));
                }
                Add(L($"Partir avec {S.Party.Count} {(S.Party.Count < 2 ? "compagnon" : "compagnons")}", $"Leave with {S.Party.Count} {(S.Party.Count == 1 ? "companion" : "companions")}"), () => { v.Depart(); Close(); Save(); });
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Team:
                header = L("Habitants", "Villagers");
                desc = L($"{v.Residents} résidents   •   {v.Beds} lits   •   {v.Residents} vivres au crépuscule", $"Villagers   {v.Residents}   •   Beds   {v.Beds}   •   Food at dusk   {v.Residents}");
                foreach (var p in Roster())
                {
                    string j = p.Hired ? v.Label(p.Job) : p.Task == Errand.Waiting ? L("En attente d’un lit", "Waiting for a bed") : L("En escorte", "Following you");
                    Add($"{p.Name}    •    {j}" + (p.Wound > 0 ? "    +" : ""), () => { who = p; Show(Page.Person); });
                }
                Add(L("Cloche et ordres", "Bell and orders"), () => Show(Page.Bell));
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Post:
                header = L("Garde de la tour", "Watchtower duty");
                desc = L("Choisissez un habitant disponible. Il gardera cette tour chaque jour.",
                    "Choose an available villager. They will return to this tower each day.");
                foreach (var person in Roster().Where(a => a.Hired && !a.Away && a.Wound == 0 && v.Reach(a, site.Tile)))
                {
                    string from = person.Tower > 0 || person.AssignedTower > 0 ? L("Quitte sa tour", "Leaves current tower") : v.Label(person.Job);
                    Add($"{person.Name}   •   {from}", () =>
                    {
                        if (!v.PostGuard(person, site))
                            v.Say(L("Poste indisponible", "Tower unavailable"));
                        Close();
                    });
                }
                if (result.Count == 0)
                    desc = L("Aucun habitant disponible ne peut rejoindre cette tour.", "No available villager can reach this tower.");
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Person:
                header = who.Name + (who.Carpenter ? L(" • charpentière", " • Carpenter") : "");
                desc = who.Wound > 0 ? L($"Blessure   •   Reprise dans {who.Wound / Hz + 1} s", $"Wounded   •   Back in {who.Wound / Hz + 1} s") :
                    !who.Hired ? who.Task == Errand.Escort ? L("Accompagnez-moi jusqu’au foyer.", "Take me to the fire.") : L("Il me faut un lit. Une maison offre deux places.", "I need a bed. Each house sleeps two.") :
                    L($"{v.Label(who.Job)}   •   Rendement {(who.Job == Job.Guard ? v.Readiness(who) : v.Productivity(who))} %   •   Vie {who.Hp}/60\n", $"{v.Label(who.Job)}   •   Efficiency {(who.Job == Job.Guard ? v.Readiness(who) : v.Productivity(who))}%   •   HP {who.Hp}/60\n") +
                    (who.Cargo != Item.None ? L($"Transport   {who.Count} {v.Label(who.Cargo)}", $"Carrying   {who.Count} {v.Label(who.Cargo)}") : v.Posted(who) ? L("En poste à la tour", "On watch in the tower") : L($"Ordre collectif   {v.Label(S.Order)}", $"Village orders   {v.Label(S.Order)}"));
                string remark = VillagerHint(who);
                if (remark != "")
                    desc += "\n" + L($"« {remark} »", $"“{remark}”");
                if (who.Wound > 0 && !who.Away && H.Room == Place.Valley && Valley.Dist(who, H) < 32 * 32 && S.Food > 0)
                    Add(L("Soigner • 1 ration", "Heal • 1 ration"), () => { S.Food--; who.Hp = 60; who.Wound = 0; Close(); });
                if (who.Hired)
                    foreach (Job j in Enum.GetValues<Job>())
                        Add(v.Label(j) + (who.Job == j ? L("    • actuel", "    • Current") : ""), () => { v.Assign(who, j); Close(); });
                if (who.Hired)
                {
                    int job = sel - (result.Count - Enum.GetValues<Job>().Length);
                    desc += "\n" + ((uint)job < Enum.GetValues<Job>().Length ? JobHint((Job)job) : Activity(who));
                }
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Bell:
                header = L("Cloche du val", "Village bell");
                Add(L("Rappeler au village", "Recall workers"), () => { v.Bell(Order.Recall); Close(); });
                Add(L("Défendre les postes", "Defend your posts"), () => { v.Bell(Order.Defend); Close(); });
                Add(L("Reprendre les travaux", "Resume work"), () => { v.Bell(Order.Work); Close(); });
                if (v.Phase == Phase.Day)
                    Add(L("Faire venir le crépuscule", "Skip to dusk"), () => Show(Page.Skip));
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Skip:
                header = L("Avancer au crépuscule ?", "Skip to dusk?");
                desc = L("Les travaux ne progresseront pas pendant le saut.\n", "Work stops while time skips ahead.\n") + L($"Repas à servir   {v.Residents}    •    Réserve   {S.Food}", $"Meals needed   {v.Residents}    •    Food   {S.Food}");
                Add(L("Servir le repas", "Serve dinner"), () => { v.Dusk(); planned = false; Close(); });
                Add(L("Rester de jour", "Keep working"), Back);
                break;
            case Page.Detail:
                var k = site.Kind;
                var r = rules.Buildings[k];
                header = v.NameOf(r);
                desc = site.Done ? $"Structure   {site.Hp}/{v.Max(site)}" : L($"Travaux   {site.Progress * 100 / v.Needed(site)} %   •   Reste {r.Wood - site.UsedWood} bois et {r.Stone - site.UsedStone} pierres réservés", $"Progress   {site.Progress * 100 / v.Needed(site)}%   •   Reserved   {r.Wood - site.UsedWood} Wood, {r.Stone - site.UsedStone} Stone");
                if (!site.Done)
                {
                    Add(L("Aider le chantier", "Help build"), () => { v.Start(Work.Build, site.Tile); Close(); });
                    if (k is not (Kind.Hall or Kind.Store))
                        Add(L("Annuler et récupérer le solde", "Cancel and recover unused supplies"), () => { v.Cancel(site); Close(); });
                }
                else
                {
                    if (k == Kind.Hall)
                        Add(L("Entrer dans la maison", "Enter the house"), () => { v.Enter(Place.Hall); Close(); });
                    if (k == Kind.Fire)
                        Add(L("Sonner la cloche", "Ring the bell"), () => Show(Page.Bell));
                    if (k == Kind.Gate)
                        Add(site.Locked ? L("Déverrouiller", "Unlock") : L("Verrouiller", "Lock"), () => { v.Gate(site); Close(); });
                    if (site.Hp < v.Max(site))
                        Add(L("Réparer", "Repair"), () => { v.Start(Work.Repair, site.Tile); Close(); });
                    if (k == Kind.Smithy)
                    {
                        desc += L($"\nÉpée   {v.SwordPower}    •    Bourse   {S.Rubies} rubis", $"\nSword   {v.SwordPower}    •    Purse   {S.Rubies} Rubies");
                        if (!S.Tempered)
                            Add(L($"Tremper l’épée    +{rules.SwordGain}    •    {rules.ForgePrice} rubis", $"Temper sword    +{rules.SwordGain}    •    {rules.ForgePrice} Rubies"), () => { v.Forge(site, true); Close(); });
                        if (!S.Blades)
                            Add(L($"Affûter les outils    +1    •    {rules.ForgePrice} rubis", $"Sharpen tools    +1    •    {rules.ForgePrice} Rubies"), () => { v.Forge(site, false); Close(); });
                    }
                    if (k == Kind.Mill)
                    {
                        desc += L("\nDébit    ", "\nWater flow    ") + (S.Mill switch
                        {
                            Mill.Off => L("Fermé", "Closed"),
                            Mill.Flour => L("Meule", "Millstone"),
                            _ => L("Scierie", "Sawmill")
                        }) + L($"   •   Production cumulée   {S.Milled}", $"   •   Total output   {S.Milled}");
                        Add(L($"Scierie    +{rules.MillYield} par livraison de bois", $"Sawmill    +{rules.MillYield} per wood delivery"), () => { v.Divert(Mill.Timber); Close(); });
                        Add(L($"Meule    +{rules.MillYield} par récolte de vivres", $"Millstone    +{rules.MillYield} per harvest"), () => { v.Divert(Mill.Flour); Close(); });
                        Add(L("Fermer la vanne", "Close the sluice"), () => { v.Divert(Mill.Off); Close(); });
                    }
                    if (k == Kind.Keep)
                        desc += L($"\nBaliste de garde • force {rules.KeepDamage}, portée {rules.KeepRange / 16} cases", $"\nBallista • {rules.KeepDamage} damage, range {rules.KeepRange / 16} tiles");
                    if (k == Kind.Store)
                        desc += L($"\n{S.Wood} bois    {S.Stone} pierres    {S.Food} vivres", $"\n{S.Wood} Wood    {S.Stone} Stone    {S.Food} Food");
                    if (k == Kind.Tower)
                    {
                        Worker watcher = v.Watchman(site);
                        desc += "\n" + (watcher == null ? L("Tour vide • affectez un garde", "Empty watchtower • Assign a guard") :
                            watcher.Name + "   •   " + Activity(watcher));
                        if (watcher == null)
                            Add(L("Affecter un garde à cette tour", "Post a guard at this tower"), () => Show(Page.Post));
                    }
                    if (k == Kind.House)
                        desc += L("\nDeux lits supplémentaires", "\nTwo extra beds");
                    if (k == Kind.Farm)
                        desc += L("\nUn cueilleur peut cultiver ce champ.", "\nA gatherer can tend this field.");
                    Add(L("Affecter un habitant", "Assign a villager"), () => Show(Page.Team));
                }
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Winch:
                header = L("Lever le tablier ?", "Raise the drawbridge?");
                desc = L($"{v.Isolated} personne(s) resteraient à l’est.\n", $"Stranded on the east bank   {v.Isolated}\n") + (v.Crossing ? L("Le treuil attendra la fin de la traversée.", "The winch waits until the bridge is clear.") : L("Le convoi du matin exige une route ouverte.", "The morning convoy needs an open road."));
                Add(L("Lever le pont", "Raise the bridge"), () => { v.Winch(); Close(); });
                Add(L("Garder la route ouverte", "Keep the road open"), Close);
                break;
            case Page.Trade:
                header = L("Le comptoir du hameau", "Hamlet trading post");
                desc = L($"Bourse   {S.Rubies} rubis", $"Purse   {S.Rubies} Rubies");
                Add(L("5 rations    •    2 rubis", "5 rations    •    2 Rubies"), () => { v.Buy(false); Close(); });
                Add(L("4 bois et 2 pierres    •    4 rubis", "4 Wood and 2 Stone    •    4 Rubies"), () => { v.Buy(true); Close(); });
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Options:
                header = L("Options du val", "Valley settings");
                desc = L("Gauche / droite pour régler   •   Valider pour changer", "Left / right to adjust   •   Confirm to cycle");
                foreach (Option choice in Enum.GetValues<Option>())
                {
                    string value = choice switch
                    {
                        Option.Actions => L($"Bruitages   {S.Effects}/3", $"Sound effects   {S.Effects}/3"),
                        Option.Alerts => L($"Alertes   {S.Alarms}/3", $"Alerts   {S.Alarms}/3"),
                        Option.Language => L("Langue   •   Français   /   English", "Language   •   English   /   Français"),
                        Option.Guidance => L("Conseils en jeu", "In-game tips") + "    •    " + ToggleLabel(guidance),
                        Option.Motion => L("Effets réduits", "Reduced effects") + "    •    " + ToggleLabel(reducedMotion),
                        Option.Music => L("Musique", "Music") + $"   {scoreVolume}/3",
                        _ => L("Sons du val", "Valley sounds") + $"   {natureVolume}/3"
                    };
                    Add(value, () => ChangeOption((int)choice));
                }
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Retry:
                header = L($"Revenir à l’aube du jour {S.Day} ?", $"Return to dawn on Day {S.Day}?");
                desc = L("Vous gardez les jours précédents. Seule la dernière journée sera rejouée.",
                    "You keep all previous days. Only the last day will be replayed.");
                Add(L("Revoir le bilan", "Back to the report"), Close);
                Add(L("Repartir à l’aube", "Try again at dawn"), RetryDawn);
                break;
            case Page.Restart:
                header = L("Nouvelle colonie ?", "New settlement?");
                desc = L("Le contenu de cet emplacement sera remplacé.", "This will replace the save in this slot.");
                Add(L("Conserver cette partie", "Keep this save"), Back);
                Add(L("Recommencer • vallée initiale", "Restart • Original valley"), () => { OpenFile(true); Save(); });
                Add(L("Recommencer • autre graine", "Restart • New seed"), () => { OpenFile(true, true); Save(); });
                break;
            case Page.Inventory:
                header = L("Sac et carnet de route", "Pack and field journal");
                if (H.Cargo != Item.None && H.Room == Place.Valley)
                    Add(L("Poser la charge", "Drop cargo"), () => { v.Drop(H); Close(); });
                if (S.Food > 0 && H.Hp < v.MaxLife && H.Down == 0)
                    Add(L("Manger • 1 ration, +25 vie", "Eat • 1 ration, +25 HP"), () => { S.Food--; H.Hp = Math.Min(v.MaxLife, H.Hp + 25); Close(); });
                Add(L("Carte et objectifs", "Map and objectives"), () => Show(Page.Map));
                Add(L("Retour", "Back"), Back);
                for (int i = 1; i < StopCount; i++)
                {
                    int n = i;
                    Add(Reward(n), () => { Show(Page.Map); sel = n; });
                }
                break;
            case Page.Help:
                header = L("Guide et commandes", "Guide and controls");
                Add(FirstDay ? L("Plans du premier soir", "First night plans") : L("Conseils du premier soir", "First night tips"), () => Show(Page.Tips));
                Add(L("Habitants", "Villagers"), () => Show(Page.Team));
                Add(L("Retour", "Back"), Back);
                break;
            case Page.Tips:
                header = L("Avant la première nuit", "Before the first night");
                if (FirstDay)
                {
                    Add(L("Voir le plan de la tour", "Preview tower defense"), () => OpenExample(false));
                    Add(L("Voir le plan de la maison", "Preview house and gate"), () => OpenExample(true));
                    Add(L("Construire librement", "Build freely"), () => Show(Page.Wheel));
                    Add(L("Retour", "Back"), Back);
                    break;
                }
                desc = L("Le feu du camp doit survivre. Les ennemis viennent du sud.\n", "Keep the fire burning. Raiders come from the south.\n") +
                    L("À l’ouest du feu, la réserve reçoit vos récoltes.\n", "Take supplies to the storehouse west of the fire.\n") +
                    L("Face à un arbre, agissez puis restez immobile.\n", "Face a tree, press Interact, then stand still.\n") +
                    L("Placez une tour et six pieux, ou une maison et une porte.\n", "Build a tower and six palisades, or a house and a gate.\n") +
                    L("Rémi bâtit. Approchez du chantier pour l’aider.\n", "Rémi builds. Walk up to the site to help him.\n") +
                    L("Affectez un garde pour faire tirer la tour.\n", "Assign a Guard to fire from the watchtower.\n") +
                    L("La cloche permet de défendre les postes.\n", "Ring the bell to call everyone to their posts.\n") +
                    L("Gardez une ration par habitant pour le soir.\n", "Save one ration per villager for dusk.\n") +
                    L("Maintenez l’attaque et protégez la braise.", "Hold Attack to keep fighting. Protect the fire.");
                Add(L("Préparer une construction", "Open the build wheel"), () => Show(Page.Wheel));
                Add(L("Ouvrir le guide", "Open the guide"), () => Show(Page.Help));
                Add(L("Retour au val", "Back to the valley"), Close);
                break;
            case Page.Layout:
                LayoutActions(result);
                break;
            case Page.Map:
                header = L("Val de Saule", "Willow Valley");
                for (int i = 0; i < StopCount; i++)
                {
                    int n = i;
                    Add(PlaceName(n), () => ChooseStop(n));
                }
                break;
        }
        return result;
    }
}
