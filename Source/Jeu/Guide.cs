using Triforge.Api;
using TheLastSettlement.Colonie;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    void Guide(List<(string label, Action act)> opts)
    {
        int x = width / 2 - 481, y = (height - 566) / 2;
        Frame(x, y, 962, 566, Sun);
        Text(header, x + 36, y + 22, 34, Sun);
        Text(v.ChapterName, x + 718, y + 31, 21, Faint, true, 395);
        Text(S.Day <= 5 ? L("Protégez le foyer. Le chef attaque la cinquième nuit.", "Keep the fire lit. The chief attacks on Night 5.") : v.Objective,
            x + 36, y + 74, 21, Ivory, false, 888);
        Flat(x + 33, y + 112, 895, 2, Ash);
        Flat(x + 479, y + 132, 2, 255, Ash);
        void Pair(int column, int row, string key, string action)
        {
            int u = x + 35 + column * 468, r = y + 134 + row * 37;
            Text(key, u, r, 21, Sage, false, 155);
            Text(action, u + 164, r, 21, Ivory, false, 256);
        }
        Pair(0, 0, L("Flèches / stick", "Arrows / stick"), L("Marcher", "Move"));
        Pair(0, 1, Bind(Buttons.A), L("Agir ou valider", "Interact or confirm"));
        Pair(0, 2, Bind(Buttons.B), L("Frapper ou revenir", "Attack or go back"));
        Pair(0, 3, Bind(Buttons.Y) + (device == Device.Pad ? " / LT" : ""), L("Lever le bouclier", "Raise shield"));
        Pair(0, 4, NextKey, L("Changer de cible", "Cycle targets"));
        Pair(0, 5, Controls("I", Game.Controls.Controller(Buttons.X)?.Name ?? "Y"), L("Sac et carnet de route", "Pack and journal"));
        Pair(0, 6, MapKey, L("Carte et itinéraire", "Map and routes"));
        Pair(1, 0, BuildKey + (device == Device.Pad ? " / RT" : ""), L("Roue de construction", "Build wheel"));
        Pair(1, 1, Controls("1 – 6", "Stick + " + Bind(Buttons.A)), L("Choisir un plan", "Select a blueprint"));
        Pair(1, 2, Controls("U", Game.Controls.Controller(Buttons.Y)?.Name ?? "X"), L("Annuler un chantier", "Undo while placing"));
        Pair(1, 3, PlanKey, L("Planifier en pause", "Pause and plan"));
        if (device == Device.Pad)
        {
            Pair(1, 4, BuildKey + L(" + gauche", " + left"), L("Habitants", "Villagers"));
            Pair(1, 5, BuildKey + L(" + haut g.", " + up-left"), L("Cloche / Soir", "Bell / Dusk"));
        }
        else
        {
            Pair(1, 4, "J   /   R   /   N", L("Habitants / Cloche / Soir", "Villagers / Bell / Dusk"));
            Pair(1, 5, "H   /   K", L("Guide / Sauvegarde", "Guide / Save"));
        }
        Pair(1, 6, Bind(Buttons.Start), L("Conseil du village", "Village council"));
        Flat(x + 33, y + 401, 895, 2, Ash);
        Text(L("Parade parfaite", "Perfect parry"), x + 35, y + 421, 21, Sun);
        Text(L("Face à l’ennemi, levez le bouclier juste avant le coup pour l’étourdir.",
            "Face an attacker and raise your shield just before a melee hit to stun them."), x + 213, y + 421, 20, Ivory, false, 712);
        Text(L("Souris", "Mouse"), x + 35, y + 454, 21, Sun);
        Text(L("Gauche pour marcher ou agir, droit pour frapper, milieu pour parer.",
            "Left click to move or interact, right to strike, middle to block."), x + 213, y + 454, 20, Ivory, false, 712);
        for (int i = 0; i < opts.Count; i++)
            Button(x + 33 + i * 302, y + 496, 292, 46, opts[i].label, sel == i, opts[i].act, i);
    }
    string VillagerHint(Worker a)
    {
        if (a.Wound > 0)
            return S.Food == 0 ? L("Il me faudrait une ration pour me soigner.", "A ration would get me back on my feet.")
                : L("Approchez avec une ration, je pourrai repartir.", "Bring me a ration and I can get back to work.");
        if (!a.Hired || a.Away)
            return "";
        if (a.RationDebt > 0)
            return L("Le ventre vide, je vais moins vite. Gardez un repas pour moi.", "I’m running on empty. Save me a plate tonight.");
        if (S.Order == Order.Recall)
            return L("On attend la cloche pour reprendre le travail.", "We’re waiting for the bell to get back to work.");
        if (v.Posted(a))
            return L("D’ici, je vois tout. Enfin… tout ce que les pins ne cachent pas.", "I can see everything from up here. Well, everything but the pines.");
        if (S.Day == 5 && !S.BossSlain && a.Job == Job.Guard)
            return L("Quand le chef fonce, écartez-vous. Je couvre le feu.", "Step aside when the chief charges. I’ll cover the fire.");
        return a.Name switch
        {
            "Rémi" when !S.Sites.Any(b => b.Kind == Kind.Tower && b.Live) =>
                L("Tracez le plan de la tour au sud. Je m’occupe du marteau.", "Mark out a tower to the south. I’ll handle the hammer."),
            "Rémi" => L("Vous avez un marteau aussi. À deux, ça ira plus vite.", "You’ve got a hammer too. We’ll finish faster together."),
            "Alba" when !S.Seeds => L("Le chariot du sud transportait des graines. Allez voir.", "The southbound wagon was carrying seeds. Worth a look."),
            "Alba" => L("Un champ et ces semences, voilà de quoi nourrir du monde.", "Give me a field and those seeds and I’ll feed a crowd."),
            "Silas" when !S.Axe => L("Ma bonne hache est à l’abri des Pins. Évidemment.", "I left the good axe at Pine Shelter. Of course I did."),
            "Silas" => L("Une tour vide ne tire pas. J’ai un bon œil, si besoin.", "An empty tower can’t shoot. I’m a fair shot, if you need one."),
            "Iris" => L("Un moulin sur la rive et on pourra moudre le grain.", "Build a mill on the bank and we can grind our own grain."),
            "Jo" => L("Laissez le pont baissé à l’aube pour les marchands.", "Keep the bridge down at dawn for the traders."),
            _ => L("Rappelez-nous avant de lever le pont. La nage, très peu pour moi.", "Ring us home before you raise the bridge. I’m a terrible swimmer.")
        };
    }
    string JobHint(Job job) => job switch
    {
        Job.Wood => L("Coupe les pins et rapporte les rondins.", "Chops pines and brings back logs."),
        Job.Stone => L("Extrait la pierre pour les tours et les ouvrages.", "Mines stone for towers and buildings."),
        Job.Food => L("Cultive les champs ou cueille des baies.", "Tends farms or gathers berries."),
        Job.Build => L("Bâtit vos plans puis répare le village.", "Builds your plans, then repairs the village."),
        _ => L("Occupe une tour libre ou patrouille à pied.", "Takes an empty tower or patrols on foot.")
    };
}
