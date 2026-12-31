using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement.Colonie;

public sealed partial class Valley
{
    public static readonly int Passage = Id(31, 26);
    public static readonly int[] Seals = [Id(26, 31), Id(32, 28), Id(38, 31)];
    public string ChapterName => S.Day <= 5 ? L("Les cinq premières nuits", "The First Five Nights") : L(Rules.Campaign[S.Day].Name, Rules.Campaign[S.Day].EnglishName);
    public int SwordPower => Rules.Sword + (S.Tempered ? Rules.SwordGain : 0);
    public bool MillActive => S.Mill != Mill.Off && S.Sites.Any(b => b.Live && b.Kind == Kind.Mill);
    public string Objective => S.Day switch
    {
        <= 5 => L("Préservez le foyer jusqu’à la cinquième aube.", "Keep the fire burning for five nights."),
        30 when S.Sealed => L("La source est fermée. Repoussez le dernier siège.", "The source is sealed. Survive the last siege."),
        30 => L("À la trappe au nord du camp, choisissez vos compagnons.", "Choose your companions at the hatch north of camp."),
        >= 20 when S.KeepPlan && !S.Sites.Any(b => b.Live && b.Kind == Kind.Keep) => L("Plan de pierre obtenu. Érigez un bastion autonome.", "Stone defenses unlocked. Build a bastion."),
        15 => L("Deux chefs arrivent. Tenez pour gagner le plan du bastion.", "Defeat two chiefs to unlock the bastion."),
        >= 12 when !S.Trading => L("Ramenez Iris depuis le hameau pour le moulin.", "Bring Iris home from the hamlet to unlock the mill."),
        >= 12 when !MillActive => L("Bâtissez un moulin au bord de l’eau. Réglez son débit.", "Build a riverside mill and set the water flow."),
        >= 8 when !S.Tools => L("Récupérez le maillet dans la seconde salle de la mine.", "Find the mallet in the second room of the mine."),
        >= 8 when !S.Tempered => L("Construisez une forge et trempez la lame sur place.", "Build a forge and temper your sword there."),
        _ => L("Préparez la défense et conservez des vivres.", "Build defenses and save food for dusk.")
    };
    public string Locked(Kind k) => k switch
    {
        Kind.Hall or Kind.Fire or Kind.Store => L("Plan indisponible", "Blueprint unavailable"),
        Kind.Smithy when S.Day < 8 => L("Disponible au jour 8", "Unlocks on day 8"),
        Kind.Smithy when !S.Tools => L("Trouver le maillet dans la mine", "Find the mallet in the mine"),
        Kind.Mill when S.Day < 12 => L("Disponible au jour 12", "Unlocks on day 12"),
        Kind.Mill when !S.Trading => L("Secourir Iris au hameau", "Rescue Iris in the hamlet"),
        Kind.Mill when S.Sites.Any(b => b.Kind == Kind.Mill && !b.Ruin) => L("Une seule dérivation possible", "Only one mill allowed"),
        Kind.RockWall or Kind.Keep when S.Day < 20 => L("Fortifications au jour 20", "Fortifications on day 20"),
        Kind.RockWall or Kind.Keep when !S.KeepPlan => L("Repousser le grand siège du jour 15", "Survive the siege on day 15"),
        _ => ""
    };
    public bool ContinueCampaign()
    {
        if (S.Result != Result.Five || !S.BossSlain || S.Day != 5 || Hearth.Hp <= 0)
            return false;
        S.Result = Result.Morning;
        Resume();
        return true;
    }
    public void Forge(Site workshop, bool sword)
    {
        if (workshop is not { Kind: Kind.Smithy, Live: true } || !S.Campaign)
            return;
        if (sword ? S.Tempered : S.Blades)
        {
            Say(L("Déjà amélioré", "Already upgraded"));
            return;
        }
        if (S.Rubies < Rules.ForgePrice)
        {
            Say(L("Rubis insuffisants", "Not enough rubies"));
            return;
        }
        S.Rubies -= Rules.ForgePrice;
        workshop.Active = 3 * Hz;
        if (sword)
            S.Tempered = true;
        else
            S.Blades = true;
        Say(sword ? L($"Épée trempée • force {SwordPower}", $"Tempered sword • {SwordPower} damage") : L("Tranchants neufs • +1 par coupe et extraction", "Sharp tools • +1 Wood or Stone per harvest"), 4);
        Sound("fini");
    }
    public void Divert(Mill mode)
    {
        if (!S.Sites.Any(b => b.Kind == Kind.Mill && b.Live))
            return;
        S.Mill = mode;
        Say(mode switch
        {
            Mill.Timber => L("Le courant entraîne la scierie", "Water powers the sawmill"),
            Mill.Flour => L("Le courant entraîne la meule", "Water turns the millstone"),
            _ => L("Vanne fermée", "Sluice closed")
        });
        Sound("bois");
    }
    void Industry()
    {
        foreach (var b in S.Sites)
        {
            if (!b.Live)
                continue;
            if (b.Active > 0)
                b.Active--;
            if (b.Kind != Kind.Keep || b.Active > 0 || Phase != Phase.Night)
                continue;
            int t = b.Tile;
            var target = S.Foes.Where(f => f.Room == Place.Valley && f.Detour == 0 && f.Hp > 0 &&
                    Dist(f, t) <= Rules.KeepRange * Rules.KeepRange && Clear(Px(t), Py(t), f.X, f.Y, t))
                .MinBy(f => Dist(f, t));
            if (target == null)
                continue;
            var tip = new Body { Id = -b.Id };
            tip.MoveTo(t);
            Shoot(tip, target, Rules.KeepDamage, true);
            S.Shots[^1].Platform = b.Id;
            b.Active = Rules.KeepPeriod;
        }
    }
    public void Enlist(Worker a)
    {
        if (S.Day != 30 || !a.Hired || S.Expedition || a.Wound > 0)
            return;
        if (!S.Party.Remove(a.Id))
            S.Party.Add(a.Id);
    }
    public void Depart()
    {
        if (S.Day != 30 || S.Sealed || H.Room != Place.Valley || Dist(H, Passage) > 26 * 26)
            return;
        if (!S.Expedition)
        {
            S.Expedition = true;
            foreach (var a in S.People.Where(a => S.Party.Contains(a.Id)))
            {
                Release(a);
                a.Intro = 0;
            }
            foreach (int t in new[] { Id(27, 29), Id(37, 29), Id(32, 30) })
            {
                var f = Spawn(Role.Watcher, t, Place.Source);
                if (t == Id(32, 30))
                {
                    f.Hp = f.MaxHp = Rules.RiftLife;
                    f.Role = Role.Chief;
                }
            }
        }
        Enter(Place.Source);
        Say(L("Terrassez la garde de la source puis éteignez les trois pierres", "Defeat the guards and seal all three stones"), 5);
    }
    void Companion(Worker a)
    {
        if (!a.Away)
        {
            if (a.Cargo != Item.None)
            {
                if (Travel(a, StoreAt, 45))
                    Deliver(a);
                return;
            }
            if (!Travel(a, Passage, 51))
                return;
            a.MoveTo(Exit - 64);
            a.Away = true;
        }
        if (S.Sealed)
        {
            if (Dist(a, Exit) > 10 * 10)
            {
                Advance(a, Px(Exit), Py(Exit), 52);
                return;
            }
            a.Away = false;
            a.MoveTo(Passage + 64);
            S.Party.Remove(a.Id);
            return;
        }
        var foe = S.Foes.Where(f => f.Room == Place.Source && f.Hp > 0).MinBy(f => Dist(a, f));
        if (foe == null)
        {
            if (H.Room == Place.Source && Dist(a, H) > 31 * 31)
                Advance(a, H.X, H.Y, 40);
            else
                a.Walk = 0;
            return;
        }
        if (Dist(a, foe) > 20 * 20)
            Advance(a, foe.X, foe.Y, 43);
        else if (a.Cool == 0)
        {
            a.Dir = Facing(foe.X - a.X, foe.Y - a.Y);
            a.Walk = 0;
            a.Cool = 2600 / Readiness(a);
            a.Swing = 9;
            Hit(foe, a.Job == Job.Guard ? 14 : 9);
        }
    }
    void RiftFight(Foe f)
    {
        Body target = H.Room == Place.Source && H.Hp > 0 ? H : null;
        foreach (var a in S.People)
            if (a.Away && a.Hp > 0 && (target == null || Dist(f, a) < Dist(f, target)))
                target = a;
        if (target == null)
            return;
        if (Dist(f, target) > 18 * 18)
            Advance(f, target.X, target.Y, 30);
        else if (f.Cool == 0)
        {
            f.Dir = Facing(target.X - f.X, target.Y - f.Y);
            Hurt(target, f.Role == Role.Chief ? 15 : 8, f);
            f.Cool = 40;
        }
    }
    public void Seal(int i)
    {
        if (H.Room != Place.Source || S.Sealed || i < 0 || i >= 3 || Dist(H, Seals[i]) > 25 * 25)
            return;
        if (S.Foes.Any(f => f.Room == Place.Source && f.Hp > 0))
        {
            Say(L("La garde protège encore les pierres", "Defeat the guards first"));
            return;
        }
        S.Seals |= 1 << i;
        if (S.Seals != 7)
        {
            Say(L("La pierre s’éteint", "Stone sealed"));
            Sound("fini");
            return;
        }
        S.Sealed = true;
        S.Party.RemoveAll(id => !S.People.Any(a => a.Id == id && a.Away));
        Say(L("Source fermée • rejoignez le foyer", "Source sealed • Return to the fire"), 6);
        Sound("aube", true);
    }
}
