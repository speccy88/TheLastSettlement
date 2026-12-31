using System.Text.Json;
using System.Text.Json.Serialization;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement.Colonie;

public enum Kind
{
    Wall, Gate, Tower, House, Farm, Bridge, Hall, Store, Fire, Smithy, Mill, RockWall, Keep
}
public enum Item
{
    None, Wood, Stone, Food, Ruby, Fuel
}
public enum Job
{
    Wood, Stone, Food, Build, Guard
}
public enum Order
{
    Work, Recall, Defend
}
public enum Role
{
    Claw, Raider, Bow, Wing, Breaker, Chief, Watcher
}
public enum Result
{
    Running, Morning, Lost, Five, Won
}
public enum Place
{
    Valley, Hall, Mine, Vault, Source
}
public enum Errand
{
    Resident, Escort, Waiting, Caravan, Returning
}
public enum Work
{
    None, Harvest, Build, Repair
}
public enum Phase
{
    Day, Dusk, Night
}
public enum Special
{
    Cave, Shack, Cart, Family, Market, Cache, Hatch
}
public enum Target
{
    None, Site, Worker, Resource, Bag, Point, Leave, Door, Chest, Lever, Bed, Seal
}
public readonly record struct Choice(Target Type, int Id, int Tile, string Label, bool Multiple = false);
public readonly record struct Intent(int Dx = 0, int Dy = 0, bool Hit = false, bool Shield = false, bool Pressed = false);
public record Blueprint(string Name, int Wood, int Stone, int Seconds, int Life, int Width, int Height, string EnglishName = null);
public record Creature(string Name, int Life, int Speed, int Damage, int Period, string EnglishName = null);
public enum Mill
{
    Off, Timber, Flour
}
public record Chapter(string Name, string[] Waves, string EnglishName = null);
public sealed class Rules
{
    public int DaySeconds
    {
        get; set;
    }
    public int DuskSeconds
    {
        get; set;
    }
    public int InitialWood
    {
        get; set;
    }
    public int InitialStone
    {
        get; set;
    }
    public int InitialFood
    {
        get; set;
    }
    public int InitialBeds
    {
        get; set;
    }
    public int Hearth
    {
        get; set;
    }
    public int WorkSeconds
    {
        get; set;
    }
    public int ManualSeconds
    {
        get; set;
    }
    public int WoodYield
    {
        get; set;
    }
    public int StoneYield
    {
        get; set;
    }
    public int FoodYield
    {
        get; set;
    }
    public int FarmYield
    {
        get; set;
    }
    public int ConvoyWood
    {
        get; set;
    }
    public int HeroLife
    {
        get; set;
    }
    public int Sword
    {
        get; set;
    }
    public int SwordCooldown
    {
        get; set;
    }
    public int TowerDamage
    {
        get; set;
    }
    public int TowerRange
    {
        get; set;
    }
    public int TowerInterval
    {
        get; set;
    }
    public Dictionary<Kind, Blueprint> Buildings
    {
        get; set;
    }
    public Dictionary<Role, Creature> Enemies
    {
        get; set;
    }
    public string[][] Nights
    {
        get; set;
    }
    public int ForgePrice
    {
        get; set;
    }
    public int SwordGain
    {
        get; set;
    }
    public int MillYield
    {
        get; set;
    }
    public int KeepDamage
    {
        get; set;
    }
    public int KeepRange
    {
        get; set;
    }
    public int KeepPeriod
    {
        get; set;
    }
    public int RiftLife
    {
        get; set;
    }
    public Dictionary<int, Chapter> Campaign
    {
        get; set;
    }
    public static Rules Read(string file)
    {
        var r = JsonSerializer.Deserialize<Rules>(File.ReadAllText(file));
        if (r.DaySeconds < 1 || r.DuskSeconds < 1 || r.Nights.Length != 5 || r.WorkSeconds < 1 || r.Hearth < 1)
            throw new InvalidDataException("Paramètres invalides dans equilibre.json");
        r.Campaign = JsonSerializer.Deserialize<Dictionary<int, Chapter>>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), "campagne.json")));
        if (!Enumerable.Range(6, 25).All(day => r.Campaign.TryGetValue(day, out var chapter) && chapter.Waves.Length > 0))
            throw new InvalidDataException("Campagne incomplète.");
        return r;
    }
}
public sealed class Site
{
    public int Id
    {
        get; set;
    }
    public Kind Kind
    {
        get; set;
    }
    public int Tile
    {
        get; set;
    }
    public int Hp
    {
        get; set;
    }
    public int Progress
    {
        get; set;
    }
    public int UsedWood
    {
        get; set;
    }
    public int UsedStone
    {
        get; set;
    }
    public int Active
    {
        get; set;
    }
    public int RepairTicks
    {
        get; set;
    }
    public int Growth
    {
        get; set;
    }
    public bool Done
    {
        get; set;
    }
    public bool Locked
    {
        get; set;
    }
    [JsonIgnore] public bool Ruin => Done && Hp <= 0;
    [JsonIgnore] public bool Live => Done && Hp > 0;
}
public sealed class Resource
{
    public int Tile
    {
        get; set;
    }
    public Item Item
    {
        get; set;
    }
    public int Left { get; set; } = 1;
    public int Regrow
    {
        get; set;
    }
    public int Owner
    {
        get; set;
    }
}
public record Bag(int Id, int Tile, Item Item, int Count);
public record Group(int At, string Side, Role[] Roles);
public class Body
{
    public int Id
    {
        get; set;
    }
    public int X
    {
        get; set;
    }
    public int Y
    {
        get; set;
    }
    public int Dir
    {
        get; set;
    }
    public int Hp
    {
        get; set;
    }
    public int Cool
    {
        get; set;
    }
    public int Flash
    {
        get; set;
    }
    public int Walk
    {
        get; set;
    }
    public int Next { get; set; } = -1; public int Pace
    {
        get; set;
    }
    public int Goal { get; set; } = -1;
    [JsonIgnore] public int Tile => At(X, Y);
    public void MoveTo(int t)
    {
        X = Px(t);
        Y = Py(t);
        Next = -1;
        Goal = -1;
        Walk = 0;
    }
}
public class Carrier : Body
{
    public Item Cargo
    {
        get; set;
    }
    public int Count
    {
        get; set;
    }
}
public sealed class Hero : Carrier
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int ParryWindow
    {
        get; set;
    }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int ParryRest
    {
        get; set;
    }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int QueuedStrike
    {
        get; set;
    }
    public int Down
    {
        get; set;
    }
    public int Swing
    {
        get; set;
    }
    public bool Shield
    {
        get; set;
    }
    public Work Work
    {
        get; set;
    }
    public int Focus
    {
        get; set;
    }
    public int Effort
    {
        get; set;
    }
    public Place Room
    {
        get; set;
    }
    public int Outside
    {
        get; set;
    }
}
public sealed class Worker : Carrier
{
    public string Name
    {
        get; set;
    }
    public int Look
    {
        get; set;
    }
    public Job Job
    {
        get; set;
    }
    public Errand Task
    {
        get; set;
    }
    public int Target { get; set; } = -1;
    public int Progress
    {
        get; set;
    }
    // A manual posting survives recall and dawn. Tower is the current post.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int AssignedTower
    {
        get; set;
    }
    public int Tower
    {
        get; set;
    }
    public int Intro
    {
        get; set;
    }
    public int Wound
    {
        get; set;
    }
    public int Rest
    {
        get; set;
    }
    public int RationDebt
    {
        get; set;
    }
    public bool Away
    {
        get; set;
    }
    public bool Carpenter
    {
        get; set;
    }
    public int Swing
    {
        get; set;
    }
    [JsonIgnore] public bool Hired => Task == Errand.Resident;
}
public sealed class Foe : Body
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int RushX
    {
        get; set;
    }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int RushY
    {
        get; set;
    }
    public Role Role
    {
        get; set;
    }
    public int Aim
    {
        get; set;
    }
    public int MaxHp
    {
        get; set;
    }
    public int Warning
    {
        get; set;
    }
    public int Charge
    {
        get; set;
    }
    public int Stun
    {
        get; set;
    }
    public int Detour
    {
        get; set;
    }
    public int ToX
    {
        get; set;
    }
    public int ToY
    {
        get; set;
    }
    public int Rage
    {
        get; set;
    }
    public Place Room
    {
        get; set;
    }
    [JsonIgnore] public bool Flying => Role == Role.Wing;
}
public sealed class Arrow
{
    public int X
    {
        get; set;
    }
    public int Y
    {
        get; set;
    }
    public int EndX
    {
        get; set;
    }
    public int EndY
    {
        get; set;
    }
    public int OriginX
    {
        get; set;
    }
    public int OriginY
    {
        get; set;
    }
    public int Moved
    {
        get; set;
    }
    public int Platform
    {
        get; set;
    }
    public int Power
    {
        get; set;
    }
    public int Source
    {
        get; set;
    }
    public bool Ally
    {
        get; set;
    }
}
public sealed class Report
{
    public int Wood
    {
        get; set;
    }
    public int Stone
    {
        get; set;
    }
    public int Food
    {
        get; set;
    }
    public int Fallen
    {
        get; set;
    }
    public int Wounds
    {
        get; set;
    }
    public int Saved
    {
        get; set;
    }
    public int Kills
    {
        get; set;
    }
    public int Meals
    {
        get; set;
    }
    public int Missing
    {
        get; set;
    }
    public int Supplies
    {
        get; set;
    }
    public int Damaged
    {
        get; set;
    }
}
public sealed class State
{
    public int Version { get; set; } = 1;
    public int Seed
    {
        get; set;
    }
    public int Id { get; set; } = 1;
    public int Tick
    {
        get; set;
    }
    public int Clock
    {
        get; set;
    }
    public int Day { get; set; } = 1;
    public int Wood
    {
        get; set;
    }
    public int Stone
    {
        get; set;
    }
    public int Food
    {
        get; set;
    }
    public int Rubies
    {
        get; set;
    }
    public int LostWood
    {
        get; set;
    }
    public int LostStone
    {
        get; set;
    }
    public Hero Hero { get; set; } = new();
    public List<Site> Sites { get; set; } = [];
    public List<Resource> Nodes { get; set; } = [];
    public List<Bag> Bags { get; set; } = [];
    public List<Worker> People { get; set; } = [];
    public List<Foe> Foes { get; set; } = [];
    public List<Arrow> Shots { get; set; } = [];
    public List<Group> Waves { get; set; } = [];
    public int Spawned
    {
        get; set;
    }
    public int SpawnSerial
    {
        get; set;
    }
    public Order Order
    {
        get; set;
    }
    public Result Result
    {
        get; set;
    }
    public int Lift
    {
        get; set;
    }
    public bool Raised
    {
        get; set;
    }
    public bool Closing
    {
        get; set;
    }
    public bool Trading
    {
        get; set;
    }
    public bool Axe
    {
        get; set;
    }
    public bool Seeds
    {
        get; set;
    }
    public bool Family
    {
        get; set;
    }
    public bool Tools
    {
        get; set;
    }
    public bool Passage
    {
        get; set;
    }
    public bool Cache
    {
        get; set;
    }
    public bool VaultAwake
    {
        get; set;
    }
    public bool AxeFound
    {
        get; set;
    }
    public bool BossSlain
    {
        get; set;
    }
    public bool Supper
    {
        get; set;
    }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool HintEnglish
    {
        get; set;
    }
    public string Hint { get; set; } = ""; public int HintLife
    {
        get; set;
    }
    public int Alert
    {
        get; set;
    }
    public int LastWarning { get; set; } = -1;
    public Report Today { get; set; } = new();
    public int Deliveries
    {
        get; set;
    }
    public int Convoys
    {
        get; set;
    }
    public int TotalKills
    {
        get; set;
    }
    public bool Campaign
    {
        get; set;
    }
    public bool Tempered
    {
        get; set;
    }
    public bool Blades
    {
        get; set;
    }
    public bool KeepPlan
    {
        get; set;
    }
    public Mill Mill
    {
        get; set;
    }
    public int Milled
    {
        get; set;
    }
    public List<int> Party { get; set; } = [];
    public bool Expedition
    {
        get; set;
    }
    public bool Sealed
    {
        get; set;
    }
    public int Seals
    {
        get; set;
    }
    public int Effects { get; set; } = 3; public int Alarms { get; set; } = 3;
}
