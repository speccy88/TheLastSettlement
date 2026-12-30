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
        void Continue()
        {
            v.Resume();
            Close();
            Save();
        }
        header = "";
        desc = "";
        if (S.Result != Result.Running && menu != Page.Restart)
        {
            var d = S.Today;
            header = S.Result switch
            {
                Result.Lost => "Le feu s’est éteint",
                Result.Five => "Cinq nuits • victoire",
                Result.Won => "Le val est libre",
                _ => $"Aube du jour {S.Day + 1}"
            };
            desc = (S.Result == Result.Won ? "La source est scellée. Le feu du val brûle encore.\n" : S.Result == Result.Five ? "Le chef est tombé. Le village a tenu.\n" : S.Result == Result.Lost ? $"Le foyer a cédé pendant la nuit {S.Day}.\n" : $"Nuit {S.Day} repoussée • foyer {v.Hearth.Hp}/{rules.Hearth}\n") +
            $"{d.Kills} ennemis vaincus    {d.Wounds} blessures    {d.Saved} secours\n" +
            $"{d.Fallen} ouvrages perdus    {d.Damaged} à réparer\n" +
            $"Livré   {d.Wood} bois    {d.Stone} pierres    {d.Food} vivres\n" +
            $"{d.Meals} repas servis    {d.Missing} à jeun    •    Partie enregistrée";
            if (S.Result == Result.Five)
                Add("Poursuivre • campagne de 30 jours", () => { v.ContinueCampaign(); Close(); Save(); });
            if (S.Result == Result.Morning)
            {
                if (S.Day == 15)
                    desc += "\nPlan du bastion obtenu • disponible au jour 20";
                Add("Reprendre les travaux", Continue);
            }
            else
                Add("Rejouer les cinq nuits", () => Show(Page.Restart));
            return result;
        }
        switch (menu)
        {
            case Page.Pause:
                header = "Conseil du village";
                desc = $"Jour {S.Day}   •   Temps suspendu   •   Graine {S.Seed}";
                Add("Retour au val", () => { planned = false; Close(); });
                Add("Planifier à l’arrêt", () => { planned = true; Show(Page.Wheel); });
                if (S.Campaign)
                    Add("Ateliers et fortifications", () => Show(Page.Plans));
                Add("Carte des expéditions", () => Show(Page.Map));
                Add("Sac et objectifs", () => Show(Page.Inventory));
                Add("Guide et commandes", () => Show(Page.Help));
                Add("Réglage des sons", () => Show(Page.Options));
                Add("Sauvegarder", () => { Save(); v.Say("Partie sauvegardée"); Close(); });
                Add("Nouvelle colonie", () => Show(Page.Restart));
                break;
            case Page.Plans:
                header = v.ChapterName;
                desc = v.Objective + "\n" + $"Réserve   {S.Wood} bois    {S.Stone} pierres";
                foreach (var kind in new[] { Kind.Smithy, Kind.Mill, Kind.RockWall, Kind.Keep })
                {
                    var cfg = rules.Buildings[kind];
                    string why = v.Locked(kind);
                    Add(cfg.Name + "   •   " + (why != "" ? why : $"{cfg.Wood} bois, {cfg.Stone} pierres"), () =>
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
                Add("Retour", Close);
                break;
            case Page.Party:
                header = "L’expédition de la source";
                desc = "Les compagnons vous rejoignent par la trappe.\nLes autres tiennent le village. Le siège continue.";
                foreach (var a in S.People.Where(a => a.Hired))
                {
                    Add(a.Name + "   •   " + Valley.Label(a.Job) + "   •   " + (a.Wound > 0 ? "Blessé" : S.Party.Contains(a.Id) ? "Part avec vous" : "Reste au village"),
                        () => v.Enlist(a));
                }
                Add($"Partir avec {S.Party.Count} {(S.Party.Count < 2 ? "compagnon" : "compagnons")}", () => { v.Depart(); Close(); Save(); });
                Add("Retour", Close);
                break;
            case Page.Team:
                header = "Habitants";
                desc = $"{v.Residents} résidents   •   {v.Beds} lits   •   {v.Residents} vivres au crépuscule";
                foreach (var p in S.People.Where(a => a.Task is not (Errand.Caravan or Errand.Returning)))
                {
                    string j = p.Hired ? Valley.Label(p.Job) : p.Task == Errand.Waiting ? "En attente d’un lit" : "En escorte";
                    Add($"{p.Name}    •    {j}" + (p.Wound > 0 ? "    +" : ""), () => { who = p; Show(Page.Person); });
                }
                Add("Cloche et ordres", () => Show(Page.Bell));
                break;
            case Page.Person:
                header = who.Name + (who.Carpenter ? " • charpentière" : "");
                desc = who.Wound > 0 ? $"Blessure   •   Reprise dans {who.Wound / Hz + 1} s" :
                    !who.Hired ? who.Task == Errand.Escort ? "Accompagnez-moi jusqu’au foyer." : "Il me faut un lit. Une maison offre deux places." :
                    $"{Valley.Label(who.Job)}   •   Rendement {(who.Job == Job.Guard ? v.Readiness(who) : v.Productivity(who))} %   •   Vie {who.Hp}/60\n" +
                    (who.Cargo != Item.None ? $"Transport   {who.Count} {Valley.Label(who.Cargo)}" : v.Posted(who) ? "En poste à la tour" : $"Ordre collectif   {Valley.Label(S.Order)}");
                if (who.Wound > 0 && H.Room == Place.Valley && Valley.Dist(who, H) < 32 * 32 && S.Food > 0)
                    Add("Soigner • 1 ration", () => { S.Food--; who.Hp = 60; who.Wound = 0; Close(); });
                if (who.Hired)
                    foreach (Job j in Enum.GetValues<Job>())
                        Add(Valley.Label(j) + (who.Job == j ? "    • actuel" : ""), () => { v.Assign(who, j); Close(); });
                Add("Retour", () => Show(Page.Team));
                break;
            case Page.Bell:
                header = "Cloche du val";
                desc = $"{Valley.Label(S.Order)}    •    {v.Isolated} sur la rive est\n" +
                    (v.Phase == Phase.Day ? "Les ouvriers rentrent par les chemins ouverts." : $"Menaces   {v.Routes()}");
                Add("Rappeler au village", () => { v.Bell(Order.Recall); Close(); });
                Add("Défendre les postes", () => { v.Bell(Order.Defend); Close(); });
                Add("Reprendre les travaux", () => { v.Bell(Order.Work); Close(); });
                if (v.Phase == Phase.Day)
                    Add("Faire venir le crépuscule", () => Show(Page.Skip));
                Add("Retour", Close);
                break;
            case Page.Skip:
                header = "Avancer au crépuscule ?";
                desc = "Les travaux ne progresseront pas pendant le saut.\n" + $"Repas à servir   {v.Residents}    •    Réserve   {S.Food}";
                Add("Servir le repas", () => { v.Dusk(); planned = false; Close(); });
                Add("Rester de jour", Close);
                break;
            case Page.Detail:
                var k = site.Kind;
                var r = rules.Buildings[k];
                header = r.Name;
                desc = site.Done ? $"Structure   {site.Hp}/{v.Max(site)}" : $"Travaux   {site.Progress * 100 / v.Needed(site)} %   •   Reste {r.Wood - site.UsedWood} bois et {r.Stone - site.UsedStone} pierres réservés";
                if (!site.Done)
                {
                    Add("Aider le chantier", () => { v.Start(Work.Build, site.Tile); Close(); });
                    if (k is not (Kind.Hall or Kind.Store))
                        Add("Annuler et récupérer le solde", () => { v.Cancel(site); Close(); });
                }
                else
                {
                    if (k == Kind.Hall)
                        Add("Entrer dans la maison", () => { v.Enter(Place.Hall); Close(); });
                    if (k == Kind.Fire)
                        Add("Sonner la cloche", () => Show(Page.Bell));
                    if (k == Kind.Gate)
                        Add(site.Locked ? "Déverrouiller" : "Verrouiller", () => { v.Gate(site); Close(); });
                    if (site.Hp < v.Max(site))
                        Add("Réparer", () => { v.Start(Work.Repair, site.Tile); Close(); });
                    if (k == Kind.Smithy)
                    {
                        desc += $"\nÉpée   {v.SwordPower}    •    Bourse   {S.Rubies} rubis";
                        if (!S.Tempered)
                            Add($"Tremper l’épée    +{rules.SwordGain}    •    {rules.ForgePrice} rubis", () => { v.Forge(site, true); Close(); });
                        if (!S.Blades)
                            Add($"Affûter les outils    +1    •    {rules.ForgePrice} rubis", () => { v.Forge(site, false); Close(); });
                    }
                    if (k == Kind.Mill)
                    {
                        desc += "\nDébit    " + (S.Mill switch
                        {
                            Mill.Off => "Fermé",
                            Mill.Flour => "Meule",
                            _ => "Scierie"
                        }) + $"   •   Production cumulée   {S.Milled}";
                        Add($"Scierie    +{rules.MillYield} par livraison de bois", () => { v.Divert(Mill.Timber); Close(); });
                        Add($"Meule    +{rules.MillYield} par récolte de vivres", () => { v.Divert(Mill.Flour); Close(); });
                        Add("Fermer la vanne", () => { v.Divert(Mill.Off); Close(); });
                    }
                    if (k == Kind.Keep)
                        desc += $"\nBaliste de garde • force {rules.KeepDamage}, portée {rules.KeepRange / 16} cases";
                    if (k == Kind.Store)
                        desc += $"\n{S.Wood} bois    {S.Stone} pierres    {S.Food} vivres";
                    if (k == Kind.Tower)
                        desc += "\n" + (S.People.Find(a => a.Tower == site.Id)?.Name ?? "Tour vide • affectez un garde");
                    if (k == Kind.House)
                        desc += "\nDeux lits supplémentaires";
                    if (k == Kind.Farm)
                        desc += "\nUn cueilleur peut cultiver ce champ.";
                    Add("Affecter un habitant", () => Show(Page.Team));
                }
                Add("Retour", Close);
                break;
            case Page.Winch:
                header = "Lever le tablier ?";
                desc = $"{v.Isolated} personne(s) resteraient à l’est.\n" + (v.Crossing ? "Le treuil attendra la fin de la traversée." : "Le convoi du matin exige une route ouverte.");
                Add("Lever le pont", () => { v.Winch(); Close(); });
                Add("Garder la route ouverte", Close);
                break;
            case Page.Trade:
                header = "Le comptoir du hameau";
                desc = $"Bourse   {S.Rubies} rubis";
                Add("5 rations    •    2 rubis", () => { v.Buy(false); Close(); });
                Add("4 bois et 2 pierres    •    4 rubis", () => { v.Buy(true); Close(); });
                Add("Retour", Close);
                break;
            case Page.Options:
                header = "Ambiance";
                desc = "Quatre niveaux, de 0 à 3";
                Add($"Actions   {S.Effects}/3", () => { S.Effects = (S.Effects + 1) % 4; Sound("bois", false); });
                Add($"Alertes   {S.Alarms}/3", () => { S.Alarms = (S.Alarms + 1) % 4; Sound("cloche", true); });
                Add("Retour", Close);
                break;
            case Page.Restart:
                header = "Nouvelle colonie ?";
                desc = "Le contenu de cet emplacement sera remplacé.";
                Add("Conserver cette partie", Close);
                Add("Recommencer • vallée initiale", () => { OpenFile(true); Save(); });
                Add("Recommencer • autre graine", () => { OpenFile(true, true); Save(); });
                break;
            case Page.Inventory:
                header = "Sac de voyage";
                desc = $"Vie {H.Hp}/{v.MaxLife}   •   Épée et bouclier   •   {S.Rubies} rubis\n" +
                    (H.Cargo == Item.None ? "Bras libres" : $"Charge    {H.Count} {Valley.Label(H.Cargo)}") + "\n" +
                    $"{(S.Axe ? "Hache d’acier" : "Hache de bois")}   •   {(S.Tools ? "Pic et maillet" : "Chercher le pic au nord")}\n" +
                    $"{(S.Seeds ? "Semences du sud" : "Chariot à fouiller")}    •    {(S.Trading ? "Commerce rétabli" : "Famille à l’est")}\n" +
                    $"Stock    {S.Wood} bois    {S.Stone} pierres    {S.Food} vivres\n" +
                    $"Réservés    {v.Reserved(Item.Wood)} bois    {v.Reserved(Item.Stone)} pierres";
                if (S.Campaign)
                    desc += "\n" + v.ChapterName + "\n" + v.Objective;
                if (H.Cargo != Item.None && H.Room == Place.Valley)
                    Add("Poser la charge", () => { v.Drop(H); Close(); });
                if (S.Food > 0 && H.Hp < v.MaxLife && H.Down == 0)
                    Add("Manger • 1 ration, +25 vie", () => { S.Food--; H.Hp = Math.Min(v.MaxLife, H.Hp + 25); Close(); });
                Add("Carte et objectifs", () => Show(Page.Map));
                Add("Retour", Close);
                break;
            case Page.Help:
                header = "Les cinq premières nuits";
                desc = "Protégez le feu. Le chef vient la cinquième nuit.\n" +
                $"Flèches / stick    Marcher     •     {ActionKey}    Agir\n{AttackKey}    Épée     •     {Bind(Buttons.Y)}    Bouclier\nC / RT    Roue     •     Croix    Placer     •     {ActionKey}    Valider\n" +
                "1 à 6    Plans     •     R    Cloche     •     N    Crépuscule\nEspace    Planifier     •     Entrée / Start    Conseil\n" +
                "I    Sac     •     G    Carte     •     K    Sauvegarde\n" +
                "T / R3 / molette    Changer de cible à proximité\n" +
                "Souris    Clic gauche pour agir, droit pour frapper";
                Add("Conseils du premier soir", () => Show(Page.Tips));
                Add("Habitants", () => Show(Page.Team));
                Add("Retour", Close);
                break;
            case Page.Tips:
                header = "Avant la première nuit";
                desc = "Le feu du camp doit survivre. Les ennemis viennent du sud.\n" +
                    "À l’ouest du feu, la réserve reçoit vos récoltes.\n" +
                    "Face à un arbre, agissez puis restez immobile.\n" +
                    "Placez une tour et six pieux, ou une maison et une porte.\n" +
                    "Rémi bâtit. Approchez du chantier pour l’aider.\n" +
                    "Affectez un garde pour faire tirer la tour.\n" +
                    "La cloche permet de défendre les postes.\n" +
                    "Gardez une ration par habitant pour le soir.\n" +
                    "Maintenez l’attaque et protégez la braise.";
                Add("Préparer une construction", () => Show(Page.Wheel));
                Add("Ouvrir le guide", () => Show(Page.Help));
                Add("Retour au val", Close);
                break;
            case Page.Map:
                header = "Val de Saule";
                Add("Retour", Close);
                break;
        }
        return result;
    }
}
