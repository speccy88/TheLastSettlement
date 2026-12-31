using System.Security.Cryptography;
using System.Text.Json;
using State = TheLastSettlement.Colonie.State;
using System.Diagnostics;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
using TheLastSettlement.Rendu;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;
public sealed partial class TheLastSettlementMod : Mod
{
    public override string Id => "TheLastSettlement";
    public override string Name => "The Last Settlement";
    public override Version Version => new(1, 1, 0);
    public override bool? OriginalGameOnly => true;
    public override string Author => "The Last Settlement";
    public override string Description => "Gardez le feu en vie pendant cinq nuits et jusqu’au jour 30. Build your village and protect its fire for five nights, then take it to day 30. Solo • Français / English";
    public override void LoadServer(ModServer server)
    {
    }
    ModContext ctx;
    ModWorld world;
    Rules rules;
    Valley v;
    State S => v.S;
    Hero H => v.H;
    Paysage view;
    bool playing, trace;
    int slot, subframe, revision = -1, checkTiles;
    readonly int[] native = new int[Count];
    ModImage wall;
    const string DataKey = "vallée";
    State dawn;
    public override void Load(ModContext context)
    {
        ctx = context;
        trace = Game.Launch.Get("TLS_TRACE") == "1";
        ReadPreferences();
        audioOff = Game.Launch.Get("TF_NOAUDIO") == "1";
        rules = Rules.Read(ctx.PathOf("Content/equilibre.json"));
        Game.Sound.MusicOff = true;
        Game.Ui.Title.Replace(Title);
        world = context.CreateWorld("Saule");
        world.Name = "Val de Saule";
        world.SetSize(2, 2);
        world.SetArea(0, 2, 2);
        world.SetLookFrom(0, AreaId.Kakariko);
        world.Fill(0, 0, 0, 64, 64, (int)OverworldTile.Grass);
        var water = Game.World.Areas[AreaId.RiverBend].OriginalTile(20, 3);
        var path = Game.World.Areas[AreaId.LinksHouse].OriginalTile(21, 5);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int t = Plan.Id(x, y);
                if (Water(t))
                    world.SetTile(0, x, y, water, AreaId.RiverBend);
                else if (Trail(t))
                    world.SetTile(0, x, y, path, AreaId.LinksHouse);
            }
        Game.Story.NewFile.StartOutdoors(world, 0, 29, 34);
        Game.Story.NewFile.Hearts = 3;
        Direct(ctx);
        Game.Events.Game.FileStarted.Subscribe(_ => OpenFile());
        Game.Events.Game.StateLoaded.Subscribe(_ => OpenFile());
        Game.Events.Game.Reset.Subscribe(_ => Leave());
        Game.Events.FileSelect.Opened.Subscribe(_ => Leave());
        Game.Events.Program.Paused.Subscribe(_ => Save());
        Game.Events.Program.Quitting.Subscribe(_ => { Save(); Silence(); });
        Game.Events.Input.Read.Subscribe(Input);
        Game.Events.Frame.Ended.Subscribe(e => Update(e.Frame));
        Game.Ui.Hud.AddFixed(Paint);
        if (trace)
            Log("Commandes " + string.Join(", ", Game.Controls.All.Select(k => $"{k}={Game.Controls.Keyboard(k)}/{Game.Controls.Controller(k)}")));
    }
    // Comparaison de la totalité de la simulation avant et après relance, dans les essais locaux.
    string Fingerprint() => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(S))) + ":" + subframe;
    void Leave()
    {
        if (playing)
        {
            Game.Mouse.ShowsPointer = false;
            Silence();
        }
        playing = false;
        menu = Page.None;
    }
    void OpenFile(bool restart = false, bool varied = false, State retry = null)
    {
        var data = ctx.FileData;
        slot = data.File;
        if (slot < 1)
        {
            Leave();
            return;
        }
        var state = retry ?? (restart ? null : data.Get<State>(DataKey));
        if (!restart && data.Has(DataKey) && state == null)
            throw new InvalidDataException("Sauvegarde illisible. Conservez une copie du profil avant restauration.");
        v = new Valley(rules, varied ? Game.Random.Next(1, 1000000) : 731, state) { English = english };
        if (trace)
            v.Trace = Log;
        v.Audio = Sound;
        lastScore = -1;
        subframe = state == null || retry != null ? 0 : data.Get("phase", 0);
        // A paused player may have spent supplies while the clock still reads
        // zero. Reload the original dawn, never overwrite it with those plans.
        dawn = state == null || retry != null ? null : data.Get<State>("aube");
        if (dawn == null && S.Clock == 0 && S.Result == Result.Running)
            dawn = v.DawnSnapshot();
        pin = state == null ? -1 : data.Get("repere", -1);
        if ((uint)pin >= StopCount)
            pin = -1;
        pathKey = (-1, -1, -1);
        history.Clear();
        homecoming = null;
        // The first release did not save a dawn. Only the first day can be
        // reconstructed from its seed without losing campaign progress.
        if (dawn == null && S.Day == 1 && !S.Campaign)
            dawn = new Valley(rules, S.Seed).S;
        Show(Page.None);
        previous = Buttons.None;
        lockAction = true;
        input = default;
        playing = true;
        planned = false;
        targetIndex = 0;
        bufferedHit = false;
        view?.ResetMotion();
        mouseTracked = false;
        revision = -1;
        checkTiles = trace ? 90 : 0;
        Array.Fill(native, -1);
        Game.Mouse.ShowsPointer = true;
        Log($"Saule • emplacement {slot} • {(state == null ? "fondation" : "reprise")} • N{S.Day} t={S.Tick} heure={S.Clock} en cours={S.Result} bois={S.Wood} livraisons={S.Deliveries} ennemis={S.Foes.Count}");
        if (trace)
            Log($"État lu {Fingerprint()}");
    }
    void RetryDawn()
    {
        var state = v.Retry(dawn);
        if (state == null)
            return;
        OpenFile(retry: state);
        Save();
        Sound("aube", true);
    }
    void NextDay()
    {
        if (S.Result == Result.Five)
        {
            if (!v.ContinueCampaign())
                return;
        }
        else
            v.Resume();
        dawn = v.DawnSnapshot();
        history.Clear();
        homecoming = null;
        Show(Page.None);
        planned = false;
        Save();
    }
    public override void OnSaving(ModFileData data)
    {
        if (!playing || slot != data.File)
            return;
        data.Set("saule", 1);
        data.Set(DataKey, S);
        if (dawn != null)
            data.Set("aube", dawn);
        data.Set("phase", subframe);
        data.Set("repere", pin);
        data.Set("jour", S.Day);
        data.Set("braise", v.Hearth.Hp);
        data.Set("bilan", (int)S.Result);
    }
    void Save()
    {
        if (!playing || slot <= 0 || ctx.FileData.File != slot)
            return;
        OnSaving(ctx.FileData);
        ctx.FileData.Save();
        if (trace)
            Log($"État écrit {Fingerprint()}");
        if (trace)
            Log($"Écrit • N{S.Day} t={S.Tick} heure={S.Clock} {S.Result} bois={S.Wood} livraisons={S.Deliveries} ennemis={S.Foes.Count}");
    }
    void Sound(string name, bool alert)
    {
        if (!reducedMotion && device == Device.Pad)
        {
            if (name == "parade")
                Game.Controls.Vibrate(.23f, .62f, 90);
            else if (name is "bouclier" or "charge")
                Game.Controls.Vibrate(.18f, .26f, 60);
        }
        int gain = alert ? S.Alarms : S.Effects;
        if (audioOff)
            return;
        if (alert && gain > 0)
            duck = 55;
        if (gain > 0)
        {
            float level = name switch
            {
                "pas" => .055f,
                "page" => .071f,
                "lame" => .112f,
                "piece" => .105f,
                "tir" => .125f,
                _ => .17f
            };
            bool played = Game.Sound.PlayEffectFile(ctx, "Content/sons/" + name + ".wav", pan: 0, volume: gain * level * OutputGain);
            if (!played && trace)
                Log("Effet indisponible • " + name);
        }
    }
    void Probe(int i)
    {
        var tiles = Game.World.Tiles;
        int x = X(i) * 16, y = Y(i) * 16;
        if (tiles.BehaviorAt(x, y) == null)
            return;
        Log($"Collision {X(i)},{Y(i)} • {tiles.BehaviorAt(x, y)}/{tiles.BehaviorAt(x + 8, y)}/{tiles.BehaviorAt(x, y + 8)}/{tiles.BehaviorAt(x + 8, y + 8)}");
    }
    void Sync()
    {
        if (revision == v.Revision)
            return;
        var tiles = Game.World.Tiles;
        for (int i = 0; i < Count; i++)
        {
            int newValue = !v.Blocked(i) ? 0 : v.Sites[i] is { Kind: Kind.Wall, Live: true } ? 2 : 1;
            int before = native[i];
            if (before == newValue)
                continue;
            native[i] = newValue;
            int x = X(i) * 16, y = Y(i) * 16;
            if (before == 2 || before < 0)
                tiles.ClearPicture(world, x, y, 16, 16);
            if (newValue == 2)
                tiles.SetPicture(world, x, y, wall);
            tiles.SetOutdoors(world, x, y, 2, 2, newValue == 0 ? TileBehavior.Floor : TileBehavior.Solid);
            if (trace && (newValue == 2 || before == 2))
            {
                Probe(i);
            }
        }
        revision = v.Revision;
    }
    long meterStart; int frames, draws;
    double updateCost, paintCost;
    void Update(long frame)
    {
        Soundscape();
        if (!playing || !Game.World.IsPlaying)
            return;
        if (view == null)
        {
            var motifs = new Motifs(ctx.PathOf("Content"), Game.Launch.Get("TLS_SUBSTITUTS") == "1");
            view = new(motifs);
            wall = motifs["pieux"].Cut(0, 8, 16, 16).Image();
            Log($"Triforge API {ModApi.Version} • {motifs.Count} motifs • {motifs.Missing.Count} substitutions {string.Join(",", motifs.Missing)}");
        }
        long start = trace ? Stopwatch.GetTimestamp() : 0;
        if ((frame & 3) == 0 && !stillScene)
            view.Stream();
        if (!Frozen && S.Result == Result.Running)
        {
            subframe += menu is Page.Wheel or Page.Build ? 1 : 5;
            if (subframe >= 10)
            {
                subframe -= 10;
                view.Capture(v);
                v.Tick(input with
                {
                    Hit = input.Hit || bufferedHit,
                    Pressed = bufferedHit
                });
                bufferedHit = false;
                if (LettingPass)
                    CheckPassage();
                if (H.Down == 0 && H.Walk > 0 && H.Walk % 10 == 3)
                    Sound("pas", false);
                if (S.Result != Result.Running)
                {
                    Show(Page.None);
                    Save();
                }
                else if (S.Tick % (Hz * 10) == 0)
                    Save();
            }
        }
        Sync();
        // À l'ouverture, la zone native peut finir de charger après FileStarted.
        if (checkTiles > 0 && --checkTiles == 0)
        {
            foreach (var b in S.Sites)
                if (b.Kind is Kind.Wall or Kind.RockWall)
                    Probe(b.Tile);
        }
        if (trace)
        {
            updateCost += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (meterStart == 0)
                meterStart = start;
            if (++frames == 300)
            {
                Log($"F{frame} • N{S.Day} {v.Phase} t={S.Tick} {H.Room} ({H.X},{H.Y}) {menu} • {draws} dessins en {Stopwatch.GetElapsedTime(meterStart).TotalSeconds:F3}s • calcul {updateCost / frames:F3}ms • dessin {paintCost / Math.Max(1, draws):F3}ms • foyer {v.Hearth.Hp}");
                frames = draws = 0;
                meterStart = start;
                paintCost = updateCost = 0;
            }
        }
    }
    bool stillScene;
    int stillWidth, stillHeight;
    void Paint(UiPainter p)
    {
        if (!playing || !Game.World.IsPlaying || view == null)
            return;
        long start = trace ? Stopwatch.GetTimestamp() : 0;
        origin = p.GamePoint(0, 0);
        scale = (p.GamePoint(256, 256) - origin) / 256;
        // A paused panel can keep the last unadorned landscape. Its controls
        // and the victory banner remain live at display rate.
        bool panel = PanelActive;
        if (!panel || !stillScene || view.LowMotion != reducedMotion || stillWidth != p.Width || stillHeight != p.Height)
        {
            view.LowMotion = reducedMotion;
            view.Draw(v, p.Width, p.Height, S.Tick * 2 + subframe / 5, menu == Page.Build, menu == Page.Layout);
            if (menu == Page.Layout)
                LayoutPreview();
            stillWidth = p.Width;
            stillHeight = p.Height;
        }
        stillScene = panel;
        if (menu == Page.Build)
            Preview();
        else if (menu == Page.None && S.Result == Result.Running)
        {
            ShowWay();
            Indicate();
        }
        var image = view.P;
        p.Pixels(image.W, image.H, image.Data, new(0, 0, image.W * view.Zoom, image.H * view.Zoom));
        Hud(p);
        if (trace)
        {
            paintCost += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            draws++;
        }
    }
}
